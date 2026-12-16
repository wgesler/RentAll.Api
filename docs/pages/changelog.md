# What's new

Newest first. Items marked **Breaking** need a change on your side.

## 2026-12-16

**Reservation API**

- `tenantName` now holds up to 200 characters (it was 100, and longer names were cut off). A longer name is returned as an error on that reservation.

**Tenant company name (Reservation and Contact APIs)**

- A `companyName` of `N/A` on a Tenant contact is no longer saved. If an existing Tenant contact still has `N/A`, the next update clears it, even when `companyName` is not sent. `contactName` then returns the tenant's name. Leave `companyName` out when there is no company.
- A real company name is still kept when `companyName` is not sent.

## 2026-12-14

**International addresses (Property, Contact and Owner APIs)**

- Property POST/PUT accept a new optional `isInternational` (boolean). It is not returned by GET.
- On properties and on every contact (property owners and vendor, the Contact API and the Owner API), `isInternational = true` means only `address1` (and optional `address2`) is used: `city`, `state` and `zip` are not required, are not checked, and are saved blank. A Company contact that is international needs `address1` but not `city`, `state` or `zip`.

## 2026-12-10

**Property API**

- New optional field `monthlyUtilityAllowance` (number, 0 or higher) on POST/PUT, returned by GET. If omitted when a property is created, it defaults to the office's utility allowance for the property's bedrooms (0 or 1 bedroom uses the 1-bedroom rate; House or 5+ bedrooms use the house rate). If omitted on an update, the current value is kept.

**Reservation API**

- New optional field `monthlyUtilityAllowance` (number, 0 or higher) on POST, returned by GET. If omitted when a reservation is created, it defaults to the property's value. If omitted when an existing reservation is updated, the current value is kept.

## 2026-12-07

**Property API**

- Property `externalRefNo` (optional). If not supplied and the office is configured to use external reference numbers, `propertyCode` is used.
- POST and PUT handle each property in the batch on its own: valid properties are saved, invalid ones (or, for PUT, a `propertyCode` that does not exist) come back as failed items in `results`. The response is 200 unless the request itself is invalid.
- Property calendars are sent and returned as `iCalUrls`.
- GET List and Detail return `externalRefNo` and the agreement terms (`agreementType`, `agreementOwnerFlatRate`, `agreementOwnerSplit`, `agreementOfficeSplit`).
- GET List returns active properties only. GET returns only your organization's own properties.
- **Breaking:** detail lookups follow one pattern. `GET /api/property/code/{propertyCode}` looks up by RentAll's propertyCode; `GET /api/property/external/{externalRefNo}` looks up by your externalRefNo. Photos follow the same pattern (`code/{propertyCode}/photos`, `external/{externalRefNo}/photos`).
- **Breaking:** photo import status moved to `GET /api/property/code/{propertyCode}/photos/import/{importId}`.
- **Breaking:** each POST/PUT result's `property` is now the same shape GET returns. Internal IDs are no longer returned, including `propertyId` in `photoImport` and in photo import status.
- `ownerAgreement` is accepted on POST/PUT but is not returned by GET.
- `externalCalendar` (a single iCal URL) is documented; prefer `iCalUrls`.

**Contact matching (all APIs)**

- A contact's `externalRefNo` is optional on every API. When given, it is used first to find an existing contact of the same type; otherwise the contact is matched by email and type, and a new contact is created if neither matches.

**Payment cards (all APIs)**

- **Breaking:** payment card fields (`cardTypeId`, `cardName`, `cardNumber`, `contactCard`) are no longer accepted on any contact: property owners and vendor, the Owner API, the Contact API and reservation contacts. They are ignored and not saved. Cards are added through the payment interface.

**Reservation API**

- **Breaking:** POST handles each reservation on its own and always returns 200 with a result per item (it used to return 400 or 500 when any item failed).
- **Breaking:** each result's `reservation`, and every GET, now return the Reservation Response Object: request field names plus `reservationCode`, `contactName` and `companyName`. Internal IDs are no longer returned.
- **Breaking:** GET returns `{ organizationId, officeId, reservations: [...] }`.
- New `GET /api/reservation/code/{reservationCode}`. `GET /api/reservation/external/{externalRefNo}` is unchanged.
- The company contact is `companyContact`.
- `externalRefNo` is documented as required. Newly documented fields: `propertyProtectionFee`, `administrativeFee`, `applicationFee`, `petSecurityDeposit`, and the arrival/departure cleaning, carpet and inspection dates.
- Corrected check-in and check-out time values; `billingMethodId` is optional (defaults to Invoice); `agentCode` is not needed for Owner reservations.

**Owner API**

- POST handles each owner on its own; invalid owners come back as failed items and the rest still save.
- Each result includes `owner`: the owner as sent, without bank or identification data.
- New `GET /api/property/owners/external` (list), `GET /api/property/owners/external/{externalRefNo}` and `GET /api/property/owners/code/{contactCode}`.

**Contact API (newly documented)**

- **Breaking:** POST requires `entityTypeId` (3 = Company, 4 = Owner, 5 = Tenant, 6 = Vendor) and creates that type. Required fields depend on the type; vendors need `vendorTypeId`.
- **Breaking:** POST always returns 200 with a result per contact. Each result includes `contact`: the contact as sent, without bank or identification data.
- **Breaking:** GET returns `{ organizationId, officeId, contacts: [...] }` for all contact types and no longer returns bank, card or identification data.
- New `GET /api/contact/code/{contactCode}`. `GET /api/contact/external/{externalRefNo}` looks up by externalRefNo only.

**Leads & Tickets API**

- **Breaking:** responses return the lead or ticket as it was sent. Internal IDs are no longer returned.
- Newly documented fields: `notes` (rental, owner and general leads), `propertyCode` and `propertyOffice` (owner leads), `howHearAboutUs` (partner leads).
- Status codes are documented for every endpoint.
