# Property API

## Property Intake (POST / PUT)

**Host:** https://api.rentallexchange.com

**Methods:** POST (upsert) \| PUT (partial update)

**URL:** /api/property/external

**Request body:** One request object containing organizationId,
officeId, vendorId, and a properties array.

**Limits:** 1–50 properties per request.

**Behavior (POST):** Upsert by propertyCode. If a property with that
code already exists for the organization, it is updated. Otherwise, a
new property is created.

**Behavior (PUT):** Partial update of existing properties only.
Request-level identifiers are supplied once; each property item
identifies the property by propertyCode and includes the fields being
changed.

### Headers

- Content-Type (application/json)

- X-Api-Key (Individual per client, get from RentAll)

### Request Object

The Header contains the request-level fields. These values apply to the
entire properties array and are not repeated inside each Property
object.

| Parameter  | Required | Format/Type   | Description                                   |
|----------------|--------------|-------------------|---------------------------------------------------|
| organizationId | Yes          | String / GUID     | Organization making the request.                  |
| officeId       | Yes          | Integer           | Office receiving the property data. Must be \> 0. |
| vendorId       | Yes          | String / GUID     | Integration vendor identifier for the request.    |
| properties     | Yes          | Array\<Property\> | List of property objects. 1–50 items per request. |

### Property Object

**Important:** organizationId, officeId, and vendorId are no longer
fields on the Property object. They belong to the outer request object
above.

Owner / Vendor Requirement: Every property must supply either owner1 or
vendor. When propertyLeaseTypeId = 0 (PropertyManagement), owner1 is
required and vendor is not allowed. When propertyLeaseTypeId = 1 (Direct) or 2 (ThirdParty),
vendor is required.

