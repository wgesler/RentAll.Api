# Reservation API

## 1. External Reservation Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/reservation/external

Request body: One request object containing organizationId, officeId, vendorId, and a reservations array (1–50 reservations per request).

Upsert: each reservation is matched to an existing one by propertyCode and externalRefNo. If a match is found it is updated; otherwise a new reservation is created. Each reservation is handled on its own; one bad reservation does not stop the rest.

### Reservations Request Object

Request-level values apply to the entire reservations array and are not repeated inside each Reservation object.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization making the request. |
| officeId | Yes | Integer | Office receiving the reservations. Must be > 0. |
| vendorId | Yes | String / GUID | Integration vendor identifier for the request. |
| reservations | Yes | Array<Reservation> | List of Reservation objects. 1–50 items per request. |

### Reservation Object

The external fields propertyCode, contact, agentCode, hasPets, and depositTypeId correspond to the internal reservation fields propertyId, contactId, agentId, pets, and depositType.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| propertyCode | Yes | String | RentAll's propertyCode for the property being reserved. |
| externalRefNo | Yes | String | Your reference for this reservation. Used with propertyCode to match it on later requests, and for GET /external/{externalRefNo}. Max 100 characters. |
| reservationTypeId | Yes | Integer / Enum | Reservation type: 0 = Individual; 1 = Corporate; 2 = Owner; 3 = Platform. Use Owner when an owner blocks the property. |
| reservationStatusId | Yes | Integer / Enum | Reservation status: 0 = PreBooking; 1 = Confirmed; 2 = CheckedIn; 3 = MonthToMonth; 4 = GaveNotice; 5 = FirstRightOfRefusal; 6 = EarlyMoveOut; 7 = Maintenance; 8 = OwnerBlocked; 9 = ArrivalDeparture; 10 = Offline; 11 = CheckedOut. |
| reservationNoticeId | Yes | Integer / Enum | Reservation notice: 0 = ThirtyDays; 1 = FifteenDays; 2 = FourteenDays; 3 = SixtyDays; 4 = FirmEndDate. |
| contact | Yes | Contact | Required primary Contact. For reservationTypeId 0 (Individual), 1 (Corporate) or 3 (Platform), entityTypeId must be 5 (Tenant). For reservationTypeId 2 (Owner), entityTypeId must be 4 (Owner). Corporate and Platform reservations also require <span class="new">companyContact</span>. |
| <span class="new">companyContact</span> | Conditional | Contact \| null | Required when reservationTypeId is 1 (Corporate) or 3 (Platform). entityTypeId must be 3 (Company). |
| arrivalDate | Yes | Date | Required arrival date in YYYY-MM-DD format. |
| departureDate | Yes | Date | Required departure date in YYYY-MM-DD format. |
| billingStartDate | No | Date \| null | Optional billing start date. |
| billingEndDate | No | Date \| null | Optional billing end date. |
| checkInTimeId | No | Integer / Enum \| null | Check-in time: 0 = 11AM; 1 = 12PM; 2 = 1PM; 3 = 2PM; 4 = 3PM; 5 = 4PM; 6 = 5PM. Defaults to 5 (4PM). |
| checkOutTimeId | No | Integer / Enum \| null | Check-out time: 1 = 8AM; 2 = 9AM; 3 = 10AM; 4 = 11AM; 5 = 12PM; 6 = 1PM; 7 = 2PM; 8 = 3PM. Defaults to 4 (11AM). |
| numberOfPeople | Yes | Integer | Number of occupants. Must be 0 or higher. |
| billingTypeId | Yes | Integer / Enum | Billing type: 0 = Monthly; 1 = Daily; 2 = Nightly. |
| billingRate | Yes | Decimal | Reservation billing rate. Must be 0 or higher. |
| billingMethodId | No | Integer / Enum \| null | Billing method: 0 = Invoice; 1 = AchDebit; 2 = Realtime; 3 = CreditCard. Defaults to 0 (Invoice). |
| prorateTypeId | No | Integer / Enum \| null | Optional prorate type. Defaults to 0 (FirstMonth). Values: 0 = FirstMonth; 1 = SecondMonth. |
| depositTypeId | Yes | Integer / Enum | Required deposit type. Values: 0 = Deposit; 1 = CLR (Corporate Letter of Responsibility); 2 = SDW (Security Deposit Waiver). |
| deposit | Conditional | Decimal | Required when depositTypeId is 0 (Deposit) or 2 (SDW). When depositTypeId is 1 (CLR), deposit must be 0. |
| departureFee | Yes | Decimal | Departure fee. Must be 0 or higher. |
| tenantName | Yes | String | Required full list of names for everyone staying at the property. |
| agentCode | Conditional | String | Your agent code in RentAll. Required unless reservationTypeId is 2 (Owner); ignored for Owner reservations. |
| propertyProtectionFee | No | Decimal \| null | Property protection fee. Must be 0 or higher. Defaults to 0. |
| administrativeFee | No | Decimal \| null | Administrative fee. Must be 0 or higher. Defaults to 0. |
| applicationFee | No | Decimal \| null | Application fee. Must be 0 or higher. Defaults to 0. |
| <span class="new">monthlyUtilityAllowance</span> | No | Decimal \| null | Monthly utility allowance. Must be 0 or higher. If omitted on a new reservation, defaults to the property's monthlyUtilityAllowance. If omitted when updating an existing reservation, the current value is kept. |
| referenceNo | No | String \| null | Optional external reference number. |
| lockBoxCode | No | String \| null | Optional lock-box access code. |
| unitTenantCode | No | String \| null | Optional unit access code for the tenant. |
| garageCode | No | String \| null | Optional garage access code. |
| taxes | No | Decimal \| null | Optional taxes. |
| hasPets | No | Boolean \| null | Optional pets flag. Defaults to false (No). When true, petFee, numberOfPets, and petDescription are required. |
| petFee | Conditional | Decimal \| null | Required when hasPets is true. |
| numberOfPets | Conditional | Integer \| null | Required when hasPets is true. |
| petDescription | Conditional | String \| null | Required when hasPets is true. |
| petSecurityDeposit | No | Decimal \| null | Pet security deposit. Must be 0 or higher. Defaults to 0. |
| maidService | No | Boolean \| null | Optional maid-service flag. Defaults to false (No). When true, maidServiceFee, frequencyId, and maidStartDate are required. |
| maidServiceFee | Conditional | Decimal \| null | Required when maidService is true. |
| frequencyId | Conditional | Integer / Enum \| null | Required when maidService is true. Frequency: 0 = NA; 1 = OneTime; 2 = Weekly; 3 = EOW; 4 = Monthly; 5 = Quarterly; 6 = BiAnnually; 7 = Annually; 8 = Daily. |
| maidStartDate | Conditional | Date \| null | Required when maidService is true. |
| allowExtensions | No | Boolean \| null | Whether extensions are allowed. Defaults to true. |
| billedToEmployer | No | Boolean \| null | Whether charges are billed to the employer. Corporate reservations only; defaults to false. |
| collapseCharges | No | Boolean \| null | Whether charges are collapsed on invoices. Defaults to false. |
| invoiceMethodId | No | Integer / Enum \| null | Optional invoice method. Defaults to 0 (Create). Values: 0 = Create; 1 = Download; 2 = Email; 3 = Print. |
| aCleaningDate | No | Date \| null | Arrival cleaning date (YYYY-MM-DD). |
| aCarpetDate | No | Date \| null | Arrival carpet cleaning date (YYYY-MM-DD). |
| aInspectingDate | No | Date \| null | Arrival inspection date (YYYY-MM-DD). |
| dCleaningDate | No | Date \| null | Departure cleaning date (YYYY-MM-DD). |
| dCarpetDate | No | Date \| null | Departure carpet cleaning date (YYYY-MM-DD). |
| dInspectingDate | No | Date \| null | Departure inspection date (YYYY-MM-DD). |
| isActive | No | Boolean \| null | Reservation active flag. Defaults to true. |
| notes | No | String \| null | Optional reservation notes. |
| extraFeeLines | No | Array<ExtraFeeLine> \| null | Optional additional reservation fee lines. |

