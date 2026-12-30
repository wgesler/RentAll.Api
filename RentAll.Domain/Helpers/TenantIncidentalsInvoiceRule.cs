using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// The invoice kind says whose invoice it is: Tenant Incidentals invoices are the tenant's; Standard invoices are the
/// company's (or the guest's) and are the only ones that cover the reservation's nights for the company.
/// </summary>
public static class TenantIncidentalsInvoiceRule
{
    public static bool IsTenantInvoice(Invoice invoice)
        => invoice.InvoiceKindId == (int)InvoiceKind.TenantIncidentals;

    /// <summary>True for the invoice that bills the reservation's nights (Standard); Manual, Referral and Work Order invoices never do.</summary>
    public static bool IsStandardInvoice(Invoice invoice)
        => invoice.InvoiceKindId == (int)InvoiceKind.Standard;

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
