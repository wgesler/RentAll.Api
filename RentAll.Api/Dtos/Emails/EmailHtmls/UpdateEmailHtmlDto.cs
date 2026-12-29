namespace RentAll.Api.Dtos.Emails.EmailHtmls;

public class UpdateEmailHtmlDto
{
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public string WelcomeLetter { get; set; } = string.Empty;
    public string DepartureLetter { get; set; } = string.Empty;
    public string CorporateLetter { get; set; } = string.Empty;
    public string Lease { get; set; } = string.Empty;
    public string CorporateLease { get; set; } = string.Empty;
    public string Invoice { get; set; } = string.Empty;
    public string CorporateInvoice { get; set; } = string.Empty;
    public string TenantInvoice { get; set; } = string.Empty;
    public string OwnerStatement { get; set; } = string.Empty;
    public string Schedules { get; set; } = string.Empty;
    public string MissingReceipts { get; set; } = string.Empty;
    public string BillReport { get; set; } = string.Empty;
    public string Billing { get; set; } = string.Empty;
    public string LetterSubject { get; set; } = string.Empty;
    public string DepartureSubject { get; set; } = string.Empty;
    public string LeaseSubject { get; set; } = string.Empty;
    public string InvoiceSubject { get; set; } = string.Empty;
    public string OwnerStatementSubject { get; set; } = string.Empty;
    public string ScheduleSubject { get; set; } = string.Empty;
    public string MissingReceiptsSubject { get; set; } = string.Empty;
    public string BillReportSubject { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid(Guid organizationId)
    {
        if (OrganizationId == Guid.Empty || OrganizationId != organizationId)
            return (false, "Organization is required.");

        if (string.IsNullOrWhiteSpace(WelcomeLetter))
            return (false, "Welcome letter is required.");

        if (string.IsNullOrWhiteSpace(DepartureLetter))
            return (false, "Departure letter is required.");

        if (string.IsNullOrWhiteSpace(CorporateLetter))
            return (false, "Corporate letter is required.");

        if (string.IsNullOrWhiteSpace(Lease))
            return (false, "Lease is required.");

        if (string.IsNullOrWhiteSpace(CorporateLease))
            return (false, "Corporate lease is required.");

        if (string.IsNullOrWhiteSpace(Invoice))
            return (false, "Invoice is required.");

        if (string.IsNullOrWhiteSpace(CorporateInvoice))
            return (false, "Corporate invoice is required.");

        if (string.IsNullOrWhiteSpace(OwnerStatement))
            return (false, "Owner statement is required.");

        if (string.IsNullOrWhiteSpace(Schedules))
            return (false, "Schedules template is required.");

        if (string.IsNullOrWhiteSpace(LetterSubject))
            return (false, "Letter subject is required.");

        if (string.IsNullOrWhiteSpace(DepartureSubject))
            return (false, "Departure subject is required.");

        if (string.IsNullOrWhiteSpace(LeaseSubject))
            return (false, "Lease subject is required.");

        if (string.IsNullOrWhiteSpace(InvoiceSubject))
            return (false, "Invoice subject is required.");

        if (string.IsNullOrWhiteSpace(OwnerStatementSubject))
            return (false, "Owner statement subject is required.");

        if (string.IsNullOrWhiteSpace(ScheduleSubject))
            return (false, "Schedule subject is required.");

        if (string.IsNullOrWhiteSpace(MissingReceipts))
            return (false, "Missing receipts template is required.");

        if (string.IsNullOrWhiteSpace(MissingReceiptsSubject))
            return (false, "Missing receipts subject is required.");

        if (string.IsNullOrWhiteSpace(BillReport))
            return (false, "Bill report is required.");

        if (string.IsNullOrWhiteSpace(Billing))
            return (false, "Billing is required.");

        if (string.IsNullOrWhiteSpace(BillReportSubject))
            return (false, "Bill report subject is required.");

        return (true, null);
    }

    public EmailHtml ToModel(Guid currentUser)
    {
        return new EmailHtml
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            WelcomeLetter = WelcomeLetter,
            DepartureLetter = DepartureLetter,
            CorporateLetter = CorporateLetter,
            Lease = Lease,
            CorporateLease = CorporateLease,
            Invoice = Invoice,
            CorporateInvoice = CorporateInvoice,
            TenantInvoice = TenantInvoice ?? string.Empty,
            OwnerStatement = OwnerStatement,
            Schedules = Schedules,
            MissingReceipts = MissingReceipts,
            BillReport = BillReport,
            Billing = Billing,
            LetterSubject = LetterSubject,
            DepartureSubject = DepartureSubject,
            LeaseSubject = LeaseSubject,
            InvoiceSubject = InvoiceSubject,
            OwnerStatementSubject = OwnerStatementSubject,
            ScheduleSubject = ScheduleSubject,
            MissingReceiptsSubject = MissingReceiptsSubject,
            BillReportSubject = BillReportSubject,
            ModifiedBy = currentUser
        };
    }
}
