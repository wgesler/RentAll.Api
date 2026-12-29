using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.Common;

namespace RentAll.Infrastructure.Services;

public class AzureBlobStorageService : IFileService
{
    private readonly BlobServiceClient _blobServiceClient;
    /// <summary>StorageSettings from appsettings (IOptions), the same values the controllers use for public URLs.</summary>
    private readonly StorageSettings _storageSettings;
    private readonly AppSettings _appSettings;
    private readonly ImageUploadSettings _imageUploadSettings;
    private readonly ILogger<AzureBlobStorageService> _logger;

    public AzureBlobStorageService(
        BlobServiceClient blobServiceClient,
        AppSettings appSettings,
        IOptions<ImageUploadSettings> imageUploadOptions,
        IOptions<StorageSettings> storageOptions,
        ILogger<AzureBlobStorageService> logger)
    {
        _blobServiceClient = blobServiceClient ?? throw new ArgumentNullException(nameof(blobServiceClient));
        _appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
        _imageUploadSettings = imageUploadOptions?.Value ?? throw new ArgumentNullException(nameof(imageUploadOptions));
        _storageSettings = storageOptions?.Value ?? throw new ArgumentNullException(nameof(storageOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #region Images
    public async Task<string> SaveImageAsync(Guid organizationId, string? officeName, string fileContent, string fileName, string contentType, ImageType imageType, string? propertyCode = null)
    {
        ReceiptFileRules.RejectWordDocument(fileName, contentType);
        var fileBytes = DecodeBase64(fileContent);
        ImageUploadLimits.ThrowIfExceedsMaxBytes(fileBytes.Length, _imageUploadSettings);
        var buffer = new MemoryStream(fileBytes);
        var (streamToUpload, effectiveExtension, uploadContentType) = await ImagePersistencePreparer.PrepareForSaveAsync(
            buffer, fileName, contentType, _imageUploadSettings, imageType).ConfigureAwait(false);
        try
        {
            return await UploadPreparedImageBlobAsync(
                organizationId, officeName, streamToUpload, fileName, effectiveExtension, uploadContentType, imageType, propertyCode).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving image to Azure Blob Storage: {FileName}", fileName);
            throw;
        }
        finally
        {
            await streamToUpload.DisposeAsync().ConfigureAwait(false);
        }
    }

    public async Task<string> SaveImageAsync(Guid organizationId, string? officeName, Stream fileStream, string fileName, string contentType, ImageType imageType, string? propertyCode = null)
    {
        ReceiptFileRules.RejectWordDocument(fileName, contentType);
        var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".gif", ".svg", ".pdf", ".heic", ".heif" };
        var fileExtension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
            throw new ArgumentException($"This file type is not allowed. Please use one of these: {string.Join(", ", allowedExtensions)}.");

        // Validate content type (images or PDF)
        var allowedContentType = contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase);
        if (!allowedContentType)
            throw new ArgumentException("This file type is not allowed. Please use an image or a PDF.");

        var buffer = await ImageUploadLimits.ReadImageStreamWithSizeCapAsync(fileStream, _imageUploadSettings).ConfigureAwait(false);
        var (streamToUpload, effectiveExtension, uploadContentType) = await ImagePersistencePreparer.PrepareForSaveAsync(
            buffer, fileName, contentType, _imageUploadSettings, imageType).ConfigureAwait(false);
        try
        {
            return await UploadPreparedImageBlobAsync(
                organizationId, officeName, streamToUpload, fileName, effectiveExtension, uploadContentType, imageType, propertyCode).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving image to Azure Blob Storage: {FileName}", fileName);
            throw;
        }
        finally
        {
            await streamToUpload.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<string> UploadPreparedImageBlobAsync(
        Guid organizationId,
        string? officeName,
        MemoryStream uploadStream,
        string originalFileName,
        string effectiveExtension,
        string uploadContentType,
        ImageType imageType,
        string? propertyCode = null)
    {
        var containerName = WritableContainerName();
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

        await CreateContainerInProductionAsync(containerClient, PublicAccessType.None).ConfigureAwait(false);
        var fileNameOnly = Path.GetFileNameWithoutExtension(originalFileName);
        if (!string.IsNullOrEmpty(fileNameOnly))
            fileNameOnly = Uri.UnescapeDataString(fileNameOnly);
        fileNameOnly = StoragePathBuilder.SanitizeSegment(fileNameOnly, "image", 120);

        var uniqueFileName = $"{fileNameOnly}-{Guid.NewGuid()}{effectiveExtension}";
        var blobName = $"{BuildBlobDirectory(organizationId, officeName, imageType.ToString().ToLowerInvariant(), propertyCode)}/{uniqueFileName}";
        var blobClient = containerClient.GetBlobClient(blobName);

        uploadStream.Position = 0;
        await blobClient.UploadAsync(uploadStream, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = uploadContentType } }).ConfigureAwait(false);

        return blobClient.Uri.ToString();
    }

    public async Task<bool> DeleteImageAsync(Guid organizationId, string? officeName, string filePath, ImageType imageType)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        try
        {
            var parsed = ParseStoragePath(filePath);
            if (parsed == null)
                return false;

            var (containerName, blobName) = parsed.Value;
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            return await DeleteBlobIfAllowedAsync(blobClient, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image from Azure Blob Storage: {FilePath}", filePath);
            return false;
        }
    }

    public async Task<FileDetails?> GetImageDetailsAsync(Guid organizationId, string? officeName, string filePath, ImageType imageType)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return null;

        try
        {
            var parsed = ParseStoragePath(filePath);
            if (parsed == null)
                return null;

            var (containerName, blobName) = parsed.Value;
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            if (!await blobClient.ExistsAsync())
                return null;

            var downloadResult = await blobClient.DownloadContentAsync();
            var fileBytes = downloadResult.Value.Content.ToArray();
            var base64Content = Convert.ToBase64String(fileBytes);

            var properties = await blobClient.GetPropertiesAsync();
            var ct = properties.Value.ContentType ?? "application/octet-stream";

            return new FileDetails
            {
                FileName = Path.GetFileName(blobName),
                ContentType = ct,
                File = base64Content,
                DataUrl = $"data:{ct};base64,{base64Content}"
            };
        }
        catch (Exception ex)
        {
            // Warning, not Error: below ApplicationLogging:MinimumLevel, so it stays out of the Application Log (console only).
            _logger.LogWarning(ex, "Could not read file from Azure Blob Storage: {FilePath}", filePath);
            return null;
        }
    }

