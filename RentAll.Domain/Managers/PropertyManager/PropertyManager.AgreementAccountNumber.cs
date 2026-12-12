using RentAll.Domain.Helpers;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class PropertyManager
{
    #region Agreement Account Number
    // The owner's payout account number on a property agreement is stored encrypted, with only the last four in clear.

    /// <summary>
    /// Encrypts the agreement's account number when it was sent in clear. A masked value (with *) means "unchanged" and is dropped.
    /// </summary>
    public async Task ProtectAgreementAccountNumberAsync(PropertyAgreement agreement)
    {
        var raw = agreement.AccountNumber;
        if (!BankAccountNumber.IsClear(raw))
        {
            if (!string.IsNullOrWhiteSpace(raw) && raw.Contains('*'))
                agreement.AccountNumber = null;
            return;
        }

        var digits = new string(raw!.Where(char.IsDigit).ToArray());
        var lastFour = digits.Length <= 4 ? digits : digits[^4..];
        var encrypted = await _encryptionService.EncryptAsync(digits);
        await _propertyRepository.SaveEncryptedAgreementAccountNumberAsync(agreement.PropertyId, encrypted, lastFour);
        agreement.AccountNumber = null;
        agreement.AccountNumberLastFour = lastFour;
    }

    /// <summary>The agreement's full account number (as stored when still in clear); empty when none is saved.</summary>
    public async Task<string> RevealAgreementAccountNumberAsync(PropertyAgreement agreement)
    {
        if (BankAccountNumber.IsClear(agreement.AccountNumber))
            return agreement.AccountNumber!;

        var encrypted = await _propertyRepository.GetEncryptedAgreementAccountNumberAsync(agreement.PropertyId);
        if (encrypted == null || encrypted.Length == 0)
            return string.Empty;

        return await _encryptionService.DecryptAsync(encrypted);
    }
    #endregion
}