### Reservation Contact Rules

The contact and <span class="new">companyContact</span> fields use the Contact Object defined below. For an Individual reservation, contact must be a Tenant Contact (entityTypeId 5). For an Owner reservation, contact must be an Owner Contact (entityTypeId 4). Corporate and Platform reservations require a Tenant contact (entityTypeId 5) and a <span class="new">companyContact</span> (entityTypeId 3). The tenantName field contains the full list of names for everyone staying.

### Contact Object

Used by the Reservation contact and <span class="new">companyContact</span> fields. The contact field is required. The <span class="new">companyContact</span> field is required for Corporate and Platform reservations. Contacts are matched to existing contacts of the same type by externalRefNo, then email. Payment card fields are not accepted on reservation contacts and are ignored; cards are added through the payment interface.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| externalRefNo | No | String | Optional. When given, it is used first to find an existing contact of the same type; if none matches (or it is not given), the contact is matched by email and type, and a new contact is created if neither matches. Max 100 characters. |
| firstName | Yes\* | String | Required when a Contact is supplied; non-empty. |
| lastName | Yes\* | String | Required when a Contact is supplied; non-empty. |
| email | Yes\* | String | Required when a Contact is supplied; non-empty. |
| entityTypeId | Yes\* | Integer / Enum | Required when a Contact is supplied. Entity type: 3 = Company; 4 = Owner; 5 = Tenant; 6 = Vendor. |
| phone | No | String \| null | Phone number. Max 25 characters. |
| extension | No | String \| null | Phone extension. Max 20 characters. |
| preferredName | No | String \| null | Preferred name. Max 100 characters. |
| notes | No | String \| null | Contact notes. Max 250 characters. |
| address1 | No | String \| null | Street address. Max 100 characters. |
| address2 | No | String \| null | Second address line. |
| city | No | String \| null | City. Max 100 characters. |
| state | No | String \| null | 2-letter US code or full state name. |
| zip | No | String \| null | ZIP/postal code. Max 10 characters. |
| ownerTypeId | No | Integer / Enum \| null | Owner type: 0 = Individual; 1 = Company. |
| vendorTypeId | No | Integer / Enum \| null | Vendor type: 0 = Individual; 1 = Company. |
| companyName | Conditional | String \| null | Required when ownerTypeId = 1 (Company). Optional otherwise. |
| isInternational | No | Boolean \| null | Whether this is an international contact. Defaults to false. |
| isActive | No | Boolean \| null | Whether the contact is active. Defaults to true. |
| propertyManagedBy | No | Integer / Enum \| null | Property managed by: 0 = Owner; 1 = PropertyManagementCompany. |
| dateOfBirth | No | String \| null | Date of birth in YYYY-MM-DD format. |
| federalTaxClassificationId | No | Integer / Enum \| null | Federal tax classification: 0 = IndividualProprietor; 1 = CCorporation; 2 = SCorporation; 3 = Partnership; 4 = TrustEstate. |
| ownerIdTypeId | No | Integer / Enum \| null | Owner ID type: 0 = SocialSecurity; 1 = EmployerIdentification. |
| identificationNumber | No | String \| null | Tax or identification number. Hyphens are removed; max 9 characters after that. Stored securely; never returned. |
| ownerDocumentId | No | Integer / Enum \| null | Owner document type: 0 = DriversLicense; 1 = Passport; 2 = IdCard. |
| documentFront | No | String \| null | HTTPS URL for the front of the identification document; downloaded in background. |
| documentBack | No | String \| null | HTTPS URL for the back of the identification document; downloaded in background. |
| w9 | No | String \| null | HTTPS URL for the W-9 document; downloaded in background. |
| bankName | No | String \| null | Bank name. Max 250 characters. |
| routingNumber | No | String \| null | Bank routing number. Max 50 characters. |
| accountNumber | No | String \| null | Bank account number, 4 to 34 digits. Stored encrypted; never returned. |
| bankAccountTypeId | No | Integer / Enum \| null | Bank account type: 1 = PersonalChecking; 2 = PersonalSavings; 3 = BusinessChecking; 4 = BusinessSavings. Defaults to PersonalChecking. |
| nameOnAccount | No | String \| null | Name on the bank account. Max 100 characters. Defaults to the contact's name. |

