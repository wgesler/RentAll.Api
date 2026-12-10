using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// A new property's MonthlyUtilityAllowance comes from its office: House uses UtilityHouse, 1-4 bedrooms use the
/// matching rate, and anything else uses UtilityHouse (the same rule the lease uses for {{utilityPenaltyFee}}).
/// </summary>
public static class UtilityAllowanceDefault
{
    public static decimal ForProperty(Office office, PropertyType propertyType, int bedrooms)
    {
        if (propertyType == PropertyType.House)
            return office.UtilityHouse;

        return bedrooms switch
        {
            1 => office.UtilityOneBed,
            2 => office.UtilityTwoBed,
            3 => office.UtilityThreeBed,
            4 => office.UtilityFourBed,
            _ => office.UtilityHouse
        };
    }
}
