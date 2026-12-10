# RentAll External API

## Overview

- **Host:** `https://api.rentallexchange.com`
- **OrganizationId (AvenueWest):** `280CD8DA-F1BE-41F2-AE6E-B45008CF3896`
- **Method (all endpoints):** `POST`
- **Header (all endpoints):**
  - `Content-Type: application/json`
  - `X-Api-Key: <endpoint key>`

## Authentication

Use the endpoint-specific API key in the `X-Api-Key` header.

- **Rental Lead key:** `OpTCmPTl9GzAcis2Yn7XXn8m4QhkQrBMBAt8DE+LzC+N4BmKJu17pMyxC0XTNwtR`
- **Owner/General/Ticket key:** `ILOH9vjA6NiYYM4B5xfL/akO65AxASrtuoP8gv2KOTnl5ggfNyDNvEB2Mwm3YuG0Ox4OyU+uYcYz7+mF1sd1pw`
- **Property key:** `OpTCmPTl9GzAcis2Yn7XXn8m4QhkQrBMBAt8DE+LzC+N4BmKJu17pMyxC0XTNwtP`

---

## 1) External Rental Lead Intake API (v1)

- **URL:** `/api/leads/external/rentals`

### Required fields

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `firstName` (string, non-empty)
- `lastName` (string, non-empty)
- `email` (string, valid email format)
- `phone` (string, non-empty)

### Optional fields

- `desiredLocation` (string | null)
- `propertyRefId` (string | null)
- `estimatedArrivalDate` (string | null)
- `estimatedDepartureDate` (string | null)
- `maxMonthlyBudget` (number | null, if provided must be >= 0)
- `minBedrooms` (integer | null, if provided must be >= 0)
- `numberOfOccupants` (string | null)
- `whatBringsYouToTown` (string | null)
- `howDidYouFindUs` (string | null)
- `tellUsMoreAboutHowYouFoundUs` (string | null)
- `petFriendly` (boolean | null)
- `decisionDate` (string date `YYYY-MM-DD` | null)
- `organizationName` (string | null)
- `additionalInformation` (string | null)
- `iNeedAsap` (boolean, defaults to `false` if omitted)
- `emailPhoneConsent` (boolean, defaults to `false` if omitted)
- `smsConsent` (boolean, defaults to `false` if omitted)

### Example request

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "firstName": "John",
  "lastName": "Renter",
  "email": "john.renter@example.com",
  "phone": "555-333-4444",
  "desiredLocation": "Downtown",
  "maxMonthlyBudget": 2500,
  "minBedrooms": 2,
  "emailPhoneConsent": true,
  "smsConsent": true
}
```

---

## 2) External Owner Lead Intake API (v1)

- **URL:** `/api/leads/external/owners`

### Required fields

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `firstName` (string, non-empty)
- `lastName` (string, non-empty)
- `email` (string, valid email format)
- `phone` (string, non-empty)

### Optional fields

- `locationOfProperty` (string | null)
- `programInterest` (string | null)
- `whatIsPromptingContact` (string | null)
- `timeFrame` (boolean | null)
- `targetRentReadyDate` (string date `YYYY-MM-DD` | null)
- `propertyGoals` (string | null)
- `tellUsMoreAboutYourGoals` (string | null)
- `yearsOfExperienceWithRentals` (integer | null, if provided must be >= 0)
- `tellUsMoreAboutProperty` (string | null)
- `address` (string | null)
- `city` (string | null)
- `state` (string | null)
- `zip` (string | null)
- `numberOfBeds` (string | null)
- `numberOfBaths` (string | null)
- `approxSqFootage` (string | null)
- `typeOfProperty` (string | null)
- `tellUsWhatYouLikeMostAboutYourProperty` (string | null)
- `tellUsAnyDrawbacks` (string | null)
- `preferredContactMethod` (string | null)
- `timeDateForContact` (string | null)
- `emailPhoneConsent` (boolean, defaults to `false` if omitted)
- `smsConsent` (boolean, defaults to `false` if omitted)

### Example request

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "firstName": "Olivia",
  "lastName": "Owner",
  "email": "olivia.owner@example.com",
  "phone": "555-777-8888",
  "locationOfProperty": "Austin, TX",
  "yearsOfExperienceWithRentals": 3,
  "emailPhoneConsent": true,
  "smsConsent": true
}
```

---

## 3) External General Lead Intake API (v1)

- **URL:** `/api/leads/external/general`

