namespace RentAll.Api.Dtos.Properties.PropertyHtmls;

public class UpdatePropertyHtmlDto
{
    public Guid PropertyId { get; set; }
    public Guid? OrganizationId { get; set; }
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

        if (string.IsNullOrWhiteSpace(WelcomeLetter))
            return (false, "Welcome letter is required.");

        if (string.IsNullOrWhiteSpace(Lease))
            return (false, "Lease is required.");

        return (true, null);
    }

    public PropertyHtml ToModel(Guid currentUser, Guid currentOrganization)
    {
        return new PropertyHtml
        {
            PropertyId = PropertyId,
            OrganizationId = currentOrganization,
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
            ModifiedBy = currentUser
        };
    }
}