### Extra Fee Object

Used by the Reservation extraFeeLines array. Description, frequency, and cost code are required for every supplied fee line.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| feeDescription | Yes | String | Fee description. |
| feeAmount | No | Decimal \| null | Fee amount. |
| feeFrequencyId | Yes | Integer / Enum | Fee frequency: 0 = NA; 1 = OneTime; 2 = Weekly; 3 = EOW; 4 = Monthly; 5 = Quarterly; 6 = BiAnnually; 7 = Annually; 8 = Daily. |
| costCodeId | Yes | Integer | Cost code identifier. |

### Example Reservation Request

```json
{
  "organizationId": "280CD8DA-F1BE-41F2-AE6E-B45008CF3896",
  "officeId": 1,
  "vendorId": "22222222-2222-2222-2222-222222222222",
  "reservations": [
    {
      "propertyCode": "EXT-1001",
      "externalRefNo": "RES-5001",
      "reservationTypeId": 1,
      "reservationStatusId": 1,
      "reservationNoticeId": 0,
      "contact": {
        "firstName": "Sam",
        "lastName": "Guest",
        "email": "sam.guest@example.com",
        "phone": "555-111-2222",
        "address1": "100 Main St",
        "address2": "Apt 4",
        "city": "Austin",
        "state": "TX",
        "zip": "78701",
        "entityTypeId": 5,
        "ownerTypeId": 0,
        "companyName": null
      },
      "companyContact": {
        "firstName": "Pat",
        "lastName": "Billing",
        "email": "billing@acme.com",
        "phone": "555-222-0000",
        "companyName": "Acme Inc",
        "entityTypeId": 3,
        "ownerTypeId": 1
      },
      "arrivalDate": "2026-10-01",
      "departureDate": "2026-10-31",
      "billingStartDate": "2026-10-01",
      "billingEndDate": "2026-10-31",
      "checkInTimeId": 5,
      "checkOutTimeId": 4,
      "numberOfPeople": 2,
      "billingTypeId": 0,
      "billingRate": 3200,
      "billingMethodId": 3,
      "prorateTypeId": 0,
      "depositTypeId": 0,
      "deposit": 500,
      "departureFee": 150,
      "tenantName": "Sam Guest",
      "agentCode": "AG-01",
      "referenceNo": "AIRBNB-8891",
      "lockBoxCode": "1234",
      "unitTenantCode": "7788",
      "garageCode": "99",
      "taxes": 0,
      "hasPets": true,
      "petFee": 50,
      "numberOfPets": 1,
      "petDescription": "Small dog",
      "maidService": true,
      "maidServiceFee": 75,
      "frequencyId": 2,
      "maidStartDate": "2026-10-01",
      "allowExtensions": true,
      "billedToEmployer": true,
      "collapseCharges": false,
      "invoiceMethodId": 0,
      "isActive": true,
      "notes": "Late arrival",
      "extraFeeLines": [
        {
          "feeDescription": "Parking",
          "feeAmount": 25,
          "feeFrequencyId": 4,
          "costCodeId": 1
        }
      ]
    }
  ]
}
```