### Required fields

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `firstName` (string, non-empty)
- `lastName` (string, non-empty)
- `email` (string, valid email format)
- `phone` (string, non-empty)
- `message` (string, non-empty)

### Optional fields

- None

### Example request

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "firstName": "Jane",
  "lastName": "Doe",
  "email": "jane.doe@example.com",
  "phone": "555-111-2222",
  "message": "Interested in learning more."
}
```

---

## 4) External Ticket Intake API (v1)

- **URL:** `/api/ticket/external`

### Required fields

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `firstName` (string, non-empty)
- `lastName` (string, non-empty)
- `location` (string, non-empty)
- `email` (string, non-empty)
- `phone` (string, non-empty)
- `address` (string, non-empty)
- `hasPermissionToEnter` (boolean)
- `issueDescription` (string, non-empty)
- `communicationConsent` (boolean)

### Optional fields

- `smsConsent` (boolean | null)

### Example request

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "firstName": "Tina",
  "lastName": "Tenant",
  "location": "Unit 204",
  "email": "tina.tenant@example.com",
  "phone": "555-999-0000",
  "address": "123 Main St, Austin, TX 78701",
  "hasPermissionToEnter": true,
  "issueDescription": "AC is not cooling.",
  "communicationConsent": true,
  "smsConsent": true
}
```

---

## 5) External Property Intake API (v1)

- **URL:** `/api/property/external`
- **Request body:** always `{ "properties": [ ... ] }` — even a single create/update is an array of one item
- **Limits:** 1–50 properties per request; all items must share the same `organizationId`
- **Behavior (POST):** Upsert by `propertyCode`. If a property with that code already exists for the organization, it is updated. Otherwise a new property is created.
- **Behavior (PUT):** Partial update existing properties only. Each item must include the required key fields plus only the fields being changed.
- **Success response:** `200 OK` with per-item results:

```json
{
  "successCount": 1,
  "failureCount": 0,
  "results": [
    {
      "index": 0,
      "propertyCode": "EXT-1001",
      "success": true,
      "updated": false,
      "errorMessage": null,
      "property": { }
    }
  ]
}
```

- Partial failure is allowed: successful items are saved; failed items are reported in `results` with `success: false` and `errorMessage`

### Required fields (each item in `properties`)

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `propertyCode` (string, non-empty) — user-recognizable code and upsert key
- `vendorId` (string, GUID) — integration vendor identifier provided to the company
- `address1` (string, non-empty)
- `city` (string, non-empty)
- `state` (string, non-empty)
- `zip` (string, non-empty)

### Optional fields

- `owner1Id`, `owner2Id`, `owner3Id` (string GUID | null)
- `isActive` (boolean | null; defaults to `true`)
- `availableFrom`, `availableUntil` (string date | null)
- `minStay`, `maxStay` (integer | null)
- `checkInTimeId`, `checkOutTimeId` (integer | null)
- `propertyStyleId`, `propertyTypeId`, `propertyStatusId` (integer | null)
- `noticeToVacateId`, `noticeStatusId` (integer | null)
- `buildingId`, `regionId`, `areaId` (integer | null)
- `latitude`, `longitude` (number | null)
- `externalCalendars` (array of `{ propertyICalId, iCalUrl }`; `externalCalendar` string is still accepted as one URL)
- `monthlyRate`, `dailyRate`, `departureFee`, `maidServiceFee`, `petFee` (number | null)
- `monthlyUtilityAllowance` (number | null, 0 or higher) — if omitted on create, defaults to the office's utility allowance for the property's bedrooms; if omitted on update, the current value is kept
- `ownerAgreement` (https URL | null) — downloaded and stored on that property’s agreement, just below the owner/company splits. Images are compressed; a PDF is stored as a PDF. Omit it to leave the existing file.
- `bldgNo` (string | null)
- `unitLevel`, `bedrooms`, `Accommodates`, `squareFeet` (integer | null)
- `bathrooms` (number | null)
- `bedroomId1`, `bedroomId2`, `bedroomId3`, `bedroomId4`, `sofabed` (integer | null)
- `address2`, `suite`, `phone`, `communityAddress`, `neighborhood`, `crossStreet`, `view`, `mailbox` (string | null)
- Amenity and feature booleans (all optional, default `false`): `unfurnished`, `heating`, `ac`, `elevator`, `security`, `gated`, `petsAllowed`, `dogsOkay`, `catsOkay`, `smoking`, `parking`, `kitchen`, `oven`, `refrigerator`, `microwave`, `dishwasher`, `bathtub`, `washerDryerInUnit`, `washerDryerInBldg`, `tv`, `cable`, `dvd`, `streaming`, `fastInternet`, `deck`, `patio`, `yard`, `garden`, `commonPool`, `privatePool`, `jacuzzi`, `sauna`, `gym`, `onlineChecked`, `offlineChecked`
- Access/code strings (all optional): `poundLimit`, `parkingNotes`, `alarmCode`, `unitMstrCode`, `bldgMstrCode`, `bldgTenantCode`, `mailRoomCode`, `gateCode`, `trashCode`, `storageCode`, `internetNetwork`, `internetPassword`, `trashRemoval`, `amenities`, `description`, `notes`
- `trashPickupId` (integer | null)

