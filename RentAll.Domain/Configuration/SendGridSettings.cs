namespace RentAll.Domain.Configuration;

public class SendGridSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string? KeyVaultUri { get; set; }

    /// <summary>
    /// When true, SendGrid may rewrite links for click analytics (breaks long URLs in some clients).
    /// Default false so listing/share URLs stay unchanged.
    /// </summary>
    public bool EnableSendGridClickTracking { get; set; }

    /// <summary>
    /// Temporary testing override: when set, every SendGrid template email is sent only to this address.
    /// </summary>
    public string? TemplateEmailTestOverrideTo { get; set; }

    /// <summary>
    /// Temporary testing override: when set, every SendGrid template email uses this From address.
    /// </summary>
    public string? TemplateEmailTestOverrideFrom { get; set; }

    /// <summary>
    /// Optional display name for TemplateEmailTestOverrideFrom.
    /// </summary>
    public string? TemplateEmailTestOverrideFromName { get; set; }

    /// <summary>
    /// When set, every email (template or not) goes only to this address: To is replaced, CC and BCC are dropped. The sender is unchanged.
    /// </summary>
    public string? OverrideRecipient { get; set; }

    /// <summary>
    /// When true (staging), nothing is sent unless OverrideRecipient is set.
    /// </summary>
    public bool OverrideRecipientRequired { get; set; }

    /// <summary>
    /// Where the public Contact Us form on the home page is sent.
    /// </summary>
    public string? ContactUsToEmail { get; set; }
}
