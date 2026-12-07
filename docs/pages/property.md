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
vendor. When propertyLeaseTypeId = 0 (RentalProgram), owner1 is
required. When propertyLeaseTypeId = 1 (Direct) or 2 (ThirdParty),
vendor is required.

| Parameter          | Required | Format/Type           | Description                                                                                                                                   |
|------------------------|--------------|---------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------|
| propertyCode           | Yes          | String                    | Property identifier / upsert key.                                                                                                                 |
| externalRefNo <span class="new"></span> | No           | String \| null            | External reference number for the property. If not supplied and the office is configured to use external reference numbers, propertyCode is used. |
| propertyLeaseTypeId    | Yes          | Integer                   | Property lease type: 0 = RentalProgram; 1 = Direct; 2 = ThirdParty.                                                                               |
| owner1                 | Yes/No       | Contact \| null           | Primary owner Contact. Required when propertyLeaseTypeId = 0 (RentalProgram).                                                                     |
| owner2                 | No           | Contact \| null           | Owner contact object.                                                                                                                             |
| owner3                 | No           | Contact \| null           | Owner contact object.                                                                                                                             |
| vendor                 | Yes/No       | Contact \| null           | Vendor Contact. Required when propertyLeaseTypeId = 1 (Direct) or 2 (ThirdParty).                                                                 |
| photos                 | No           | Array\<PhotoUrl\> \| null | Property photo URL item objects.                                                                                                                  |
| address1               | Yes          | String                    | Property street address.                                                                                                                          |
| address2               | No           | String \| null            | Additional address information.                                                                                                                   |
| suite                  | No           | String \| null            | Suite / unit / apartment.                                                                                                                         |
| city                   | Yes          | String                    | City.                                                                                                                                             |
| state                  | Yes          | String                    | State.                                                                                                                                            |
| zip                    | Yes          | String                    | ZIP / postal code.                                                                                                                                |
| bedrooms               | Yes          | Integer                   | Number of bedrooms.                                                                                                                               |
| bathrooms              | Yes          | Decimal                   | Number of bathrooms; decimals supported.                                                                                                          |
| accommodates           | Yes          | Integer                   | Maximum occupants accommodated.                                                                                                                   |
| squareFeet             | Yes          | Integer                   | Property square footage.                                                                                                                          |
| propertyStyleId        | Yes          | Integer                   | Property style identifier.                                                                                                                        |
| propertyTypeId         | Yes          | Integer / Enum            | Property type identifier. See Property Type table below.                                                                                          |
| monthlyRate            | Yes          | Decimal                   | Monthly rental rate.                                                                                                                              |
| dailyRate              | Yes          | Decimal                   | Daily rental rate.                                                                                                                                |
| departureFee           | No           | Decimal \| null           | Departure fee.                                                                                                                                    |
| maidServiceFee         | No           | Decimal \| null           | Maid service fee.                                                                                                                                 |
| petFee                 | No           | Decimal \| null           | Pet fee.                                                                                                                                          |
| agreementType          | No           | Integer / Enum \| null    | Agreement type: 0 = FlatRate; 1 = Percentage; 2 = Minimum.                                                                                        |
| agreementOwnerFlatRate | No           | Decimal \| null           | Owner flat-rate amount.                                                                                                                           |
| agreementOwnerSplit    | No           | Decimal \| null           | Owner percentage split.                                                                                                                           |
| agreementOfficeSplit   | No           | Decimal \| null           | Office percentage split.                                                                                                                          |
| ownerAgreement         | No           | String / URL \| null      | Public HTTPS URL for the owner agreement document.                                                                                                |
| iCalUrls               | No           | Array\<String\> \| null   | External iCal calendar URLs for the property. Each item must be a string.                                                                         |
| description            | Yes          | String                    | Property description.                                                                                                                             |
| isActive               | No           | Boolean \| null           | Property active flag.                                                                                                                             |
| minStay                | No           | Integer \| null           | Minimum stay.                                                                                                                                     |
| maxStay                | No           | Integer \| null           | Maximum stay.                                                                                                                                     |
| checkInTimeId          | No           | Integer \| null           | Check-in time identifier.                                                                                                                         |
| checkOutTimeId         | No           | Integer \| null           | Check-out time identifier.                                                                                                                        |
| bedroomId1             | No           | Integer / Enum \| null    | Bed type identifier. See Bed Type table below.                                                                                                    |
| bedroomId2             | No           | Integer / Enum \| null    | Bed type identifier. See Bed Type table below.                                                                                                    |
| bedroomId3             | No           | Integer / Enum \| null    | Bed type identifier. See Bed Type table below.                                                                                                    |
| bedroomId4             | No           | Integer / Enum \| null    | Bed type identifier. See Bed Type table below.                                                                                                    |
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
either owner1 or vendor. For Rental Program, owner1 is required. For
Direct or ThirdParty, vendor is required.

