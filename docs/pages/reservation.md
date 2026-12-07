# Reservation API

## 1. External Reservation Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/reservation/external

Request body: One request object containing organizationId, officeId, vendorId, and a reservations array.

### Reservations Request Object

Request-level values apply to the entire reservations array and are not repeated inside each Reservation object.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization making the request. |
| officeId | Conditional | Integer | Required in user modes that require an office context. |
| vendorId | Yes | String / GUID | Integration vendor identifier for the request. |
| reservations | Yes | Array<Reservation> | List of Reservation objects. |

### Reservation Object

The external fields propertyCode, contact, agentCode, hasPets, and depositTypeId correspond to the internal reservation fields propertyId, contactId, agentId, pets, and depositType.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| propertyCode | Yes | String | External property identifier. Maps to internal propertyId. |
| reservationTypeId | Yes | Integer / Enum | Reservation type: 0 = Individual; 1 = Corporate; 2 = Owner; 3 = Platform. Use Owner when an owner blocks the property. |
| reservationStatusId | Yes | Integer / Enum | Reservation status: 0 = PreBooking; 1 = Confirmed; 2 = CheckedIn; 3 = MonthToMonth; 4 = GaveNotice; 5 = FirstRightRefusal; 6=EarlyMoveOut; 7 = Maintenance; 8 = OwnerBlocked; 9 = ArrivalDeparture; 10 = Offline; 11 = Completed; |
| reservationNoticeId | Yes | Integer / Enum | Reservation notice: 0 = ThirtyDays; 1 = FifteenDays; 2 = FourteenDays; 3 = SixtyDays; 4 = FirmEndDate. |
| contact | Yes | Contact | Required primary Contact. For reservationTypeId 0 (Individual), entityTypeId must be 5 (Tenant). For reservationTypeId 2 (Owner), entityTypeId must be 4 (Owner). For reservationTypeId 1 (Corporate) or 3 (Platform), entityTypeId must be 5 (Tenant) and companyContact is also required. Maps to internal contactId. |
| companyContact | Conditional | Contact \| null | Required when reservationTypeId is 1 (Corporate) or 3 (Platform). entityTypeId must be 3 (Company). |
| arrivalDate | Yes | Date | Required arrival date in YYYY-MM-DD format. |
| departureDate | Yes | Date | Required departure date in YYYY-MM-DD format. |
| billingStartDate | No | Date \| null | Optional billing start date. |
| billingEndDate | No | Date \| null | Optional billing end date. |
| checkInTimeId | No | Integer / Enum \| null | Optional check-in time identifier. Defaults to 5 (4PM). Values: 1 = 12PM; 2 = 1PM; 3 = 2PM; 4 = 3PM; 5 = 4PM; 6 = 5PM. |
| checkOutTimeId | No | Integer / Enum \| null | Optional check-out time identifier. Defaults to 4 (11AM). Values: 1 = 8AM; 2 = 9AM; 3 = 10AM; 4 = 11AM; 5 = 12PM; 6 = 1PM. |
| numberOfPeople | Yes | Integer | Number of occupants. |
| billingTypeId | Yes | Integer / Enum | Billing type: 0 = Monthly; 1 = Daily; 2 = Nightly. |
| billingRate | Yes | Decimal | Reservation billing rate. |
| billingMethodId | Yes | Integer / Enum | Values: 0 = Invoice; 1 = Ach Debit; 2=Realtime; 3=CC |
| prorateTypeId | No | Integer / Enum \| null | Optional prorate type. Defaults to 0 (FirstMonth). Values: 0 = FirstMonth; 1 = SecondMonth. |
| depositTypeId | Yes | Integer / Enum | Required deposit type. Values: 0 = Deposit; 1 = CLR (Corporate Letter of Responsibility); 2 = SDW (Security Deposit Waiver). |
| deposit | Conditional | Decimal | Required when depositTypeId is 0 (Deposit) or 2 (SDW). When depositTypeId is 1 (CLR), deposit must be 0. |
| departureFee | Yes | Decimal | Departure fee. |
| tenantName | Yes | String | Required full list of names for everyone staying at the property. |
| agentCode | Yes | String | Required external agent identifier. Maps to internal agentId. |
| referenceNo | No | String \| null | Optional external reference number. |
| lockBoxCode | No | String \| null | Optional lock-box access code. |
| unitTenantCode | No | String \| null | Optional unit access code for the tenant. |
| garageCode | No | String \| null | Optional garage access code. |
| taxes | No | Decimal \| null | Optional taxes. |
| hasPets | No | Boolean \| null | Optional pets flag. Defaults to false (No). When true, petFee, numberOfPets, and petDescription are required. |
| petFee | Conditional | Decimal \| null | Required when hasPets is true. |
| numberOfPets | Conditional | Integer \| null | Required when hasPets is true. |
| petDescription | Conditional | String \| null | Required when hasPets is true. |
| maidService | No | Boolean \| null | Optional maid-service flag. Defaults to false (No). When true, maidServiceFee, frequencyId, and maidStartDate are required. |
| maidServiceFee | Conditional | Decimal \| null | Required when maidService is true. |
| frequencyId | Conditional | Integer / Enum \| null | Required when maidService is true. Frequency: 0 = NA; 1 = OneTime; 2 = Weekly; 3 = EOW; 4 = Monthly; 5 = Quarterly; 6 = BiAnnually; 7 = Annually; 8 = Daily. |
| maidStartDate | Conditional | Date \| null | Required when maidService is true. |
| maidEmail | No | String \| null | Optional maid contact email. |
| allowExtensions | No | Boolean \| null | Indicates whether extensions are allowed. |
| billedToEmployer | No | Boolean \| null | Indicates whether charges are billed to the employer. |
| collapseCharges | No | Boolean \| null | Indicates whether charges are collapsed on invoices. |
| invoiceMethodId | No | Integer / Enum \| null | Optional invoice method. Defaults to 0 (Create). Values: 0 = Create; 1 = Download; 2 = Email; 3 = Print. |
| isActive | No | Boolean \| null | Reservation active flag. |
| notes | No | String \| null | Optional reservation notes. |
| extraFeeLines | No | Array<ExtraFeeLine> \| null | Optional additional reservation fee lines. |