### Upsert rules

| Existing property with same `propertyCode` | Result |
|---|---|
| Yes | Update existing property |
| No | Create new property with that code |

### Error responses

- `400 Bad Request` — validation failure, invalid `organizationId`, or invalid `officeId`
- `401 Unauthorized` — missing or invalid `X-Api-Key`

### Example request (create — POST)

```json
{
  "properties": [
    {
      "organizationId": "11111111-1111-1111-1111-111111111111",
      "officeId": 1,
      "propertyCode": "EXT-1001",
      "vendorId": "22222222-2222-2222-2222-222222222222",
      "address1": "123 Main St",
      "city": "Austin",
      "state": "TX",
      "zip": "78701",
      "bedrooms": 2,
      "bathrooms": 2,
      "monthlyRate": 3200,
      "description": "Furnished 2BR downtown unit"
    }
  ]
}
```

### Example request (update — POST upsert)

Send the same `propertyCode` with changed fields inside `properties`:

```json
{
  "properties": [
    {
      "organizationId": "11111111-1111-1111-1111-111111111111",
      "officeId": 1,
      "propertyCode": "EXT-1001",
      "vendorId": "22222222-2222-2222-2222-222222222222",
      "address1": "123 Main St",
      "city": "Austin",
      "state": "TX",
      "zip": "78701",
      "monthlyRate": 3400,
      "propertyStatusId": 1
    }
  ]
}
```

### Example request (partial update — PUT)

```json
{
  "properties": [
    {
      "organizationId": "11111111-1111-1111-1111-111111111111",
      "officeId": 1,
      "propertyCode": "EXT-1001",
      "vendorId": "22222222-2222-2222-2222-222222222222",
      "monthlyRate": 3400
    }
  ]
}
```

---

## 6) External Property Export API (v1)

- **Authentication:** same `X-Api-Key` property key as Section 5
- **Scope:** `organizationId` query parameter on every request (required)
- **Included properties:** active, online listings only (`isActive = true`, `offlineChecked = false`)
- **Partner properties:** when the requested organization has **Partner Integration** enabled, partner-organization properties are included in list/detail/photo responses

### List properties

- **Method:** `GET`
- **URL:** `/api/property/external?organizationId={guid}`
- **Success response:** `200 OK` with an array of property list items. Each item includes `organizationId`.

### Get property by code

- **Method:** `GET`
- **URL:** `/api/property/external/{propertyCode}?organizationId={guid}`
- **Behavior:** resolves the property in the requesting organization first; if not found and partner integration is enabled, searches partner organizations
- **Success response:** `200 OK` with full property detail (public-safe fields only; no owner IDs or access codes)

### Get property photos

- **Method:** `GET`
- **URL:** `/api/property/external/{propertyCode}/photos?organizationId={guid}`
- **Behavior:** same property resolution as get-by-code
- **Success response:** `200 OK` with photo metadata and image URLs/details

### Error responses

- `400 Bad Request` — missing/invalid `organizationId` or `propertyCode`
- `401 Unauthorized` — missing or invalid `X-Api-Key`
- `404 Not Found` — property not found or not eligible for export

---

## 7) External Reservation Intake API (v1)

- **URL:** `/api/reservation/external`
- **Authentication:** same `X-Api-Key` property key as Section 5
- **Request body:** always `{ "reservations": [ ... ] }` — even a single create/update is an array of one item
- **Limits:** 1–50 reservations per request; all items must share the same `organizationId`, `officeId`, and `vendorId`
- **Behavior (POST):** Create, or upsert when `referenceNo` matches an active reservation on that property
- **Success response:** `200 OK` with per-item results (`successCount`, `failureCount`, `results`)

