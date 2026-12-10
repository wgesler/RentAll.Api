using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Models.Accounting;
using RentAll.Infrastructure.Services;
using Xunit.Abstractions;

namespace RentAll.Test;

/// <summary>
/// Live calls to the Number sandbox, the same calls staff trigger by hand: authenticate, open the Save Card form,
/// read a saved card, charge it, save a bank account and debit it.
/// Turned on and off with NumberSandboxTests:Enabled in RentAll.Api/appsettings.Development.json (off when the sandbox is down).
/// </summary>
public class NumberSandboxTests(ITestOutputHelper output)
{
    private const decimal TestAmount = 1.00m;

    [NumberSandboxFact]
    public async Task Authenticate_ReturnsSession()
    {
        var session = await CreateSessionAsync();

        Assert.False(string.IsNullOrWhiteSpace(session.SessKey), "Number returned no session key.");
        Assert.True(session.MerchId > 0, "Number returned no merchant id.");
    }

    [NumberSandboxFact]
    public async Task CreateCardForm_ReturnsFormUrl()
    {
        var session = await CreateSessionAsync();
        var payFormUrl = await Service.CreatePayFormUrlAsync(session, new NumberPayForm
        {
            ReferenceId = "SANDBOX-TEST",
            ReferenceGuid = Guid.NewGuid(),
            RedirectUrl = Sandbox.PayResponseUrl,
            FirstName = "Sandbox",
            LastName = "Test",
            Email = "sandbox.test@rentallexchange.com",
            Phone = "3035550100",
            StreetAddress = "1 Test St",
            City = "Denver",
            State = "CO",
            Zip = "80202"
        });

        Assert.True(Uri.TryCreate(payFormUrl, UriKind.Absolute, out _), $"Number returned no form URL: '{payFormUrl}'.");
    }

    // First Data test cards: Visa 4005 5200 0000 0939, MasterCard 5405 0011 1111 1116,
    // Discover 6011 2087 0111 1117, Amex 3759 8765 4111 116. Each is saved once through the Save Card form;
    // its consent id (the CID Number returns) goes in NumberSandboxTests:CardConsentIds.
    [NumberSandboxTheory]
    [InlineData("Visa", "0939")]
    [InlineData("MasterCard", "1116")]
    [InlineData("Discover", "1117")]
    [InlineData("Amex", "1116")]
    public async Task GetConsent_ReturnsSavedCard(string cardType, string lastFour)
    {
        var consentId = Sandbox.ConsentIdFor(cardType);
        var session = await CreateSessionAsync();
        var consent = await Service.GetConsentAsync(session, consentId);

        Assert.NotNull(consent);
        Assert.Equal(consentId, consent.Id);
        Assert.True(consent.IsEnabled, $"{cardType} consent {consentId} is not enabled.");
        Assert.Equal(lastFour, consent.LastFour);
    }

    [NumberSandboxTheory]
    [InlineData("Visa")]
    [InlineData("MasterCard")]
    [InlineData("Discover")]
    [InlineData("Amex")]
    public async Task ChargeStoredCard_IsApproved(string cardType)
    {
        var consentId = Sandbox.ConsentIdFor(cardType);
        var session = await CreateSessionAsync();
        var result = await Service.ChargeStoredCardAsync(session, new NumberStoredCardCharge
        {
            ConsentId = consentId,
            Amount = TestAmount,
            ServiceDescription = "RentAll sandbox test",
            ClientRefId = "SANDBOX-TEST",
            RpGuid = Guid.NewGuid().ToString(),
            User = "RentAll.Test"
        });

        Assert.True(result.Approved, $"{cardType} charge declined: ErrCode={result.ErrCode} Message={result.Message} ErrMsg={result.ErrMsg}");
        Assert.True(result.TxId > 0, "Number returned no transaction id.");
        Assert.False(string.IsNullOrWhiteSpace(result.TxnCode), "Number returned no approval code.");
    }

    // First Data partial authorization test card (exp 12/28): Discover 6011 2087 0333 1119 asks $1169.10 and gets $584.55.
    // The partial Visa (4005 5717 0222 2222) declines the $0 card check, so it can't be saved as a card on file.
    [NumberSandboxTheory]
    [InlineData("Discover", "1169.10", "584.55")]
    public async Task ChargePartialAuthCard_IsPartiallyApproved(string cardType, string requested, string expectedApproved)
    {
        var amount = decimal.Parse(requested);
        var consentId = Sandbox.ConsentIdFor("PartialCardConsentIds", cardType);
        var session = await CreateSessionAsync();
        var result = await ChargeAsync(session, consentId, amount);
        Write(cardType, amount, result);

        Assert.True(result.Approved, $"{cardType} partial card was declined: ErrCode={result.ErrCode} ErrMsg={result.ErrMsg} RespMsg={result.RespMsg}");
        Assert.True(result.IsPartialApproval, $"{cardType} was approved but not as a partial approval.");
        var approved = result.ApprovedTotal > 0 ? result.ApprovedTotal : result.AuthorizedAmount;
        Assert.Equal(decimal.Parse(expectedApproved), approved);
    }