| Parameter          | Required | Format/Type           | Description                                                                                                                                   |
|------------------------|--------------|---------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------|
| propertyCode           | Yes          | String                    | Property identifier / upsert key.                                                                                                                 |
| externalRefNo | No           | String \| null            | External reference number for the property. If not supplied and the office is configured to use external reference numbers, propertyCode is used. Max 100 characters. |
| propertyLeaseTypeId    | Yes          | Integer                   | Property lease type: 0 = PropertyManagement; 1 = Direct; 2 = ThirdParty. |
| owner1                 | Yes/No       | Contact \| null           | Primary owner Contact. Required when propertyLeaseTypeId = 0 (PropertyManagement). |
| owner2                 | No           | Contact \| null           | Owner contact object.                                                                                                                             |
| owner3                 | No           | Contact \| null           | Owner contact object.                                                                                                                             |
| vendor                 | Yes/No       | Contact \| null           | Vendor Contact. Required when propertyLeaseTypeId = 1 (Direct) or 2 (ThirdParty). Not allowed when propertyLeaseTypeId = 0. |
| photos                 | No           | Array\<PhotoUrl\> \| null | Property photo URL item objects. Up to 25 per property; no duplicate URLs. |
| address1               | Yes          | String                    | Property street address.                                                                                                                          |
| address2               | No           | String \| null            | Additional address information.                                                                                                                   |
| suite                  | No           | String \| null            | Suite / unit / apartment.                                                                                                                         |
| city                   | Yes\*        | String                    | City. <span class="new">\*Not required when isInternational = true.</span> |
| state                  | Yes\*        | String                    | State: 2-letter US code or full state name. <span class="new">\*Not required or checked when isInternational = true.</span> |
| zip                    | Yes\*        | String                    | ZIP / postal code. Max 10 characters. <span class="new">\*Not required when isInternational = true.</span> |
| <span class="new">isInternational</span> | No | Boolean \| null | International property. Defaults to false on POST; if omitted on PUT, the current value is kept. <span class="new">When true, the address is international: only address1 (and optional address2) is used. city, state and zip are not required, are not checked, and are saved blank.</span> Not returned by GET. |
| bedrooms               | Yes          | Integer                   | Number of bedrooms. Defaults to 0 if omitted on POST. |
| bathrooms              | Yes          | Decimal                   | Number of bathrooms; decimals supported. Defaults to 0 if omitted on POST. |
| accommodates           | Yes          | Integer                   | Maximum occupants accommodated. Defaults to 0 if omitted on POST. |
| squareFeet             | Yes          | Integer                   | Property square footage. Defaults to 0 if omitted on POST. |
| propertyStyleId        | Yes          | Integer                   | Property style: 0 = Standard; 1 = Corporate; 2 = Vacation. Defaults to 0 if omitted on POST. |
| propertyTypeId         | Yes          | Integer / Enum            | Property type: 1 = Apartment; 2 = Bungalow; 3 = Boat; 4 = Chalet; 5 = Condo; 6 = Cottage; 7 = Flat; 8 = House; 9 = Loft; 10 = Office; 11 = Penthouse; 12 = Room; 13 = RV; 14 = Studio; 15 = Townhouse; 16 = Villa; 17 = Hotel. 0 is not allowed. |
| monthlyRate            | Yes          | Decimal                   | Monthly rental rate. Defaults to 0 if omitted on POST. |
| dailyRate              | Yes          | Decimal                   | Daily rental rate. Defaults to 0 if omitted on POST. |
| departureFee           | No           | Decimal \| null           | Departure fee.                                                                                                                                    |
| maidServiceFee         | No           | Decimal \| null           | Maid service fee.                                                                                                                                 |
| petFee                 | No           | Decimal \| null           | Pet fee.                                                                                                                                          |
| monthlyUtilityAllowance | No          | Decimal \| null           | Monthly utility allowance. Must be 0 or higher. If omitted on POST, defaults to the office's utility allowance for the property's bedrooms (0 or 1 bedroom uses the 1-bedroom rate, 2-4 bedrooms use the matching rate, House or 5+ bedrooms use the house rate). If omitted on PUT, the current value is kept. |
| agreementType          | No           | Integer / Enum \| null    | Agreement type: 0 = FlatRate; 1 = Percentage; 2 = Minimum.                                                                                        |
| agreementOwnerFlatRate | No           | Decimal \| null           | Owner flat-rate amount.                                                                                                                           |
| agreementOwnerSplit    | No           | Decimal \| null           | Owner percentage split, 0–100. When both splits are supplied they must add up to 100. |
| agreementOfficeSplit   | No           | Decimal \| null           | Office percentage split, 0–100. When both splits are supplied they must add up to 100. |
| ownerAgreement         | No           | String / URL \| null      | Public HTTPS URL for the owner agreement document.                                                                                                |
| iCalUrls               | No           | Array\<String\> \| null   | External iCal calendar URLs for the property. Each item must be a string.                                                                         |
| externalCalendar | No | String \| null | A single iCal URL. Added to iCalUrls; prefer iCalUrls. |
| description            | Yes          | String                    | Property description.                                                                                                                             |
| isActive               | No           | Boolean \| null           | Property active flag.                                                                                                                             |
| minStay                | No           | Integer \| null           | Minimum stay.                                                                                                                                     |
| maxStay                | No           | Integer \| null           | Maximum stay.                                                                                                                                     |
| checkInTimeId          | No           | Integer \| null           | Check-in time: 0 = 11AM; 1 = 12PM; 2 = 1PM; 3 = 2PM; 4 = 3PM; 5 = 4PM; 6 = 5PM. Defaults to 4PM. |
| checkOutTimeId         | No           | Integer \| null           | Check-out time: 1 = 8AM; 2 = 9AM; 3 = 10AM; 4 = 11AM; 5 = 12PM; 6 = 1PM; 7 = 2PM; 8 = 3PM. Defaults to 11AM. |
| bedroomId1             | No           | Integer / Enum \| null    | Bed type: 0 = Unknown; 1 = King; 2 = Queen; 3 = Double; 4 = Twin; 5 = TwoTwins; 6 = DayBed; 7 = SofaBed. |
| bedroomId2             | No           | Integer / Enum \| null    | Bed type: 0 = Unknown; 1 = King; 2 = Queen; 3 = Double; 4 = Twin; 5 = TwoTwins; 6 = DayBed; 7 = SofaBed. |
| bedroomId3             | No           | Integer / Enum \| null    | Bed type: 0 = Unknown; 1 = King; 2 = Queen; 3 = Double; 4 = Twin; 5 = TwoTwins; 6 = DayBed; 7 = SofaBed. |
| bedroomId4             | No           | Integer / Enum \| null    | Bed type: 0 = Unknown; 1 = King; 2 = Queen; 3 = Double; 4 = Twin; 5 = TwoTwins; 6 = DayBed; 7 = SofaBed. |
| neighborhood           | No           | String \| null            | Neighborhood.                                                                                                                                     |
| crossStreet            | No           | String \| null            | Cross street.                                                                                                                                     |
| view                   | No           | String \| null            | Property view.                                                                                                                                    |
| mailbox                | No           | String \| null            | Mailbox information.                                                                                                                              |
| unfurnished            | No           | Boolean \| null           | Unfurnished flag.                                                                                                                                 |
| heating                | No           | Boolean \| null           | Heating.                                                                                                                                          |
| ac                     | No           | Boolean \| null           | Air conditioning.                                                                                                                                 |
| elevator               | No           | Boolean \| null           | Elevator.                                                                                                                                         |
| security               | No           | Boolean \| null           | Security.                                                                                                                                         |
| gated                  | No           | Boolean \| null           | Gated.                                                                                                                                            |
| petsAllowed            | No           | Boolean \| null           | Pets allowed.                                                                                                                                     |
| dogsOkay               | No           | Boolean \| null           | Dogs allowed.                                                                                                                                     |
| catsOkay               | No           | Boolean \| null           | Cats allowed.                                                                                                                                     |
| poundLimit             | No           | String \| null            | Pet weight limit.                                                                                                                                 |
| smoking                | No           | Boolean \| null           | Smoking allowed.                                                                                                                                  |
| parking                | No           | Boolean \| null           | Parking available.                                                                                                                                |
| parkingNotes           | No           | String \| null            | Parking details.                                                                                                                                  |
| kitchen                | No           | Boolean \| null           | Kitchen.                                                                                                                                          |
| oven                   | No           | Boolean \| null           | Oven.                                                                                                                                             |
| refrigerator           | No           | Boolean \| null           | Refrigerator.                                                                                                                                     |
| microwave              | No           | Boolean \| null           | Microwave.                                                                                                                                        |
| dishwasher             | No           | Boolean \| null           | Dishwasher.                                                                                                                                       |
| bathtub                | No           | Boolean \| null           | Bathtub.                                                                                                                                          |
| washerDryerInUnit      | No           | Boolean \| null           | Washer/dryer in unit.                                                                                                                             |
| washerDryerInBldg      | No           | Boolean \| null           | Washer/dryer in building.                                                                                                                         |
| tv                     | No           | Boolean \| null           | TV is supplied in the Unit.                                                                                                                       |
| cable                  | No           | Boolean \| null           | Cable is supplied in the Unit.                                                                                                                    |
| dvd                    | No           | Boolean \| null           | DVD is supplied in the Unit.                                                                                                                      |
| streaming              | No           | Boolean \| null           | Streaming.                                                                                                                                        |
| fastInternet           | No           | Boolean \| null           | Fast internet.                                                                                                                                    |
| deck                   | No           | Boolean \| null           | Deck.                                                                                                                                             |
| patio                  | No           | Boolean \| null           | Patio.                                                                                                                                            |
| yard                   | No           | Boolean \| null           | Yard.                                                                                                                                             |
| garden                 | No           | Boolean \| null           | Garden.                                                                                                                                           |
| commonPool             | No           | Boolean \| null           | Common pool.                                                                                                                                      |
| privatePool            | No           | Boolean \| null           | Private pool.                                                                                                                                     |
| jacuzzi                | No           | Boolean \| null           | Jacuzzi.                                                                                                                                          |
| sauna                  | No           | Boolean \| null           | Sauna.                                                                                                                                            |
| gym                    | No           | Boolean \| null           | Gym.                                                                                                                                              |
| amenities              | No           | String \| null            | Additional amenities.                                                                                                                             |


