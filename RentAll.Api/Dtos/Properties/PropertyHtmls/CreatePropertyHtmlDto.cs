namespace RentAll.Api.Dtos.Properties.PropertyHtmls;

public class CreatePropertyHtmlDto
{
    public Guid PropertyId { get; set; }
    public Guid OrganizationId { get; set; }
    public string WelcomeLetter { get; set; } = string.Empty;
    public string DepartureLetter { get; set; } = string.Empty;
    public string Lease { get; set; } = string.Empty;
    public string Invoice { get; set; } = string.Empty;
    public string WorkOrder { get; set; } = string.Empty;
    public string OwnerStatement { get; set; } = string.Empty;
    public string SecurityDepositReport { get; set; } = string.Empty;
    public string LetterOfResponsibility { get; set; } = string.Empty;
    public string NoticeToVacate { get; set; } = string.Empty;
    public string CreditAuthorization { get; set; } = string.Empty;
    public string CreditApplicationBusiness { get; set; } = string.Empty;
    public string CreditApplicationIndividual { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (PropertyId == Guid.Empty)
            return (false, "Property is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (string.IsNullOrWhiteSpace(WelcomeLetter))
            return (false, "Welcome letter is required.");

        if (string.IsNullOrWhiteSpace(Lease))
            return (false, "Lease is required.");

        return (true, null);
    }

    public PropertyHtml ToModel(Guid currentUser)
    {
        return new PropertyHtml
        {
            PropertyId = PropertyId,
            OrganizationId = OrganizationId,
            WelcomeLetter = WelcomeLetter,
            DepartureLetter = DepartureLetter,
            Lease = Lease,
            Invoice = Invoice,
            WorkOrder = WorkOrder,
            OwnerStatement = OwnerStatement,
            SecurityDepositReport = SecurityDepositReport,
            LetterOfResponsibility = LetterOfResponsibility,
            NoticeToVacate = NoticeToVacate,
            CreditAuthorization = CreditAuthorization,
            CreditApplicationBusiness = CreditApplicationBusiness,
            CreditApplicationIndividual = CreditApplicationIndividual,
            IsDeleted = false,
            CreatedBy = currentUser
        };
    }
}