| Parameter | Required | Format/Type        | Description                                                                                                        |
|---------------|--------------|------------------------|------------------------------------------------------------------------------------------------------------------------|
| externalRefNo | Conditional  | String                 | External reference number used in subsequent GET requests.                                                             |
| firstName     | Yes\*        | String                 | Required when a Contact is supplied; non-empty.                                                                        |
| lastName      | Yes\*        | String                 | Required when a Contact is supplied; non-empty.                                                                        |
| email         | Yes\*        | String                 | Required when a Contact is supplied; non-empty.                                                                        |
| entityTypeId  | Yes\*        | Integer / Enum         | Required when a Contact is supplied. Entity type: 3 = Company; 4 = Owner; 5 = Tenant; 6 = Vendor.                      |
| phone         | No           | String \| null         | Optional phone number.                                                                                                 |
| address1      | No           | String \| null         | Optional street address.                                                                                               |
| address2      | No           | String \| null         | Optional second address line.                                                                                          |
| city          | No           | String \| null         | Optional city.                                                                                                         |
| state         | No           | String \| null         | Optional state.                                                                                                        |
| zip           | No           | String \| null         | Optional ZIP/postal code.                                                                                              |
| ownerTypeId   | No           | Integer / Enum \| null | Owner type: 0 = Individual; 1 = Company. May be null.                                                                  |
| vendorTypeId  | No           | Integer / Enum \| null | Vendor type: 0 = Individual; 1 = Company. May be null.                                                                 |
| companyName   | No           | String \| null         | Expected when ownerTypeId = 1 or vendorTypeId = 1 (Company). May otherwise be null.                                    |
| cardTypeId    | No           | Integer / Enum \| null | Card type: 0 = Visa; 1 = MasterCard; 2 = Discover; 3 = AmericanExpress. May be null.                                   |
| cardName      | No           | String \| null         | Name displayed on the card. May be null.                                                                               |
| cardNumber    | No           | String \| null         | Full card number. Stored encrypted. The last four digits are derived and must not be supplied separately. May be null. |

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
        "ownerTypeId": 0,
        "cardTypeId": 0,
        "cardName": "Olivia Owner",
        "cardNumber": "4111111111111111"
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

<span class="new">Each property in the batch is handled on its own. Valid properties are saved; invalid ones (or, for PUT, a `propertyCode` that does not exist) come back as failed items. One bad property does not stop the rest.</span>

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
    { "index": 0, "propertyCode": "EXT-1001", "success": true, "updated": false, "errorMessage": null },
    { "index": 1, "propertyCode": "EXT-1002", "success": false, "updated": false, "errorMessage": "Property not found" }
  ]
}
```

## Property Retrieval (GET)

Purpose: Retrieve property listing data for external integrations. List
and detail responses do not include Contact information.

### GET Endpoints

| Purpose | URL                                          | Query                |
|-------------|--------------------------------------------------|--------------------------|
| List        | GET /api/property/external                       | organizationId, officeId |
| Detail      | GET /api/property/external/{propertyCode}        | organizationId, officeId |
| Photos      | GET /api/property/external/{propertyCode}/photos | organizationId only      |

**Host:** https://api.rentallexchange.com

**Headers:** Content-Type (application/json) \| X-Api-Key (Individual
per client, get from RentAll)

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
contain the intake property fields, no Contact information, plus
primaryPhotoUrl.

<span class="new">Only active properties are returned. Inactive, deleted and offline properties are not included.</span>

```json hl_lines="7"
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
      "ownerAgreement": "https://example.com/owner-agreement.pdf",
      "iCalUrls": ["https://example.com/ext-1001.ics"],
      "primaryPhotoUrl": "https://example.com/listings/ext-1001/front.jpg"
    }
  ]
}
```


### Get Property Detail

**Method:** GET

**URL:**
/api/property/external/{propertyCode}?organizationId={guid}&officeId={id}

**Query Parameters**

| Parameter  | Required | Format/Type | Description                                |
|----------------|--------------|-----------------|------------------------------------------------|
| organizationId | Yes          | String / GUID   | Identifies the requesting organization.        |
| officeId       | Yes          | Integer         | Identifies the office containing the property. |

Response: Uses the same response wrapper and Property shape as List. The
properties array contains exactly one item for the requested
propertyCode. No Contact information is returned. Each Property includes
primaryPhotoUrl.

### Get Property Photos

**Method:** GET

**URL:**
/api/property/external/{propertyCode}/photos?organizationId={guid}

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
  /api/property/external/EXT-1001?organizationId=11111111-1111-1111-1111-111111111111&officeId=1

- GET
  /api/property/external/EXT-1001/photos?organizationId=11111111-1111-1111-1111-111111111111