### List reservations

- **Method:** `GET`
- **URL:** `/api/reservation/external?organizationId={guid}&officeId={id}`
- **Authentication:** same `X-Api-Key` property key as the reservation POST
- **Included reservations:** active reservations in that office
- **Success response:** `200 OK` in the same shape as the reservation upsert: `successCount`, `failureCount`, and `results`. Each result includes `propertyCode`, `referenceNo`, `externalRefNo`, `reservationCode`, and `reservation`.

### Get reservation by external reference

- **Method:** `GET`
- **URL:** `/api/reservation/external/{externalRefNo}?organizationId={guid}&officeId={id}`
- **Match:** `externalRefNo` is the caller’s reservation id
- **Success response:** `200 OK` in the same upsert shape, containing the matching reservation
- **Not found:** `404` when that external reference is not an active reservation in that office

### Required header fields

- `organizationId` (string, GUID)
- `officeId` (integer, must be > 0)
- `vendorId` (string, GUID) — same integration vendor as property intake

### Required fields (each item in `reservations`)

- `propertyCode` (string) — existing property in the organization
- `reservationTypeId` (0 Individual, 1 Corporate, 2 Owner, 3 Platform)
- `reservationStatusId` (0 PreBooking through 8 Offline)
- `reservationNoticeId` (0 ThirtyDays, 1 FifteenDays, 2 FourteenDays, 3 SixtyDays, 4 FirmEndDate)
- `agentCode` — required except when `reservationTypeId` is `2` Owner
- `tenantName` (string) — contact name
- `contact` object — `firstName`, `lastName`, `email` required. `entityTypeId` must be `5` Tenant, or `4` Owner when `reservationTypeId` is `2`
- `company` object — required when `reservationTypeId` is `1` Corporate or `3` Platform (`entityTypeId` `3`)
- `numberOfPeople`
- `billingTypeId` (0 Monthly, 1 Daily, 2 Nightly)
- `billingRate`
- `depositTypeId` (0 Deposit, 1 CLR, 2 SDW)
- `deposit` — required unless `depositTypeId` is `1` CLR, which must be `0`
- `departureFee`
- `arrivalDate`, `departureDate` (string date `YYYY-MM-DD`; departure must be after arrival)

### Optional fields (same as the reservation form)

- Identity: `referenceNo` (upsert key)
- People: `company` contact (`entityTypeId` 3) when not Corporate/Platform
- Dates/times: `billingStartDate`, `billingEndDate`, `checkInTimeId` (optional, default `5` = 4PM; `0` = 11AM through `6` = 5PM), `checkOutTimeId` (optional, default `4` = 11AM; `1` = 8AM through `8` = 3PM)
- Access: `lockBoxCode`, `unitTenantCode`, `garageCode`
- Billing: `billingMethodId` (0 Invoice, 1 AchDebit, 2 Realtime, 3 CreditCard), `prorateTypeId` (optional, default `0` FirstMonth), `taxes`, `invoiceMethodId` (optional, default `0` Create), `collapseCharges`, `billedToEmployer` (Corporate only)
- Utility: `monthlyUtilityAllowance` (0 or higher). If omitted on a new reservation, defaults to the property's value; if omitted on an update, the current value is kept
- Pets: `hasPets` (optional, default `false`). If `true`, `petFee`, `numberOfPets`, and `petDescription` are required
- Maid: `maidService` (optional, default `false`). If `true`, `maidServiceFee`, `frequencyId`, and `maidStartDate` are required. Partners do not assign a maid user.
- Extra fees: `extraFeeLines[]` with `feeDescription` and `costCodeId` required; `feeFrequencyId` defaults to `0` NA
- Flags: `allowExtensions` (default true), `isActive` (default true), `notes`
- Turnover dates only: `aCleaningDate`, `aCarpetDate`, `aInspectingDate`, and the matching `d*` dates. Maid/inspector/cleaner user ids are not accepted and stay null.

### Example request