### Responses

Each reservation in the batch is handled on its own. Valid reservations are saved; invalid ones come back as failed items with an `errorMessage`. One bad reservation does not stop the rest.

| Status | When |
|---|---|
| 200 OK | The request was processed. Check each item in `results`. |
| 400 Bad Request | A request-level problem: `organizationId`, `officeId`, `vendorId`, a missing or empty `reservations` array, or more than 50 reservations. Nothing is saved. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |

**Result item fields**

| Field | Format/Type | Description |
|---|---|---|
| index | Integer | Position of the reservation in the request's `reservations` array. |
| propertyCode | String | The property's code. |
| referenceNo | String \| null | The reservation's referenceNo. |
| externalRefNo | String \| null | Your reference for the reservation. |
| reservationCode | String \| null | RentAll's code for the reservation. Null when the item failed. |
| success | Boolean | Whether this reservation was saved. |
| updated | Boolean | `true` when an existing reservation was updated; `false` when a new one was created. |
| errorMessage | String \| null | Why this reservation failed. |
| reservation | Reservation \| null | The saved reservation, in the same shape GET returns (see Reservation Response Object). Null when the item failed. |

```json
{
  "successCount": 1,
  "failureCount": 0,
  "results": [
    {
      "index": 0,
      "propertyCode": "EXT-1001",
      "referenceNo": null,
      "externalRefNo": "RES-5001",
      "reservationCode": "R-000000001",
      "success": true,
      "updated": false,
      "errorMessage": null,
      "reservation": { "reservationCode": "R-000000001", "externalRefNo": "RES-5001", "propertyCode": "EXT-1001" }
    }
  ]
}
```

