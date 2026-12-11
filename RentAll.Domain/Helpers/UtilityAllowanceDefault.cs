using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// A new property's MonthlyUtilityAllowance comes from its office: House uses UtilityHouse, 0 (studio) or 1 bedroom uses
/// UtilityOneBed, 2-4 bedrooms use the matching rate, and 5+ bedrooms use UtilityHouse.
/// </summary>
public static class UtilityAllowanceDefault
{
    public static decimal ForProperty(Office office, PropertyType propertyType, int bedrooms)
    {
        if (propertyType == PropertyType.House)
            return office.UtilityHouse;

        return bedrooms switch
        {
            0 or 1 => office.UtilityOneBed,
            2 => office.UtilityTwoBed,
            3 => office.UtilityThreeBed,
            4 => office.UtilityFourBed,
            _ => office.UtilityHouse
        };
    }
}