```json
{
  "organizationId": "280CD8DA-F1BE-41F2-AE6E-B45008CF3896",
  "officeId": 1,
  "vendorId": "22222222-2222-2222-2222-222222222222",
  "reservations": [
    {
      "propertyCode": "EXT-1001",
      "referenceNo": "AIRBNB-8891",
      "tenantName": "Sam Guest",
      "agentCode": "AG-01",
      "reservationTypeId": 1,
      "reservationStatusId": 1,
      "reservationNoticeId": 0,
      "arrivalDate": "2026-10-01",
      "departureDate": "2026-10-08",
      "billingStartDate": "2026-10-01",
      "billingEndDate": "2026-10-08",
      "checkInTimeId": 5,
      "checkOutTimeId": 4,
      "lockBoxCode": "1234",
      "unitTenantCode": "7788",
      "garageCode": "99",
      "numberOfPeople": 2,
      "billingTypeId": 0,
      "billingMethodId": 0,
      "prorateTypeId": 0,
      "billingRate": 3200,
      "deposit": 500,
      "depositTypeId": 0,
      "departureFee": 150,
      "hasPets": true,
      "petFee": 50,
      "numberOfPets": 1,
      "petDescription": "Small dog",
      "maidService": true,
      "maidServiceFee": 75,
      "frequencyId": 2,
      "maidStartDate": "2026-10-01",
      "allowExtensions": true,
      "collapseCharges": false,
      "invoiceMethodId": 0,
      "isActive": true,
      "notes": "Late arrival",
      "contact": {
        "firstName": "Sam",
        "lastName": "Guest",
        "email": "sam.guest@example.com",
        "phone": "555-111-2222",
        "entityTypeId": 5
      },
      "company": {
        "firstName": "Pat",
        "lastName": "Billing",
        "email": "billing@acme.com",
        "companyName": "Acme Inc",
        "entityTypeId": 3
      },
      "extraFeeLines": [
        { "feeDescription": "Parking", "feeAmount": 25, "feeFrequencyId": 4, "costCodeId": 1 }
      ]
    }
  ]
}
```

### Error responses

- `400 Bad Request` — validation failure, invalid `organizationId`, `officeId`, or `vendorId`
- `401 Unauthorized` — missing or invalid `X-Api-Key`

---

## 8) External Contact API (v1)

- **Authentication:** same `X-Api-Key` property key as Section 5
- **Contact object:** `externalRefNo` is first and optional. Required: `firstName`, `lastName`, `email`. Every contact is saved as an Owner (`entityTypeId` 4). Do not send `entityTypeId` or `vendorTypeId`. Optional, and safe to omit: `preferredName`, `extension`, `notes`, `isActive` (new contacts default to true), `isInternational` (new contacts default to false), `ownerTypeId` (0=Individual, 1=Company; companyName is required when ownerTypeId is 1), W9 fields (`dateOfBirth`, `federalTaxClassificationId`, `ownerIdTypeId`, `identificationNumber` — hyphens are removed, then the max is 9, `ownerDocumentId`), document URLs (`documentFront`, `documentBack`, `w9` — https links; images are compressed and stored, and the contact keeps the stored path), bank fields (`bankName`, `routingNumber`, `accountNumber`, `bankAccountTypeId` — 1=PersonalChecking, 2=PersonalSavings, 3=BusinessChecking, 4=BusinessSavings; defaults to 1 — and `nameOnAccount`, which defaults to the contact's first and last name), and card fields (`cardTypeId`, `cardName`, `cardNumber`).
- **Match:** email, within the organization. The same email updates the existing owner. A different entity type on that email is rejected.

### List contacts

- **Method:** `GET`
- **URL:** `/api/contact/external?organizationId={guid}&officeId={id}`
- **Included contacts:** active Owner contacts in that office
- **Success response:** `200 OK` in the upsert batch shape: `successCount`, `failureCount`, and `results`. Each result includes `success`, `updated`, `errorMessage`, and `contact`. `contact.contactCode` is first, then `externalRefNo`. File paths are not returned. `cardNumber` and `accountNumber` are masked. `contact.properties` is that contact’s property codes.

### Get contact by externalRefNo

- **Method:** `GET`
- **URL:** `/api/contact/external/{externalRefNo}?organizationId={guid}&officeId={id}`
- **Match:** `externalRefNo` is the caller’s contact id
- **Success response:** `200 OK` in the same batch shape, containing the matching contact
- **Not found:** `404` when that externalRefNo is not an active contact in that office

### Upsert contacts

- **Method:** `POST`
- **URL:** `/api/contact/external`
- **Request body:** `{ "organizationId", "officeId", "vendorId", "contacts": [ ... ] }`
- **Limits:** 1–50 contacts per request
- **Success response:** `200 OK` with the same batch shape. `updated` is true when the email already existed.
- **Partial failure:** saved items stay saved. The response is `400` when any item fails validation, or `500` when a save throws.