The `reservation` example is shortened; the full shape is the Reservation Response Object below.

## 2. External Reservation Retrieval API (v1)

Purpose: Retrieve reservations for an organization and office, either as a complete list or by the caller’s externalRefNo.

### 2.1 GET Endpoints

| Purpose | URL | Query Parameters |
|---|---|---|
| Get All | GET /api/reservation/external | organizationId, officeId |
| Get One by code | GET /api/reservation/code/{reservationCode} | organizationId, officeId |
| Get One by externalRefNo | GET /api/reservation/external/{externalRefNo} | organizationId, officeId |

Host: https://api.rentallexchange.com

Headers: X-Api-Key (individual per client, obtained from RentAll)

### 2.2 Get All Reservations

Method: GET

URL: /api/reservation/external?organizationId={guid}&officeId={id}

### 2.3 Get Reservation Detail

Method: GET

URL: /api/reservation/code/{reservationCode}?organizationId={guid}&officeId={id}

URL: /api/reservation/external/{externalRefNo}?organizationId={guid}&officeId={id}

`code/...` looks up by RentAll's `reservationCode`; `external/...` looks up by your `externalRefNo` only.

### Query Parameters

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Identifies the requesting organization. |
| officeId | Yes | Integer | Identifies the office whose reservations are requested. |
| externalRefNo | Get One only | String (URL path) | Caller-provided external reference used to look up the reservation. |

### Status Codes

| Status | When |
|---|---|
| 200 OK | The request succeeded. |
| 400 Bad Request | A missing or invalid `organizationId` or `officeId`, an `officeId` that does not belong to the organization, or no reservationCode/externalRefNo in the URL. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 404 Not Found | Get One endpoints only: "Reservation not found". |
| 500 Internal Server Error | An unexpected server error. |

### Response

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "reservations": [ { "reservationCode": "R-000000001", "externalRefNo": "RES-5001", "propertyCode": "EXT-1001" } ]
}
```

Get One returns the same shape with the matching reservation. Each item is a Reservation Response Object.

### Reservation Response Object

Returned by GET and in each POST result. Field names match the request. Contacts are not returned; only their names. No internal IDs are returned.

| Field | Format/Type | Description |
|---|---|---|
| reservationCode | String | RentAll's code for the reservation. |
| externalRefNo | String \| null | Your reference for the reservation. |
| propertyCode | String | The property's code. |
| referenceNo | String \| null | Reference number. |
| contactName | String \| null | Name of the primary contact. |
| companyName | String \| null | Name of the company (Corporate and Platform reservations). |
| reservationTypeId | Integer | See the request field. |
| reservationStatusId | Integer | See the request field. |
| reservationNoticeId | Integer | See the request field. |
| tenantName | String \| null | Everyone staying at the property. |
| numberOfPeople | Integer | Number of occupants. |
| arrivalDate, departureDate | Date | YYYY-MM-DD. |
| billingStartDate, billingEndDate | Date \| null | YYYY-MM-DD. |
| checkInTimeId, checkOutTimeId | Integer | See the request fields. |
| lockBoxCode, unitTenantCode, garageCode | String \| null | Access codes. |
| billingTypeId, billingRate, billingMethodId, prorateTypeId | Integer / Decimal | See the request fields. |
| depositTypeId, deposit | Integer / Decimal | See the request fields. |
| departureFee, propertyProtectionFee, administrativeFee, applicationFee, taxes | Decimal | Fees. |
| <span class="new">monthlyUtilityAllowance</span> | Decimal | Monthly utility allowance. |
| hasPets, petFee, petSecurityDeposit, numberOfPets, petDescription | Mixed | Pet details. |
| maidService, maidServiceFee, frequencyId, maidStartDate | Mixed | Maid service details. maidStartDate is null when maidService is false. |
| allowExtensions, billedToEmployer, collapseCharges | Boolean | See the request fields. |
| invoiceMethodId | Integer | See the request field. |
| aCleaningDate, aCarpetDate, aInspectingDate, dCleaningDate, dCarpetDate, dInspectingDate | Date \| null | Turnover dates. |
| notes | String \| null | Reservation notes. |
| isActive | Boolean | Whether the reservation is active. |
| extraFeeLines | Array\<ExtraFeeLine\> | feeDescription, feeAmount, feeFrequencyId, costCodeId. |
