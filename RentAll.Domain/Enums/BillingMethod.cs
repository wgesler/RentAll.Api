namespace RentAll.Domain.Enums;

public enum BillingMethod
{
    Invoice = 0,
    AchDebit = 1,
    Realtime = 2,
    CreditCard = 3
}

public static class BillingMethodHelper
{
    public static bool IsCreditCard(BillingMethod billingMethod)
    {
        return billingMethod == BillingMethod.CreditCard;
    }
}