    public string GetPublicOfficeLogoUrl(Guid organizationId, string? officeName, string? logoPath)
        => StoragePathBuilder.PublicOfficeLogoUrl(_storageSettings.AzureBlobBaseUrl, organizationId, officeName, PublicLogoReadPrefix(logoPath));

    public async Task<string> SavePublicOfficeLogoAsync(Guid organizationId, string? officeName, Stream content, string contentType)
    {
        ArgumentNullException.ThrowIfNull(content);

        var blobName = StoragePathBuilder.PublicOfficeLogoBlobName(organizationId, officeName, PublicWritePrefix);
        EnsurePublicBlobWritable(blobName);

        var containerClient = _blobServiceClient.GetBlobContainerClient(StoragePathBuilder.PublicContainerName);
        await CreateContainerInProductionAsync(containerClient, PublicAccessType.Blob).ConfigureAwait(false);

        var blobClient = containerClient.GetBlobClient(blobName);
        var uploadContentType = string.IsNullOrWhiteSpace(contentType) ? "image/png" : contentType;

        if (content.CanSeek)
            content.Position = 0;

        await blobClient.UploadAsync(
            content,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = uploadContentType }
            }).ConfigureAwait(false);

        return BuildUrl(StoragePathBuilder.PublicContainerName, blobName, blobClient.Uri);
    }

    public async Task DeletePublicOfficeLogoAsync(Guid organizationId, string? officeName)
    {
        try
        {
            var blobName = StoragePathBuilder.PublicOfficeLogoBlobName(organizationId, officeName, PublicWritePrefix);
            EnsurePublicBlobWritable(blobName);

            var blobClient = _blobServiceClient
                .GetBlobContainerClient(StoragePathBuilder.PublicContainerName)
                .GetBlobClient(blobName);
            await blobClient.DeleteIfExistsAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting public office logo OrganizationId={OrganizationId} OfficeName={OfficeName}", organizationId, officeName);
        }
    }
    #endregion

    #region Documents
    public async Task<string> SaveDocumentAsync(Guid organizationId, string? officeName, string fileContent, string fileName, string contentType, DocumentType documentType)
    {
        var fileBytes = DecodeBase64(fileContent);

        // Create stream and ensure it stays alive during async upload
        using var stream = new MemoryStream(fileBytes);
        var result = await SaveDocumentAsync(organizationId, officeName, stream, fileName, contentType, documentType);
        return result;
    }

    public async Task<string> SaveDocumentAsync(Guid organizationId, string? officeName, Stream fileStream, string fileName, string contentType, DocumentType documentType)
    {
        var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".jpeg", ".jpg", ".png", ".txt", ".json" };
        var fileNameOnly = Path.GetFileNameWithoutExtension(fileName);
        var fileExtension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
            throw new ArgumentException($"This file type is not allowed. Please use one of these: {string.Join(", ", allowedExtensions)}.");

        var allowedContentTypes = new[]
        {
            "application/pdf",
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "image/jpeg",
            "image/png",
            "text/plain",
            "application/json"
        };
        if (!allowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"This file type is not allowed. Please use one of these: {string.Join(", ", allowedContentTypes)}.");

        try
        {
            var containerName = WritableContainerName();
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            await CreateContainerInProductionAsync(containerClient, PublicAccessType.None);

            var uniqueFileName = $"{fileNameOnly}-{Guid.NewGuid()}{fileExtension}";
            var blobName = $"{BuildBlobDirectory(organizationId, officeName, documentType.ToString().ToLowerInvariant())}/{uniqueFileName}";
            var blobClient = containerClient.GetBlobClient(blobName);

            // Read stream into a fresh MemoryStream to avoid disposal issues during async upload
            MemoryStream uploadStream;
            if (fileStream is MemoryStream ms && ms.CanRead && ms.CanSeek)
            {
                // Reset position and create a new stream from the bytes to avoid disposal issues
                ms.Position = 0;
                var bytes = ms.ToArray();
                uploadStream = new MemoryStream(bytes, false); // writable: false since we won't modify it
            }
            else
            {
                // For other stream types, copy to a new memory stream
                if (fileStream.CanSeek) fileStream.Position = 0;
                uploadStream = new MemoryStream();
                await fileStream.CopyToAsync(uploadStream);
                uploadStream.Position = 0; // Reset for reading
            }

            try
            {
                // Upload using the memory stream - it will be disposed after upload completes
                await blobClient.UploadAsync(uploadStream, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } });
            }
            finally
            {
                // Ensure stream is disposed after upload
                await uploadStream.DisposeAsync();
            }

            return BuildUrl(containerName, blobName, blobClient.Uri);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving document to Azure Blob Storage: {FileName}", fileName);
            throw;
        }
    }

    public async Task<string> SavePropertyAgreementFileAsync(Guid organizationId, string? officeName, Stream fileStream, string fileName, string contentType)
    {
        var isPdf = string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetExtension(fileName), ".pdf", StringComparison.OrdinalIgnoreCase);
        if (isPdf)
            return await SaveDocumentAsync(organizationId, officeName, fileStream, fileName, "application/pdf", DocumentType.Agreements).ConfigureAwait(false);

        var buffer = await ImageUploadLimits.ReadImageStreamWithSizeCapAsync(fileStream, _imageUploadSettings).ConfigureAwait(false);
        var (streamToSave, effectiveExtension, _) = await ImagePersistencePreparer.PrepareForSaveAsync(
            buffer, fileName, contentType, _imageUploadSettings, ImageType.OwnerAgreement).ConfigureAwait(false);
        try
        {
            var jpegName = Path.GetFileNameWithoutExtension(fileName) + effectiveExtension;
            var savedType = string.Equals(effectiveExtension, ".pdf", StringComparison.OrdinalIgnoreCase) ? "application/pdf" : "image/jpeg";
            return await SaveDocumentAsync(organizationId, officeName, streamToSave, jpegName, savedType, DocumentType.Agreements).ConfigureAwait(false);
        }
        finally
        {
            await streamToSave.DisposeAsync().ConfigureAwait(false);
        }
    }

    public async Task<bool> DeleteDocumentAsync(Guid organizationId, string? officeName, string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        try
        {
            var parsed = ParseStoragePath(filePath);
            if (parsed == null)
                return false;

            var (containerName, blobName) = parsed.Value;
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            return await DeleteBlobIfAllowedAsync(blobClient, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document from Azure Blob Storage: {FilePath}", filePath);
            return false;
        }
    }

    public async Task<FileDetails?> GetDocumentDetailsAsync(Guid organizationId, string? officeName, string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return null;

        try
        {
            var parsed = ParseStoragePath(filePath);
            if (parsed == null)
                return null;

            var (containerName, blobName) = parsed.Value;
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            if (!await blobClient.ExistsAsync())
                return null;

            var downloadResult = await blobClient.DownloadContentAsync();
            var fileBytes = downloadResult.Value.Content.ToArray();
            var base64Content = Convert.ToBase64String(fileBytes);

            var properties = await blobClient.GetPropertiesAsync();
            var ct = properties.Value.ContentType ?? "application/octet-stream";

            return new FileDetails
            {
                FileName = Path.GetFileName(blobName),
                ContentType = ct,
                File = base64Content,
                DataUrl = $"data:{ct};base64,{base64Content}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading document from Azure Blob Storage: {FilePath}", filePath);
            return null;
        }
    }
    #endregion

    #region Private Helpers
    private bool IsLocalEnvironment =>
        string.Equals(_appSettings.Environment, "Development", StringComparison.OrdinalIgnoreCase);

    private string WritableContainerName()
    {
        if (IsLocalEnvironment)
            return "dev";

        return BuildContainerName();
    }

    private bool IsProductionEnvironment =>
        string.Equals(_appSettings.Environment, "Production", StringComparison.OrdinalIgnoreCase);

    // Outside production, only this environment's own container (dev or stage) may be written, moved or deleted. Restored production paths stay read-only.
    private bool IsProtectedContainer(string containerName) =>
        !IsProductionEnvironment && !string.Equals(containerName, WritableContainerName(), StringComparison.OrdinalIgnoreCase);

    // Production creates a missing container as before. Dev and staging never create containers (they already exist), so their
    // container- and path-scoped Azure roles are enough.
    private async Task CreateContainerInProductionAsync(BlobContainerClient containerClient, PublicAccessType accessType)
    {
        if (IsProductionEnvironment)
            await containerClient.CreateIfNotExistsAsync(accessType).ConfigureAwait(false);
    }

    // Public container: production keeps its paths; dev and staging write only under public/dev/ or public/stage/.
    private string? PublicWritePrefix => IsProductionEnvironment ? null : WritableContainerName();

    // A restored production logo (logoPath in another container) shows the production public logo without copying it.
    // A logo saved here, or none (deleted here), uses this environment's own public logo, so a deleted logo never comes back from production.
    private string? PublicLogoReadPrefix(string? logoPath)
    {
        if (IsProductionEnvironment)
            return null;

        var parsed = ParseStoragePath(logoPath);
        if (parsed != null && !string.Equals(parsed.Value.containerName, WritableContainerName(), StringComparison.OrdinalIgnoreCase))
            return null;

        return PublicWritePrefix;
    }

    private void EnsurePublicBlobWritable(string blobName)
    {
        var prefix = PublicWritePrefix;
        if (prefix != null && !blobName.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"{_appSettings.Environment} storage cannot write public file '{blobName}'.");
    }

    private string BuildContainerName()
    {
        var env = (string.IsNullOrWhiteSpace(_appSettings.Container) ? "dev" : _appSettings.Container).ToLowerInvariant();
        return SanitizeContainerSegment(env);
    }

    private async Task<bool> DeleteBlobIfAllowedAsync(BlobClient blobClient, string? filePath)
    {
        if (IsProtectedContainer(blobClient.BlobContainerName))
        {
            _logger.LogInformation(
                "[StorageGuard] Step=SkipDelete Container={Container} Path={Path}",
                blobClient.BlobContainerName,
                filePath);
            return true;
        }

        return await blobClient.DeleteIfExistsAsync().ConfigureAwait(false);
    }

    private static string BuildBlobDirectory(Guid organizationId, string? officeName, string category, string? propertyCode = null)
        => StoragePathBuilder.BuildDirectory(organizationId, officeName, category, propertyCode);

    public async Task<StoredImageRelocation> CopyToCorrectOfficeFolderAsync(string currentPath, int maxPathLength)
    {
        var parsed = ParseStoragePath(currentPath);
        if (parsed == null)
            throw new InvalidOperationException("Stored file path could not be read.");

        var (containerName, blobName) = parsed.Value;
        if (!TryCorrectOfficeSegment(blobName, out var targetBlobName))
        {
            return new StoredImageRelocation { AlreadyCorrect = true, OriginalPath = currentPath, NewPath = currentPath };
        }

        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var sourceClient = containerClient.GetBlobClient(blobName);
        var targetContainerName = IsProtectedContainer(containerName) ? WritableContainerName() : containerName;
        var targetContainerClient = string.Equals(targetContainerName, containerName, StringComparison.OrdinalIgnoreCase)
            ? containerClient
            : _blobServiceClient.GetBlobContainerClient(targetContainerName);
        if (!string.Equals(targetContainerName, containerName, StringComparison.OrdinalIgnoreCase))
            await CreateContainerInProductionAsync(targetContainerClient, PublicAccessType.None).ConfigureAwait(false);

        var targetClient = targetContainerClient.GetBlobClient(targetBlobName);
        var newPath = BuildUrl(targetContainerName, targetBlobName, targetClient.Uri);
        if (newPath.Length > maxPathLength)
            throw new InvalidOperationException("New path is longer than the database column.");

        if (!await sourceClient.ExistsAsync().ConfigureAwait(false))
        {
            if (await targetClient.ExistsAsync().ConfigureAwait(false))
                return new StoredImageRelocation { FoundExisting = true, OriginalPath = currentPath, NewPath = newPath };

            return new StoredImageRelocation { Missing = true, OriginalPath = currentPath };
        }

        var download = await sourceClient.DownloadContentAsync().ConfigureAwait(false);
        var bytes = download.Value.Content.ToArray();
        if (bytes.Length == 0)
            throw new InvalidOperationException("Stored file is empty.");

        var contentType = download.Value.Details.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
            contentType = "application/octet-stream";

        await UploadBytesAsync(targetClient, bytes, contentType).ConfigureAwait(false);
        return new StoredImageRelocation
        {
            AlreadyCorrect = false,
            OriginalPath = currentPath,
            NewPath = newPath,
            Content = bytes,
            ContentType = contentType
        };
    }

    public async Task<bool> DeleteStoredFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        var parsed = ParseStoragePath(filePath);
        if (parsed == null)
            return false;

        var (containerName, blobName) = parsed.Value;
        var blobClient = _blobServiceClient.GetBlobContainerClient(containerName).GetBlobClient(blobName);
        return await DeleteBlobIfAllowedAsync(blobClient, filePath).ConfigureAwait(false);
    }

    public async Task<int> ClearHyphenOfficePrefixAsync(Guid organizationId, string hyphenFolder)
    {
        if (organizationId == Guid.Empty || string.IsNullOrWhiteSpace(hyphenFolder) || !hyphenFolder.Contains('-'))
            return 0;

        var containerName = WritableContainerName();
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var prefix = $"{organizationId:N}/{hyphenFolder.Trim().ToLowerInvariant()}/";
        var names = new List<string>();
        await foreach (var blob in containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None).ConfigureAwait(false))
        {
            if (!string.IsNullOrWhiteSpace(blob.Name))
                names.Add(blob.Name);
        }

        var removed = 0;
        foreach (var name in names)
        {
            var sourceClient = containerClient.GetBlobClient(name);
            var url = BuildUrl(containerName, name, sourceClient.Uri);
            var relocation = await CopyToCorrectOfficeFolderAsync(url, int.MaxValue).ConfigureAwait(false);
            if (relocation.Missing || relocation.AlreadyCorrect)
                continue;

            if (await DeleteStoredFileAsync(url).ConfigureAwait(false))
                removed++;
        }

        return removed;
    }

    private static bool TryCorrectOfficeSegment(string blobName, out string correctedBlobName)
    {
        correctedBlobName = blobName;
        var parts = blobName.Split('/');
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (parts[i].Length != 32 || !parts[i].All(Uri.IsHexDigit))
                continue;

            var office = Uri.UnescapeDataString(parts[i + 1]);
            var corrected = StoragePathBuilder.OfficeFolderName(office);
            if (string.Equals(office, corrected, StringComparison.Ordinal))
                return false;

            parts[i + 1] = corrected;
            correctedBlobName = string.Join("/", parts);
            return true;
        }

        return false;
    }

    public async Task<StoredImageRelocation> RelocateStoredImageAsync(string currentPath, Guid organizationId, string? officeName, string category, string? propertyCode, int maxPathLength)
    {
        var parsed = ParseStoragePath(currentPath);
        if (parsed == null)
            throw new InvalidOperationException("Stored file path could not be read.");

        var (containerName, blobName) = parsed.Value;
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var sourceClient = containerClient.GetBlobClient(blobName);
        if (!await sourceClient.ExistsAsync().ConfigureAwait(false))
        {
            var missingFileName = Path.GetFileName(blobName);
            if (!string.IsNullOrWhiteSpace(missingFileName))
            {
                var existingBlobName = $"{BuildBlobDirectory(organizationId, officeName, category, propertyCode)}/{missingFileName}";
                if (!string.Equals(blobName, existingBlobName, StringComparison.OrdinalIgnoreCase))
                {
                    var existingClient = containerClient.GetBlobClient(existingBlobName);
                    if (await existingClient.ExistsAsync().ConfigureAwait(false))
                    {
                        var existingPath = BuildUrl(containerName, existingBlobName, existingClient.Uri);
                        if (existingPath.Length > maxPathLength)
                            throw new InvalidOperationException("New path is longer than the database column.");
                        return new StoredImageRelocation { FoundExisting = true, OriginalPath = currentPath, NewPath = existingPath };
                    }
                }
            }

            var copied = await CopyFromDevContainerAsync(currentPath, containerName, blobName, organizationId, officeName, category, propertyCode, maxPathLength).ConfigureAwait(false);
            if (copied != null)
                return copied;

            await DeleteBlobIfAllowedAsync(sourceClient, currentPath).ConfigureAwait(false);
            return new StoredImageRelocation { Missing = true, OriginalPath = currentPath };
        }

        var fileName = Path.GetFileName(blobName);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidOperationException("Stored file name is missing.");

        var targetBlobName = $"{BuildBlobDirectory(organizationId, officeName, category, propertyCode)}/{fileName}";
        var targetContainerName = IsProtectedContainer(containerName) ? WritableContainerName() : containerName;
        var targetContainerClient = string.Equals(targetContainerName, containerName, StringComparison.OrdinalIgnoreCase)
            ? containerClient
            : _blobServiceClient.GetBlobContainerClient(targetContainerName);
        if (!string.Equals(targetContainerName, containerName, StringComparison.OrdinalIgnoreCase))
            await CreateContainerInProductionAsync(targetContainerClient, PublicAccessType.None).ConfigureAwait(false);
        var targetClient = targetContainerClient.GetBlobClient(targetBlobName);
        var newPath = BuildUrl(targetContainerName, targetBlobName, targetClient.Uri);
        if (newPath.Length > maxPathLength)
            throw new InvalidOperationException("New path is longer than the database column.");

        var download = await sourceClient.DownloadContentAsync().ConfigureAwait(false);
        var bytes = download.Value.Content.ToArray();
        if (bytes.Length == 0)
            throw new InvalidOperationException("Stored file is empty.");

        var contentType = download.Value.Details.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
            contentType = "application/octet-stream";

        if (string.Equals(blobName, targetBlobName, StringComparison.OrdinalIgnoreCase))
        {
            return new StoredImageRelocation
            {
                AlreadyCorrect = true,
                OriginalPath = currentPath,
                NewPath = currentPath,
                Content = bytes,
                ContentType = contentType
            };
        }

        if (!IsProtectedContainer(containerName))
            await sourceClient.DeleteIfExistsAsync().ConfigureAwait(false);
        try
        {
            await UploadBytesAsync(targetClient, bytes, contentType).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (!IsProtectedContainer(containerName))
                await UploadBytesAsync(sourceClient, bytes, contentType).ConfigureAwait(false);
            throw new InvalidOperationException("New file could not be saved. The original file was put back.", ex);
        }

        return new StoredImageRelocation
        {
            AlreadyCorrect = false,
            OriginalPath = currentPath,
            NewPath = newPath,
            Content = bytes,
            ContentType = contentType
        };
    }

    private async Task<StoredImageRelocation?> CopyFromDevContainerAsync(string currentPath, string sourceContainer, string blobName, Guid organizationId, string? officeName, string category, string? propertyCode, int maxPathLength)
    {
        if (string.Equals(sourceContainer, "dev", StringComparison.OrdinalIgnoreCase))
            return null;

        var fileName = Path.GetFileName(blobName);
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var devClient = _blobServiceClient.GetBlobContainerClient("dev");
        var found = devClient.GetBlobClient(blobName);
        if (!await found.ExistsAsync().ConfigureAwait(false))
        {
            var correctedName = $"{BuildBlobDirectory(organizationId, officeName, category, propertyCode)}/{fileName}";
            if (string.Equals(correctedName, blobName, StringComparison.OrdinalIgnoreCase))
                return null;

            found = devClient.GetBlobClient(correctedName);
            if (!await found.ExistsAsync().ConfigureAwait(false))
                return null;
        }

        var download = await found.DownloadContentAsync().ConfigureAwait(false);
        var bytes = download.Value.Content.ToArray();
        if (bytes.Length == 0)
            throw new InvalidOperationException("Stored file is empty.");

        var contentType = download.Value.Details.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
            contentType = "application/octet-stream";

        var targetBlobName = $"{BuildBlobDirectory(organizationId, officeName, category, propertyCode)}/{fileName}";
        var targetContainerName = IsProtectedContainer(sourceContainer) ? WritableContainerName() : sourceContainer;
        var targetClient = _blobServiceClient.GetBlobContainerClient(targetContainerName).GetBlobClient(targetBlobName);
        var newPath = BuildUrl(targetContainerName, targetBlobName, targetClient.Uri);
        if (newPath.Length > maxPathLength)
            throw new InvalidOperationException("New path is longer than the database column.");

        await UploadBytesAsync(targetClient, bytes, contentType).ConfigureAwait(false);
        return new StoredImageRelocation
        {
            OriginalPath = currentPath,
            NewPath = newPath,
            Content = bytes,
            ContentType = contentType
        };
    }

    public async Task<IReadOnlyList<string>> ListImageUrlsAsync(Guid organizationId, string? officeName, string category, string? propertyCode)
    {
        var containerName = WritableContainerName();
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var prefix = BuildBlobDirectory(organizationId, officeName, category, propertyCode) + "/";
        var urls = new List<string>();
        await foreach (var blob in containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None).ConfigureAwait(false))
        {
            var remainder = blob.Name.Length > prefix.Length ? blob.Name[prefix.Length..] : "";
            if (string.IsNullOrWhiteSpace(remainder) || remainder.Contains('/'))
                continue;
            urls.Add(BuildUrl(containerName, blob.Name, containerClient.GetBlobClient(blob.Name).Uri));
        }
        return urls;
    }

    public async Task<IReadOnlyList<string>> ListRootImagesAsync(Guid organizationId, string? officeName, string category, DateOnly? start, DateOnly? end)
    {
        var containerName = WritableContainerName();
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var prefix = BuildBlobDirectory(organizationId, officeName, category, null) + "/";
        var urls = new List<string>();
        await foreach (var item in containerClient.GetBlobsByHierarchyAsync(BlobTraits.None, BlobStates.None, "/", prefix, CancellationToken.None).ConfigureAwait(false))
        {
            if (item.IsPrefix || item.Blob == null)
                continue;
            if (!IsWithinDates(item.Blob.Properties.LastModified, start, end))
                continue;
            urls.Add(BuildUrl(containerName, item.Blob.Name, containerClient.GetBlobClient(item.Blob.Name).Uri));
        }
        return urls;
    }

    private static bool IsWithinDates(DateTimeOffset? modified, DateOnly? start, DateOnly? end)
    {
        if (!start.HasValue && !end.HasValue)
            return true;
        if (!modified.HasValue)
            return false;

        var day = DateOnly.FromDateTime(modified.Value.UtcDateTime);
        if (start.HasValue && day < start.Value)
            return false;
        if (end.HasValue && day > end.Value)
            return false;
        return true;
    }

    public async Task RestoreStoredImageAsync(string originalPath, byte[] content, string contentType)
    {
        var parsed = ParseStoragePath(originalPath);
        if (parsed == null)
            throw new InvalidOperationException("Original file path could not be restored.");

        var (containerName, blobName) = parsed.Value;
        if (IsProtectedContainer(containerName))
        {
            _logger.LogInformation("[StorageGuard] Step=SkipRestore Container={Container} Path={Path}", containerName, originalPath);
            return;
        }

        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var sourceClient = containerClient.GetBlobClient(blobName);
        await UploadBytesAsync(sourceClient, content, contentType).ConfigureAwait(false);
    }

    private async Task UploadBytesAsync(BlobClient blobClient, byte[] content, string contentType)
    {
        if (IsProtectedContainer(blobClient.BlobContainerName))
            throw new InvalidOperationException($"Local storage cannot write to container '{blobClient.BlobContainerName}'.");

        await using var stream = new MemoryStream(content, writable: false);
        await blobClient.UploadAsync(stream, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType }
        }).ConfigureAwait(false);
    }

    private static string SanitizeContainerSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "development";
        var normalized = value.ToLowerInvariant().Trim();
        var allowed = new char[normalized.Length];
        for (int i = 0; i < normalized.Length; i++)
        {
            var c = normalized[i];
            allowed[i] = (char.IsLetterOrDigit(c) || c == '-') ? c : '-';
        }
        var result = new string(allowed).Trim('-');
        return string.IsNullOrEmpty(result) ? "development" : result.Length <= 63 ? result : result.Substring(0, 63);
    }

    /// <summary>
    /// Parses a full blob URL or path into (containerName, blobName).
    /// For http(s) URLs, extracts the path segment so URLs with spaces (e.g. "AW Primary Logo")
    /// are parsed correctly; Uri.TryCreate can fail on spaces and would use the full URL otherwise.
    /// </summary>
    private (string containerName, string blobName)? ParseStoragePath(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;

        string path;
        if (filePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || filePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var schemeEnd = filePath.IndexOf("://", StringComparison.OrdinalIgnoreCase) + 3;
            var pathStart = filePath.IndexOf('/', schemeEnd);
            if (pathStart < 0) return null;
            var pathEnd = filePath.Length;
            var q = filePath.IndexOf('?', pathStart);
            var h = filePath.IndexOf('#', pathStart);
            if (q >= 0) pathEnd = Math.Min(pathEnd, q);
            if (h >= 0) pathEnd = Math.Min(pathEnd, h);
            path = Uri.UnescapeDataString(filePath.Substring(pathStart, pathEnd - pathStart));
        }
        else
        {
            path = Uri.TryCreate(filePath, UriKind.Absolute, out var uri) && uri.IsAbsoluteUri
                ? uri.AbsolutePath
                : filePath;
        }

        path = path.TrimStart('/').TrimEnd('/');
        if (string.IsNullOrEmpty(path)) return null;
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;
        return (parts[0], string.Join("/", parts.Skip(1)));
    }

    private static string BuildUrl(string containerName, string blobName, Uri fallbackUri, string? baseUrl = null)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl))
            return $"{baseUrl.TrimEnd('/')}/{containerName}/{blobName}";

        return fallbackUri.ToString();
    }

    private string BuildUrl(string containerName, string blobName, Uri fallbackUri)
        => BuildUrl(containerName, blobName, fallbackUri, _storageSettings.AzureBlobBaseUrl);

    private static byte[] DecodeBase64(string fileContent)
    {
        if (string.IsNullOrWhiteSpace(fileContent))
            throw new ArgumentException("This file is empty. Please choose a different file.");

        // Handle: data:<mime>;base64,<data>
        if (fileContent.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var comma = fileContent.IndexOf(',');
            if (comma < 0 || comma == fileContent.Length - 1)
                throw new ArgumentException("This file could not be read. Please choose a different file.");

            var base64Data = fileContent[(comma + 1)..];
            return Convert.FromBase64String(base64Data);
        }

        // Assume raw base64
        return Convert.FromBase64String(fileContent);
    }
    #endregion
}