### Nested Objects

The Property object can contain embedded Contact and PhotoUrl objects.
Their structures are defined below.

#### Contact Object

Used by owner1, owner2, owner3, and vendor. Every property must supply
either owner1 or vendor. For PropertyManagement, owner1 is required. For
Direct or ThirdParty, vendor is required.

Payment card fields are not accepted on contacts and are ignored; cards are added through the payment interface.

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
| <span class="new">isInternational</span> | No | Boolean \| null | Whether this is an international contact. Defaults to false. <span class="new">When true, the address is international: only address1 (and optional address2) is used. city, state and zip are not required, are not checked, and are saved blank.</span> |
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

#### PhotoUrl Object

Used by the Property photos array. Each item identifies one property
photo by URL and display order.

| Parameter | Required | Format/Type | Description                                                    |
|---------------|--------------|-----------------|--------------------------------------------------------------------|
| url           | Yes          | String          | Public HTTPS image URL. RentAll downloads the image from this URL. |
| sortOrder     | Yes          | Integer         | Display order for the photo. Must be 0 or higher.                  |

### Example Request (Create / Update)

The same request structure is used for POST upsert and PUT partial
update. This example shows the nested owner Contact and PhotoUrl data
embedded directly in the Property.

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "vendorId": "22222222-2222-2222-2222-222222222222",
  "properties": [
    {
      "propertyCode": "EXT-1001",
      "propertyLeaseTypeId": 0,
      "owner1": {
        "firstName": "Olivia",
        "lastName": "Owner",
        "email": "olivia.owner@example.com",
        "entityTypeId": 4,
        "phone": "555-777-8888",
        "address1": "500 Owner Lane",
        "city": "Austin",
        "state": "TX",
        "zip": "78701",
        "ownerTypeId": 0
      },
      "photos": [
        {
          "url": "https://example.com/listings/ext-1001/front.jpg",
          "sortOrder": 1
        },
        {
          "url": "https://example.com/listings/ext-1001/living-room.jpg",
          "sortOrder": 2
        }
      ],
      "address1": "123 Main St",
      "city": "Austin",
      "state": "TX",
      "zip": "78701",
      "bedrooms": 2,
      "bathrooms": 2,
      "accommodates": 4,
      "squareFeet": 1200,
      "propertyStyleId": 0,
      "propertyTypeId": 5,
      "monthlyRate": 3200,
      "dailyRate": 175,
      "agreementType": 1,
      "agreementOwnerFlatRate": null,
      "agreementOwnerSplit": 75,
      "agreementOfficeSplit": 25,
      "ownerAgreement": "https://example.com/owner-agreement.pdf",
      "iCalUrls": [
        "https://example.com/ext-1001.ics",
        "https://calendar.example.com/ext-1001.ics"
      ],
      "description": "Furnished 2BR downtown condo",
      "isActive": true
    }
  ]
}
```

### Responses

Each property in the batch is handled on its own. Valid properties are saved; invalid ones (or, for PUT, a `propertyCode` that does not exist) come back as failed items. One bad property does not stop the rest.

| Status | When |
|---|---|
| 200 OK | The request was processed. Check each item in `results`. |
| 400 Bad Request | A request-level problem: `organizationId`, `officeId`, `vendorId`, a missing `properties` array, or more than 50 properties. Nothing is saved. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |

**Response body (200)**

```json
{
  "successCount": 1,
  "failureCount": 1,
  "results": [
    {
      "index": 0,
      "propertyCode": "EXT-1001",
      "success": true,
      "updated": false,
      "errorMessage": null,
      "property": {
        "propertyCode": "EXT-1001",
        "externalRefNo": "EXT-1001",
        "propertyLeaseTypeId": 0,
        "address1": "123 Main St",
        "city": "Austin",
        "state": "TX",
        "zip": "78701",
        "monthlyRate": 3200,
        "dailyRate": 175,
        "primaryPhotoUrl": null
      },
      "photoImport": {
        "importId": "33333333-3333-3333-3333-333333333333",
        "propertyCode": "EXT-1001",
        "status": "Pending",
        "photoCount": 2
      },
      "photoImportError": null
    },
    {
      "index": 1,
      "propertyCode": "EXT-1002",
      "success": false,
      "updated": false,
      "errorMessage": "Property not found",
      "property": null,
      "photoImport": null,
      "photoImportError": null
    }
  ]
}
```

**Result item fields**

| Field | Format/Type | Description |
|---|---|---|
| index | Integer | Position of the property in the request's `properties` array. |
| propertyCode | String | The property's code. |
| success | Boolean | Whether this property was saved. |
| updated | Boolean | `true` when an existing property was updated; `false` when a new one was created. |
| errorMessage | String \| null | Why this property failed. |
| property | Property \| null | The saved property, in the same shape GET returns (no contact information). Null when the item failed. `primaryPhotoUrl` may be null until photos finish downloading. |
| photoImport | PhotoImport \| null | Present when photos were supplied and queued for download. |
| photoImportError | String \| null | Set if the property saved but its photos could not be queued. |

**PhotoImport object**

Photos are downloaded in the background after the property is saved. Use `importId` with the Photo Import Status endpoint below to check progress.

| Field | Format/Type | Description |
|---|---|---|
| importId | String / GUID | Identifies this photo import. |
| propertyCode | String | The property's code. |
| status | String | Pending, InProgress, Completed, Partial or Failed. |
| photoCount | Integer | Number of photos queued. |

### Photo Import Status

**Method:** GET

**URL:**
/api/property/code/{propertyCode}/photos/import/{importId}?organizationId={guid}&officeId={id}&vendorId={guid}

**Query Parameters**

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization that sent the photos. |
| officeId | Yes | Integer | Office the property belongs to. |
| vendorId | Yes | String / GUID | Vendor that sent the photos. |

**Response (200)**

```json
{
  "importId": "33333333-3333-3333-3333-333333333333",
  "propertyCode": "EXT-1001",
  "status": "Partial",
  "createdOn": "2026-12-07T13:00:00+00:00",
  "completedOn": "2026-12-07T13:00:20+00:00",
  "totalCount": 2,
  "completedCount": 1,
  "failedCount": 1,
  "pendingCount": 0,
  "items": [
    { "index": 0, "url": "https://example.com/listings/ext-1001/front.jpg", "sortOrder": 1, "status": "Completed", "errorMessage": null },
    { "index": 1, "url": "https://example.com/listings/ext-1001/living-room.jpg", "sortOrder": 2, "status": "Failed", "errorMessage": "Image could not be downloaded" }
  ]
}
```

Import `status` is Pending, InProgress, Completed, Partial or Failed. Each item's `status` is Pending, InProgress, Completed or Failed.

| Status | When |
|---|---|
| 200 OK | The import was found. |
| 400 Bad Request | A missing or invalid `organizationId`, `officeId`, `vendorId`, `propertyCode` or `importId`. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 404 Not Found | "Import not found": the import does not exist, or does not match the property, office and vendor given. |

## Property Retrieval (GET)

Purpose: Retrieve property listing data for external integrations. List
and detail responses do not include Contact information.

### GET Endpoints

| Purpose | URL                                          | Query                |
|-------------|--------------------------------------------------|--------------------------|
| List        | GET /api/property/external                       | organizationId, officeId |
| Detail by code | GET /api/property/code/{propertyCode} | organizationId, officeId |
| Detail by externalRefNo | GET /api/property/external/{externalRefNo} | organizationId, officeId |
| Photos by code | GET /api/property/code/{propertyCode}/photos | organizationId only |
| Photos by externalRefNo | GET /api/property/external/{externalRefNo}/photos | organizationId only |

`code/...` looks up by RentAll's `propertyCode`; `external/...` looks up by your `externalRefNo` only.

**Host:** https://api.rentallexchange.com

**Headers:** Content-Type (application/json) \| X-Api-Key (Individual
per client, get from RentAll)

### Status Codes

| Status | When |
|---|---|
| 200 OK | The request succeeded. |
| 400 Bad Request | A missing or invalid query value: `organizationId`, `officeId` (or an `officeId` that does not belong to the organization), or the `propertyCode`/`externalRefNo` in the URL. For Photos by externalRefNo, also when the externalRefNo matches more than one property (use Photos by code instead). |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 404 Not Found | Detail and Photos endpoints only: "Property not found". The property does not exist in the organization, or is inactive, deleted or offline. Detail also returns 404 when the property is not in the given `officeId`. |
| 500 Internal Server Error | An unexpected server error. |

### List Properties

**Method:** GET

**URL:** /api/property/external?organizationId={guid}&officeId={id}

**Query Parameters**

| Parameter  | Required | Format/Type | Description                                       |
|----------------|--------------|-----------------|-------------------------------------------------------|
| organizationId | Yes          | String / GUID   | Identifies the requesting organization.               |
| officeId       | Yes          | Integer         | Identifies the office whose properties are requested. |

Response: organizationId and officeId are returned once at the wrapper
level. properties contains the matching property records. Property items
contain the intake property fields except the contacts (owner1–3, vendor),
photos (use the Photos endpoints), externalCalendar (returned in iCalUrls)
and ownerAgreement, plus primaryPhotoUrl.

Only active properties are returned. Inactive, deleted and offline properties are not included.

ownerAgreement is accepted on POST/PUT but is not returned by GET.

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "properties": [
    {
      "propertyCode": "EXT-1001",
      "externalRefNo": "EXT-1001",
      "propertyLeaseTypeId": 0,
      "address1": "123 Main St",
      "city": "Austin",
      "state": "TX",
      "zip": "78701",
      "bedrooms": 2,
      "bathrooms": 2,
      "monthlyRate": 3200,
      "dailyRate": 175,
      "agreementType": 1,
      "agreementOwnerFlatRate": null,
      "agreementOwnerSplit": 75,
      "agreementOfficeSplit": 25,
      "iCalUrls": ["https://example.com/ext-1001.ics"],
      "primaryPhotoUrl": "https://example.com/listings/ext-1001/front.jpg"
    }
  ]
}
```


