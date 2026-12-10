using RentAll.Api.Logging;
using RentAll.Domain.Constants;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RentAll.Api.Services;

/// <summary>
/// Logs every request RentAll sends to Number and its response, in full, so they can be viewed and copied into an
/// email for Number's support. One row per call: Logging.NumberMessageLog when Number answers without an error;
/// Logging.AccountingErrorLog (Trigger "Number{Action}", with the request and the response) when there is no response,
/// an HTTP error, FunctionOk=false, a non-zero ErrCode, or a declined sign-in. A declined card is a normal answer.
/// Sign-in credentials and session keys are masked, and bank account and routing numbers are cut to their last four digits.
/// </summary>
public class NumberHttpLoggingHandler : DelegatingHandler
{
    private const int MaxMessageLength = 2500;
    private const int MaxTriggerLength = 50;

    // Authenticate sends AcctCode/Token and returns SessKey; never write those to the log.
    private static readonly Regex SecretFields = new(@"(""(?:AcctCode|Token|SessKey)""\s*:\s*"")[^""]*("")", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    // ACH sends full bank numbers: keep only the last four digits ("AccountNumber":"****0256").
    private static readonly Regex BankNumbers = new(@"(""(?:AccountNumber|RoutingNumber)""\s*:\s*"")[^""]*?(\d{0,4})("")", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // What each Number endpoint does, as named in the log.
    private static readonly Dictionary<string, string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Authenticate"] = "Authenticate",
        ["CardSale/InitForm"] = "CreateCardForm",
        ["Query/ConsentAnnual_FullDetail"] = "GetConsent",
        ["ConsentAnnual/ChargeStoredCard"] = "ChargeStoredCard",
        ["ACH/Combo"] = "SaveBankAccount",
        ["ACH/ProcPayment"] = "ChargeBankAccount"
    };

    private readonly ILoggingRepository _loggingRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<NumberHttpLoggingHandler> _logger;

    public NumberHttpLoggingHandler(ILoggingRepository loggingRepository, IAccountingRepository accountingRepository, IHttpContextAccessor httpContextAccessor, ILogger<NumberHttpLoggingHandler> logger)
    {
        _loggingRepository = loggingRepository;
        _accountingRepository = accountingRepository;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        var url = request.RequestUri?.ToString() ?? string.Empty;
        var action = ResolveAction(request.RequestUri);
        var httpContext = _httpContextAccessor.HttpContext;
        var organizationId = ApplicationLogLogger.ResolveOrganizationId(httpContext);
        var officeId = ApplicationLogLogger.ResolveInt(httpContext, "officeId");
        var watch = Stopwatch.StartNew();

        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            await LogNumberErrorAsync(organizationId, officeId, action, $"Number {action} failed: no response after {watch.ElapsedMilliseconds}ms: {ex.Message}", Mask(requestBody), null);
            throw;
        }

        // Read the body into memory so the caller can still read it after we do.
        string? responseBody = null;
        if (response.Content != null)
        {
            await response.Content.LoadIntoBufferAsync();
            responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        }

        var statusCode = (int)response.StatusCode;
        var error = FindError(response.IsSuccessStatusCode, statusCode, responseBody, IsQuery(request.RequestUri));
        if (error != null)
        {
            await LogNumberErrorAsync(organizationId, officeId, action, $"Number {action} failed: HTTP {statusCode} {watch.ElapsedMilliseconds}ms {error}", Mask(requestBody), Mask(responseBody));
            return response;
        }

        await LogNumberMessageAsync(new NumberMessageLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            Action = action,
            Method = request.Method.Method,
            Url = url,
            StatusCode = statusCode,
            ElapsedMs = (int)watch.ElapsedMilliseconds,
            Request = Mask(requestBody),
            Response = Mask(responseBody)
        });
        return response;
    }

    // Never let a log write break a payment: a failed write goes to the Application Log instead.
    private async Task LogNumberMessageAsync(NumberMessageLog log)
    {
        try
        {
            await _loggingRepository.AddNumberMessageLogAsync(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ApplicationError:NumberMessageLog Action={Action} NumberMessageLog row was not saved.", log.Action);
        }
    }

    private async Task LogNumberErrorAsync(Guid? organizationId, int? officeId, string action, string message, string? request, string? response)
    {
        var trigger = "Number" + action;
        try
        {
            await _accountingRepository.LogAccountingErrorAsync(new AccountingError
            {
                OrganizationId = organizationId ?? SystemConstants.SystemOrganizationId,
                OfficeId = officeId,
                Trigger = trigger.Length <= MaxTriggerLength ? trigger : trigger[..MaxTriggerLength],
                Message = message.Length <= MaxMessageLength ? message : message[..MaxMessageLength],
                Request = request,
                Response = response,
                CreatedBy = SystemConstants.SystemUserId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ApplicationError:NumberMessageLog Action={Action} Accounting Error row was not saved: {Message}", action, message);
        }
    }

    // Number answers most errors with HTTP 200: the result object inside the body says whether the call worked.
    // Queries answer "no records" with FunctionOk=false and ErrCode 0; that is a normal result (same rule as NumberService).
    private static string? FindError(bool isSuccessStatusCode, int statusCode, string? responseBody, bool isQuery)
    {
        if (!isSuccessStatusCode)
            return $"HTTP {statusCode}";
        if (string.IsNullOrWhiteSpace(responseBody))
            return "Empty response";

        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return "Response is not JSON";
        }

        // Number wraps each answer in one named result ({"AuthenticateResult":{...}}, {"PaymentInitResult":{...}}).
        var result = root;
        if (root.ValueKind == JsonValueKind.Object)
        {
            var properties = root.EnumerateObject().ToList();
            if (properties.Count == 1 && properties[0].Value.ValueKind == JsonValueKind.Object)
                result = properties[0].Value;
        }
        if (result.ValueKind != JsonValueKind.Object)
            return null;

        var errCode = ReadText(result, "ErrCode");
        var errMsg = ReadText(result, "ErrMsg");
        var hasErrCode = !string.IsNullOrWhiteSpace(errCode) && errCode != "0";
        if (result.TryGetProperty("FunctionOk", out var functionOk) && functionOk.ValueKind == JsonValueKind.False && (hasErrCode || !isQuery))
            return $"FunctionOk=false ErrCode={errCode} ErrMsg={errMsg}";
        if (hasErrCode)
            return $"ErrCode={errCode} ErrMsg={errMsg}";
        if (result.TryGetProperty("AuthSuccess", out var authSuccess) && authSuccess.ValueKind == JsonValueKind.False)
            return $"AuthSuccess=false RespMsg={ReadText(result, "RespMsg")}";
        return null;
    }

    private static string? ReadText(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
            return null;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }

    private static bool IsQuery(Uri? uri)
    {
        return (uri?.AbsolutePath ?? string.Empty).Contains("/Query/", StringComparison.OrdinalIgnoreCase);
    }

    // The endpoint after the version segment (".../v1.0.0/CardSale/InitForm" gives "CardSale/InitForm"), named by Actions.
    private static string ResolveAction(Uri? uri)
    {
        var path = uri?.AbsolutePath ?? string.Empty;
        var marker = path.IndexOf("/v1.0.0/", StringComparison.OrdinalIgnoreCase);
        var endpoint = marker >= 0 ? path[(marker + "/v1.0.0/".Length)..].Trim('/') : path.Trim('/');
        if (Actions.TryGetValue(endpoint, out var action))
            return action;

        var last = endpoint.Split('/').LastOrDefault();
        return string.IsNullOrWhiteSpace(last) ? "Call" : last.Replace("_", string.Empty);
    }

    private static string? Mask(string? body)
    {
        return string.IsNullOrEmpty(body) ? body : BankNumbers.Replace(SecretFields.Replace(body, "$1***$2"), "$1****$2$3");
    }
}
