namespace RentAll.Domain.Configuration;

public class NumberSettings
{
    public string? KeyVaultUri { get; set; }

    /// <summary>
    /// Number REST API base address (same server for sandbox and production), e.g. https://easypay5.com/APIcardProcNumber/v1.0.0/.
    /// Required: Number calls stop when it is blank.
    /// </summary>
    public string? ApiBaseUrl { get; set; }
    public string? PostUrl { get; set; }
    public string? RedirectUrl { get; set; }

    /// <summary>
    /// Base address of the RentAll web app (e.g. https://www.rentallexchange.com). Relative payment page URLs
    /// (Accounting.PaymentPage rows starting with "/", like RentAll's own /payments/pay-request) are resolved against it.
    /// </summary>
    public string? PaymentPagesBaseUrl { get; set; }
    public string? EIndex { get; set; }

    /// <summary>
    /// Optional Key Vault secret names that override the per-organization and office ones (number-acct-code--{suffix}--{office},
    /// number-token--{suffix}--{office}). Set only for local development; leave blank in production.
    /// </summary>
    public string? AcctCodeSecretName { get; set; }
    public string? TokenSecretName { get; set; }

    /// <summary>
    /// Optional Merchant ID that overrides each office's own (Accounting Office settings) on every Number call. Set only for
    /// local development, to the sandbox merchant; leave blank in production.
    /// </summary>
    public int? MerchId { get; set; }
}