    [NumberSandboxFact]
    public async Task DebitSavedBankAccount_IsApproved()
    {
        Assert.True(Sandbox.BankConsentId > 0,
            "Set NumberSandboxTests:BankConsentId in appsettings.Development.json to the consent id of the saved test bank account.");

        var session = await CreateSessionAsync();
        var debit = await Service.ChargeBankAccountAsync(session, Sandbox.BankConsentId, TestAmount);

        Assert.True(debit.Approved, $"Debit declined: ErrCode={debit.ErrCode} Message={debit.Message} ErrMsg={debit.ErrMsg}");
        Assert.True(debit.TxId > 0, "Number returned no transaction id.");
    }

    [NumberSandboxFact]
    public async Task SaveBankAccount_ThenDebit_IsApproved()
    {
        Assert.False(string.IsNullOrWhiteSpace(Sandbox.RoutingNumber) || string.IsNullOrWhiteSpace(Sandbox.AccountNumber),
            "Set NumberSandboxTests:RoutingNumber and AccountNumber (the sandbox test bank account) in appsettings.Development.json.");

        var session = await CreateSessionAsync();
        var saved = await Service.CreateAchConsentAsync(session, new NumberAchConsentRequest
        {
            RoutingNumber = Sandbox.RoutingNumber,
            AccountNumber = Sandbox.AccountNumber,
            AccountType = NumberAchAccountType.PersonalChecking,
            FirstName = "Sandbox",
            LastName = "Test",
            Email = "sandbox.test@rentallexchange.com",
            ServiceDescription = "RentAll sandbox test",
            ClientRefId = "SANDBOX-TEST",
            RpGuid = Guid.NewGuid().ToString()
        });

        Assert.True(saved.Saved, $"Bank account not saved: ErrCode={saved.ErrCode} ErrMsg={saved.ErrMsg} RespMsg={saved.RespMsg}");

        var debit = await Service.ChargeBankAccountAsync(session, saved.ConsentId, TestAmount);

        Assert.True(debit.Approved, $"Debit declined: ErrCode={debit.ErrCode} Message={debit.Message} ErrMsg={debit.ErrMsg}");
        Assert.True(debit.TxId > 0, "Number returned no transaction id.");
    }

    private static Task<NumberStoredCardChargeResult> ChargeAsync(NumberSession session, long consentId, decimal amount)
        => Service.ChargeStoredCardAsync(session, new NumberStoredCardCharge
        {
            ConsentId = consentId,
            Amount = amount,
            ServiceDescription = "RentAll sandbox test",
            ClientRefId = "SANDBOX-TEST",
            RpGuid = Guid.NewGuid().ToString(),
            User = "RentAll.Test"
        });

    private void Write(string cardType, decimal amount, NumberStoredCardChargeResult result)
        => output.WriteLine($"{cardType} {amount:0.00}: Approved={result.Approved} Partial={result.IsPartialApproval} ApprovedTotal={result.ApprovedTotal} Authorized={result.AuthorizedAmount} TxID={result.TxId} TxnCode={result.TxnCode} ErrCode={result.ErrCode} ErrMsg={result.ErrMsg} RespMsg={result.RespMsg}");

    private static readonly SandboxSettings Sandbox = SandboxSettings.Load();

    private static readonly NumberService Service = new(
        Options.Create(Sandbox.NumberSettings),
        new SimpleHttpClientFactory(),
        NullLogger<NumberService>.Instance);

    // The local development secrets (number-acct-code--default / number-token--default).
    private static Task<NumberSession> CreateSessionAsync()
        => Service.CreateSessionAsync("number-acct-code--default", "number-token--default");

