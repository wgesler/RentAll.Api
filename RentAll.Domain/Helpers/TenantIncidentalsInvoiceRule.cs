using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// On a Corporate reservation the company's invoices carry the company contact (Reservation.CompanyId).
/// An invoice on that reservation carrying any other contact is the tenant's (Tenant Incidentals) invoice.
/// </summary>
public static class TenantIncidentalsInvoiceRule
{
    public static bool IsTenantInvoice(Invoice invoice, Reservation reservation)
    {
        if (reservation.ReservationType != ReservationType.Corporate)
            return false;
        if (invoice.ContactId is not { } contactId || contactId == Guid.Empty)
            return false;
        if (reservation.CompanyId is not { } companyId || companyId == Guid.Empty)
            return false;
        return contactId != companyId;
    }

    /// <summary>True when the reservation marks anything Tenant Pays (pets, maid service or an extra fee line).</summary>
    public static bool HasTenantPaidItems(Reservation reservation)
        => reservation.ReservationType == ReservationType.Corporate
            && (reservation.TenantPaysPets || reservation.TenantPaysMaid || reservation.ExtraFeeLines.Any(line => line.TenantPays));

    /// <summary>
    /// The reservation as the company's invoice sees it: everything marked Tenant Pays is left off.
    /// Returns the reservation itself when nothing is marked, or when it is already the tenant's billing copy.
    /// </summary>
    public static Reservation BuildCompanyBillingReservation(Reservation reservation)
    {
        if (reservation.IsTenantBillingCopy || !HasTenantPaidItems(reservation))
            return reservation;

        var copy = reservation.ShallowCopy();
        if (reservation.TenantPaysPets)
            ClearPets(copy);
        if (reservation.TenantPaysMaid)
            ClearMaidService(copy);
        copy.ExtraFeeLines = reservation.ExtraFeeLines.Where(line => !line.TenantPays).ToList();
        return copy;
    }

    /// <summary>
    /// The reservation as the tenant's invoice sees it: the tenant's rent, plus the pets, maid service and extra fee
    /// lines the reservation marks Tenant Pays (same amounts, frequencies and dates as the reservation). Nothing the
    /// company pays: no security deposit, property protection, departure / administrative / application fees,
    /// referral or company markup.
    /// </summary>
    public static Reservation BuildTenantBillingReservation(Reservation reservation, TenantIncidentals tenant)
    {
        var copy = reservation.ShallowCopy();
        copy.IsTenantBillingCopy = true;
        copy.CompanyId = null;
        copy.CompanyName = null;
        copy.ContactIds = new List<Guid> { tenant.TenantContactId };
        copy.ContactName = tenant.TenantContactName ?? string.Empty;

        copy.BillingMethod = tenant.BillingMethod;
        copy.BillingType = tenant.BillingType;
        copy.BillingRate = tenant.BillingRate;
        copy.InvoiceMethod = tenant.InvoiceMethod;

        copy.DepositType = DepositType.CLR;
        copy.Deposit = 0m;
        copy.PropertyProtectionFee = 0m;
        copy.ReferralFee = false;
        copy.ReferralFlatRate = 0m;
        copy.ReferralPercentage = 0m;
        copy.DepartureFee = 0m;
        copy.AdministrativeFee = 0m;
        copy.ApplicationFee = 0m;

        if (!reservation.TenantPaysPets)
            ClearPets(copy);
        if (!reservation.TenantPaysMaid)
            ClearMaidService(copy);
        copy.ExtraFeeLines = reservation.ExtraFeeLines.Where(line => line.TenantPays).ToList();
        return copy;
    }

    private static void ClearPets(Reservation copy)
    {
        copy.HasPets = false;
        copy.PetFee = 0m;
        copy.PetSecurityDeposit = 0m;
    }

    private static void ClearMaidService(Reservation copy)
    {
        copy.MaidService = false;
        copy.MaidServiceFee = 0m;
        copy.Frequency = FrequencyType.NA;
    }
}
