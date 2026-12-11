# Properties

The Properties module is the central inventory of rental accommodations managed or offered by the organization. Each property record establishes the physical characteristics, rental availability, pricing, amenities, operational information, and owner or vendor relationship.

Property information supports availability searches, quotes, reservations, lease preparation, tenant communications, maintenance, and financial management.

The list identifies each property's code, reference number, owner or vendor, status, size, lease type, property type, rate, and active state. **Office** filters the list, **Selection** filters by property characteristics (the same selection is used on the Boards), **Add** creates a property, and **Create a Quote** builds a quote from selected properties.

## Tabs

[Property](properties/property.md), [Information](properties/information.md), [Welcome Letter](properties/welcome-letter.md), [Departure Letter](properties/departure-letter.md), [Listing](properties/listing.md), and [History](properties/history.md).

## Furnished and unfurnished properties

RentAll manages both furnished and unfurnished rentals. Select **Unfurnished** on the [Property](properties/property.md) tab for an unfurnished property; its rent is then recorded with the office's unfurnished rent cost codes instead of the furnished ones (see [Settings → Offices](settings/offices.md)). Recurring monthly payments for leased properties, such as rent owed to a landlord, are tracked in the [Rent Roll](accounting/bills-receipts/rentRoll.md).

## Property statuses

Property status represents the property's current operational condition. Statuses such as Vacant, Cleaned, Inspected, and Ready let staff distinguish properties at different stages of preparation. Status is not the same as future availability: a Ready property may already have a future reservation.

| Status | Dashboard tab |
|--------|---------------|
| Vacant, Cleaned, Inspected, Ready, Maintenance | Vacant |
| Occupied | Occupied |
| Offline | Offline |

Status can be changed on the property or from the property's row on the [Boards](boards.md).

## Lease types

- **Property Management:** the organization manages the property on behalf of its owner. The property requires **Owner 1** (up to three owners). Rent invoiced for the property produces owner proceeds and management compensation according to the management agreement, and owner expenses, statements, and distributions apply.
- **Direct:** the organization leases the property and offers it to its rental clients. The property requires a **Vendor**, the party from whom the property is leased; recurring costs owed to the vendor are managed through the [Rent Roll](accounting/bills-receipts/rentRoll.md). No owner proceeds are recorded. Referral fees are available.
- **Third Party:** the organization offers accommodations through an external provider. The property requires a **Vendor**; referral fees are available.

For Direct and Third Party properties whose notice status is **Gave Notice**, **Avail-Until** is required. Partner organizations always use Direct.

Related: [Onboard a Managed Property](workflows/onboard-managed-property.md).

<!-- Screenshot: The property list. -->