### Reservation Contact Rules

The contact and companyContact fields use the Contact Object defined below. For an Individual reservation, contact must be a Tenant Contact (entityTypeId 5). For an Owner reservation, contact must be an Owner Contact (entityTypeId 4). Corporate and Platform reservations require a Tenant contact (entityTypeId 5) and a companyContact (entityTypeId 3). The tenantName field contains the full list of names for everyone staying.

### Contact Object

Used by the Reservation contact and companyContact fields. The contact field is required. The companyContact field is required for Corporate and Platform reservations.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| firstName | Yes* | String | Required when a Contact is supplied; non-empty. |
| lastName | Yes* | String | Required when a Contact is supplied; non-empty. |
| email | Yes* | String | Required when a Contact is supplied; non-empty. |
| entityTypeId | Yes* | Integer / Enum | Required when a Contact is supplied. Entity type: 3 = Company; 4 = Owner; 5 = Tenant; 6 = Vendor. |
| phone | No | String \| null | Optional phone number. |
| address1 | No | String \| null | Optional street address. |
| address2 | No | String \| null | Optional second address line. |
| city | No | String \| null | Optional city. |
| state | No | String \| null | Optional state. |
| zip | No | String \| null | Optional ZIP/postal code. |
| ownerTypeId | No | Integer / Enum \| null | Owner type: 0 = Individual; 1 = Company. May be null. |
| vendorTypeId | No | Integer / Enum \| null | Vendor type: 0 = Individual; 1 = Company. May be null. |
| companyName | No | String \| null | Expected when ownerTypeId = 1 or vendorTypeId = 1 (Company). May otherwise be null. |
| cardTypeId | No | Integer / Enum \| null | Card type: 0 = Visa; 1 = MasterCard; 2 = Discover; 3 = AmericanExpress. May be null. |
| cardName | No | String \| null | Name displayed on the card. May be null. |
| cardNumber | No | String \| null | Full card number. Stored encrypted. The last four digits are derived and must not be supplied separately. May be null. |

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
        "companyName": null,
        "cardTypeId": 0,
        "cardName": "Sam Guest",
        "cardNumber": "4111111111111111"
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
      "maidEmail": "maid@example.com",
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

## 2. External Reservation Retrieval API (v1)

Purpose: Retrieve reservations for an organization and office, either as a complete list or by the caller’s externalRefNo.

### 2.1 GET Endpoints

| Purpose | URL | Query Parameters |
|---|---|---|
| Get All | GET /api/reservation/external | organizationId, officeId |
| Get One | GET /api/reservation/external/{externalRefNo} | organizationId, officeId |

Host: https://api.rentallexchange.com

Headers: X-Api-Key (individual per client, obtained from RentAll)

### 2.2 Get All Reservations

Method: GET

URL: /api/reservation/external?organizationId={guid}&officeId={id}

### 2.3 Get Reservation Detail

Method: GET

URL: /api/reservation/external/{externalRefNo}?organizationId={guid}&officeId={id}

### Query Parameters

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Identifies the requesting organization. |
| officeId | Yes | Integer | Identifies the office whose reservations are requested. |
| externalRefNo | Get One only | String (URL path) | Caller-provided external reference used to look up the reservation. |

### Response and Errors

Each returned reservation item includes reservationCode, externalRefNo, and propertyCode. The GET response uses the same reservation object format as the upsert request, with these identifiers included.

404 Not Found: A requested externalRefNo that does not exist returns 404.
