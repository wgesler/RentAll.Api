using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Managers;

public class OrganizationManager : IOrganizationManager
{
    private const int UniqueCodeAttemptLimit = 1_000_000;
    private const int CodeSequenceResetThreshold = 1_000_000_000;
    private readonly Guid systemOrganizationId = Guid.Empty;
    private readonly ICommonRepository _commonRepository;
    private readonly IOrganizationRepository _organizationRepository;

    public OrganizationManager(ICommonRepository commonRepository, IOrganizationRepository organizationRepository)
    {
        _commonRepository = commonRepository;
        _organizationRepository = organizationRepository;
    }

    public async Task<string> GenerateEntityCodeAsync()
    {
        EntityType entityType = EntityType.Organization;
        var prefix = entityType.ToCode();
        for (var attempt = 0; attempt < UniqueCodeAttemptLimit; attempt++)
        {
            int nextNumber = await GetNextEntityCodeNumberAsync(systemOrganizationId, entityType);
            var code = EntityCodeFormatting.Format(prefix, nextNumber);
            if (!await _organizationRepository.ExistsByOrganizationCodeAsync(code))
                return code;
        }

        throw new InvalidOperationException("Unable to generate a unique organization code.");
    }

    public async Task<string> GenerateEntityCodeAsync(Guid organizationId, EntityType entityType)
    {
        var prefix = entityType.ToCode();
        int nextNumber = await GetNextEntityCodeNumberAsync(organizationId, entityType);
        var code = EntityCodeFormatting.Format(prefix, nextNumber);

        return code;
    }

    public async Task<IReadOnlyList<CodeSequence>> GetCodeSequencesAsync(Guid organizationId)
    {
        var sequences = await _commonRepository.GetCodeSequencesAsync(organizationId);
        return (sequences ?? []).ToList();
    }

    public async Task ResetEntityCodeSequenceAsync(Guid organizationId, EntityType entityType, int nextNumber = 0)
    {
        await _commonRepository.ResetCodeSequenceAsync(organizationId, (int)entityType, entityType.ToString(), nextNumber);
    }

    async Task<int> GetNextEntityCodeNumberAsync(Guid organizationId, EntityType entityType)
    {
        var nextNumber = await _commonRepository.GetNextCodeAsync(organizationId, (int)entityType, entityType.ToString());
        if (nextNumber < CodeSequenceResetThreshold)
            return nextNumber;

        await ResetEntityCodeSequenceAsync(organizationId, entityType, 0);
        return await _commonRepository.GetNextCodeAsync(organizationId, (int)entityType, entityType.ToString());
    }

    #region State Forms
    /// <summary>
    /// The state forms for the owner form: the forms for the requested state when one is given, otherwise the "XX" forms
    /// (for every state) plus the owner's state. Only two-letter state codes are used.
    /// </summary>
    public async Task<List<StateForm>> GetOwnerFormStateFormsAsync(Guid organizationId, string ownerStateCode, string? stateCode)
    {
        var requestedStates = string.IsNullOrWhiteSpace(stateCode)
            ? new[] { "XX", ownerStateCode }
                .Where(state => !string.IsNullOrWhiteSpace(state) && state.Length == 2)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray()
            : new[] { stateCode.Trim().ToUpperInvariant() }
                .Where(state => state.Length == 2)
                .ToArray();

        var allForms = new List<StateForm>();
        foreach (var requestedStateCode in requestedStates)
        {
            var stateForms = await _organizationRepository.GetStateFormsAsync(organizationId.ToString(), requestedStateCode);
            allForms.AddRange(stateForms ?? Enumerable.Empty<StateForm>());
        }

        return allForms;
    }
    #endregion
}