    private sealed class SimpleHttpClientFactory : IHttpClientFactory
    {
        private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(60) };
        public HttpClient CreateClient(string name) => Client;
    }

    internal sealed class SandboxSettings
    {
        public bool Enabled { get; private init; }
        public Dictionary<string, Dictionary<string, long>> ConsentIds { get; private init; } = new(StringComparer.OrdinalIgnoreCase);
        public long BankConsentId { get; private init; }
        public string RoutingNumber { get; private init; } = string.Empty;
        public string AccountNumber { get; private init; } = string.Empty;
        public NumberSettings NumberSettings { get; private init; } = new();
        // Where the app sends the payer back after saving a card (the pay-response page).
        public string PayResponseUrl => $"{(NumberSettings.PaymentPagesBaseUrl ?? "http://localhost:4100").TrimEnd('/')}/payments/pay-response/sandbox-test";

        public const string OffMessage = "Number sandbox tests are off. Set NumberSandboxTests:Enabled to true in RentAll.Api/appsettings.Development.json to run them.";

        public static SandboxSettings Load()
        {
            var path = FindSettings("appsettings.Development.json");
            if (path == null)
                return new SandboxSettings();

            // Same as the app: appsettings.json, with appsettings.Development.json on top.
            using var development = Parse(path);
            using var baseSettings = FindSettings("appsettings.json") is { } basePath ? Parse(basePath) : null;
            var root = development.RootElement;
            var tests = root.TryGetProperty("NumberSandboxTests", out var t) ? t : default;
            var number = root.TryGetProperty("NumberSettings", out var n) ? n : default;
            var baseNumber = baseSettings != null && baseSettings.RootElement.TryGetProperty("NumberSettings", out var b) ? b : default;
            string? Setting(string name) => Read(number, name) ?? Read(baseNumber, name);

            return new SandboxSettings
            {
                Enabled = tests.ValueKind == JsonValueKind.Object && tests.TryGetProperty("Enabled", out var enabled) && enabled.ValueKind == JsonValueKind.True,
                ConsentIds = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["CardConsentIds"] = ReadConsentIds(tests, "CardConsentIds"),
                    ["PartialCardConsentIds"] = ReadConsentIds(tests, "PartialCardConsentIds")
                },
                BankConsentId = long.TryParse(Read(tests, "BankConsentId"), out var bankConsentId) ? bankConsentId : 0,
                RoutingNumber = Read(tests, "RoutingNumber") ?? string.Empty,
                AccountNumber = Read(tests, "AccountNumber") ?? string.Empty,
                NumberSettings = new NumberSettings
                {
                    KeyVaultUri = Setting("KeyVaultUri"),
                    // Always the sandbox host, whatever the app is pointed at.
                    ApiBaseUrl = "https://easypay5.com/APIcardProcNumber/v1.0.0/",
                    EIndex = Setting("EIndex"),
                    PostUrl = Setting("PostUrl"),
                    RedirectUrl = Setting("RedirectUrl"),
                    PaymentPagesBaseUrl = Setting("PaymentPagesBaseUrl")
                }
            };
        }

        public long ConsentIdFor(string cardType) => ConsentIdFor("CardConsentIds", cardType);

        public long ConsentIdFor(string group, string cardType)
        {
            long consentId = 0;
            Assert.True(ConsentIds.TryGetValue(group, out var ids) && ids.TryGetValue(cardType, out consentId) && consentId > 0,
                $"Set NumberSandboxTests:{group}:{cardType} in appsettings.Development.json to the consent id of the saved {cardType} test card.");
            return consentId;
        }

        private static Dictionary<string, long> ReadConsentIds(JsonElement tests, string group)
        {
            var ids = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            if (tests.ValueKind == JsonValueKind.Object && tests.TryGetProperty(group, out var section) && section.ValueKind == JsonValueKind.Object)
            {
                foreach (var card in section.EnumerateObject())
                {
                    if (long.TryParse(Read(section, card.Name), out var id))
                        ids[card.Name] = id;
                }
            }
            return ids;
        }

        private static string? Read(JsonElement section, string name)
        {
            if (section.ValueKind != JsonValueKind.Object || !section.TryGetProperty(name, out var value))
                return null;
            var text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static JsonDocument Parse(string path)
            => JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        private static string? FindSettings(string fileName)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                var candidate = Path.Combine(directory.FullName, "RentAll.Api", fileName);
                if (File.Exists(candidate))
                    return candidate;
                directory = directory.Parent;
            }
            return null;
        }
    }
}

/// <summary>Skipped unless NumberSandboxTests:Enabled is true in RentAll.Api/appsettings.Development.json.</summary>
internal sealed class NumberSandboxFactAttribute : FactAttribute
{
    public NumberSandboxFactAttribute()
    {
        if (!NumberSandboxTests.SandboxSettings.Load().Enabled)
            Skip = NumberSandboxTests.SandboxSettings.OffMessage;
    }
}

internal sealed class NumberSandboxTheoryAttribute : TheoryAttribute
{
    public NumberSandboxTheoryAttribute()
    {
        if (!NumberSandboxTests.SandboxSettings.Load().Enabled)
            Skip = NumberSandboxTests.SandboxSettings.OffMessage;
    }
}