### Get Property Detail

**Method:** GET

**URL:**
/api/property/code/{propertyCode}?organizationId={guid}&officeId={id}

/api/property/external/{externalRefNo}?organizationId={guid}&officeId={id}

**Query Parameters**

| Parameter  | Required | Format/Type | Description                                |
|----------------|--------------|-----------------|------------------------------------------------|
| organizationId | Yes          | String / GUID   | Identifies the requesting organization.        |
| officeId       | Yes          | Integer         | Identifies the office containing the property. |

Response: Uses the same response wrapper and Property shape as List. The
properties array contains exactly one item for the requested
propertyCode or externalRefNo. No Contact information is returned. Each Property includes
primaryPhotoUrl.

### Get Property Photos

**Method:** GET

**URL:**
/api/property/code/{propertyCode}/photos?organizationId={guid}

/api/property/external/{externalRefNo}/photos?organizationId={guid}

**Query Parameters**

| Parameter  | Required | Format/Type | Description                                                                      |
|----------------|--------------|-----------------|--------------------------------------------------------------------------------------|
| organizationId | Yes          | String / GUID   | Identifies the requesting organization. officeId is not used by the Photos endpoint. |

Response: List of property URLs.

```json
{
  "propertyCode": "EXT-1001",
  "photos": [
    { "url": "https://example.com/listings/ext-1001/front.jpg", "sortOrder": 0 },
    { "url": "https://example.com/listings/ext-1001/living-room.jpg", "sortOrder": 1 }
  ]
}
```

### API Key Scope

X-Api-Key is validated against the requesting organization's property
API key associated with the organizationId supplied in the query.

### Example Requests

- GET
  /api/property/external?organizationId=11111111-1111-1111-1111-111111111111&officeId=1

- GET
  /api/property/code/EXT-1001?organizationId=11111111-1111-1111-1111-111111111111&officeId=1

- GET
  /api/property/code/EXT-1001/photos?organizationId=11111111-1111-1111-1111-111111111111
