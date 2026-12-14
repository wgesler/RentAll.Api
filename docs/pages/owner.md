# Owner API

## 1. External Owner Contact API (v1)

Host: https://api.rentallexchange.com

Method: POST

URL: /api/property/owners/external

Request body: One request object containing organizationId, officeId, vendorId, and an owners array (1–50 owners per request).

Authentication: Uses the same property API key as the External Property API. Supply it in the X-Api-Key header.

Upsert: each owner is matched to an existing owner in the organization by externalRefNo, then by email. If a match is found it is updated; otherwise a new owner is created. Each owner is handled on its own; one bad owner does not stop the rest.

### Headers

Content-Type (application/json)

X-Api-Key (Individual per client, get from RentAll)

## Owners Request Object

Request-level values apply to the entire owners array and are not repeated inside each Owner Contact object.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | GUID | Organization identifier. |
| officeId | Yes | Integer | Office identifier. Must be > 0. |
| vendorId | Yes | GUID | Integration vendor identifier. |
| owners | Yes | Array<Owner> | Array of owner contact records. 1–50 items per request. |

## Owner Contact Object

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| externalRefNo | No | String | Optional. When given, it is used first to find an existing contact of the same type; if none matches (or it is not given), the contact is matched by email and type, and a new contact is created if neither matches. Max 100 characters. |
| ownerTypeId | No | Integer | Owner type: 0 = Individual; 1 = Company. If omitted, Company is used when companyName is supplied, otherwise Individual. |
| companyName | Conditional | String \| null | Required when ownerTypeId = 1 (Company). |
| firstName | Yes | String | Owner first name. |
| lastName | Yes | String | Owner last name. |
| preferredName | No | String | Preferred name. Max 100 characters. |
| address1 | No | String | Street address. |
| address2 | No | String \| null | Additional address line. |
| city | No | String | City. |
| state | No | String | 2-letter US code or full state name. |
| zip | No | String | ZIP or postal code. Max 10 characters. |
| phone | No | String | Telephone number. Max 25 characters. |
| extension | No | String | Phone extension. Max 20 characters. |
| email | Yes | String | Email address. |
| notes | No | String | Additional contact notes. Max 250 characters. |
| <span class="new">isInternational</span> | No | Boolean | Whether this is an international contact. Defaults to false. <span class="new">When true, the address is international: only address1 (and optional address2) is used. city, state and zip are not required, are not checked, and are saved blank.</span> |
| propertyManagedBy | No | Integer | Property managed by: 0 = Owner; 1 = PropertyManagementCompany. |
| dateOfBirth | No | String | Date of birth in YYYY-MM-DD format. |
| federalTaxClassificationId | No | Integer | Federal tax classification: 0 = IndividualProprietor; 1 = CCorporation; 2 = SCorporation; 3 = Partnership; 4 = TrustEstate. |
| ownerIdTypeId | No | Integer | Owner ID type: 0 = SocialSecurity; 1 = EmployerIdentification. |
| identificationNumber | No | String | Tax or identification number. Hyphens are removed; max 9 characters after that. Handle as sensitive data. |
| ownerDocumentId | No | Integer | Owner document type: 0 = DriversLicense; 1 = Passport; 2 = IdCard. |
| documentFront | No | String | HTTPS URL for the front of the identification document; downloaded in background. |
| documentBack | No | String | HTTPS URL for the back of the identification document; downloaded in background. |
| w9 | No | String | HTTPS URL for the W-9 document; downloaded in background. |
| bankName | No | String | Bank name. Max 250 characters. |
| routingNumber | No | String | Bank routing number. Max 50 characters. |
| accountNumber | No | String | Bank account number, 4 to 34 digits. Stored encrypted. |
| bankAccountTypeId | No | Integer | Bank account type: 1 = PersonalChecking; 2 = PersonalSavings; 3 = BusinessChecking; 4 = BusinessSavings. Defaults to PersonalChecking. |
| nameOnAccount | No | String | Name on the bank account. Max 100 characters. Defaults to the owner's name. |
| vendorTypeId | No | Integer | Vendor type: 0 = Individual; 1 = Company. |
| isActive | No | Boolean | Whether the contact is active. Defaults to true. |

entityTypeId is ignored on this endpoint; every contact is saved as an Owner. Payment card fields are not accepted on contacts and are ignored; cards are added through the payment interface.

## Example Request JSON

```json
{
  "organizationId": "280CD8DA-F1BE-41F2-AE6E-B45008CF3896",
  "officeId": 1,
  "vendorId": "33333333-3333-3333-3333-333333333333",
  "owners": [
    {
      "externalRefNo": "OWNER-1001",
      "ownerTypeId": 1,
      "companyName": "Gesler Trust, LLC",
      "firstName": "Jane",
      "lastName": "Smith",
      "preferredName": "Jan",
      "address1": "100 Main St",
      "address2": null,
      "city": "Denver",
      "state": "CO",
      "zip": "80202",
      "phone": "3035550100",
      "extension": "12",
      "email": "jane.smith@example.com",
      "notes": "Primary owner",
      "isInternational": false,
      "propertyManagedBy": 0,
      "dateOfBirth": "1980-04-15",
      "federalTaxClassificationId": 0,
      "ownerIdTypeId": 0,
      "identificationNumber": "123-45-6789",
      "ownerDocumentId": 0,
      "documentFront": "https://example.com/id-front.jpg",
      "documentBack": "https://example.com/id-back.jpg",
      "w9": "https://example.com/w9.pdf",
      "bankName": "First National",
      "routingNumber": "021000021",
      "accountNumber": "123456789",
      "isActive": true
    }
  ]
}
```

## Responses

Each owner in the batch is handled on its own. Valid owners are saved; invalid ones come back as failed items with an `errorMessage`. One bad owner does not stop the rest.

| Status | When |
|---|---|
| 200 OK | The request was processed. Check each item in `results`. |
| 400 Bad Request | A request-level problem: `organizationId`, `officeId`, `vendorId`, a missing or empty `owners` array, or more than 50 owners. Nothing is saved. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |

**Result item fields**

| Field | Format/Type | Description |
|---|---|---|
| index | Integer | Position of the owner in the request's `owners` array. |
| email | String | The owner's email. |
| externalRefNo | String \| null | The owner's external reference number. |
| contactCode | String \| null | RentAll's code for the owner. Null when the item failed. |
| success | Boolean | Whether this owner was saved. |
| updated | Boolean | `true` when an existing owner was updated; `false` when a new one was created. |
| errorMessage | String \| null | Why this owner failed. |
| owner | Owner \| null | The owner as it was sent; null if the item could not be read. Bank fields and identificationNumber are never returned. |

## Example POST Response JSON

```json
{
  "successCount": 1,
  "failureCount": 0,
  "results": [
    {
      "index": 0,
      "email": "jane.smith@example.com",
      "externalRefNo": "OWNER-1001",
      "contactCode": "CO-000000001",
      "success": true,
      "updated": false,
      "errorMessage": null,
      "owner": {
        "externalRefNo": "OWNER-1001",
        "ownerTypeId": 1,
        "companyName": "Gesler Trust, LLC",
        "firstName": "Jane",
        "lastName": "Smith",
        "preferredName": "Jan",
        "address1": "100 Main St",
        "address2": null,
        "city": "Denver",
        "state": "CO",
        "zip": "80202",
        "phone": "3035550100",
        "extension": "12",
        "email": "jane.smith@example.com",
        "notes": "Primary owner",
        "isInternational": false,
        "propertyManagedBy": 0,
        "dateOfBirth": "1980-04-15",
        "federalTaxClassificationId": 0,
        "ownerIdTypeId": 0,
        "ownerDocumentId": 0,
        "documentFront": "https://example.com/id-front.jpg",
        "documentBack": "https://example.com/id-back.jpg",
        "w9": "https://example.com/w9.pdf",
        "vendorTypeId": null,
        "isActive": true
      }
    }
  ]
}
```

With several owners, `results` has one item per owner, in request order.

## 2. External Owner Retrieval (GET)

Only active owners are returned. Bank, card and identificationNumber data are never returned.

| Purpose | URL | Query |
|---|---|---|
| List | GET /api/property/owners/external | organizationId, officeId |
| Detail by externalRefNo | GET /api/property/owners/external/{externalRefNo} | organizationId, officeId |
| Detail by code | GET /api/property/owners/code/{contactCode} | organizationId, officeId |

**Headers:** X-Api-Key (same property API key)

**Query Parameters**

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization containing the owners. |
| officeId | Yes | Integer | Office whose owners are requested. |

Detail by code looks up by RentAll's `contactCode`; detail by externalRefNo looks up by your `externalRefNo`. Both return the same shape with the matching owner.

**Response (200)**

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "owners": [
    {
      "contactCode": "O-000000001",
      "entityTypeId": 4,
      "externalRefNo": "OWNER-1001",
      "ownerTypeId": 1,
      "vendorTypeId": 0,
      "companyName": "Gesler Trust, LLC",
      "displayName": null,
      "companyEmail": null,
      "firstName": "Jane",
      "lastName": "Smith",
      "preferredName": "Jan",
      "address1": "100 Main St",
      "address2": null,
      "city": "Denver",
      "state": "CO",
      "zip": "80202",
      "phone": "3035550100",
      "extension": "12",
      "email": "jane.smith@example.com",
      "notes": "Primary owner",
      "isInternational": false,
      "propertyManagedBy": 0,
      "dateOfBirth": "1980-04-15",
      "federalTaxClassificationId": 0,
      "ownerIdTypeId": 0,
      "ownerDocumentId": 0,
      "isActive": true,
      "properties": ["EXT-1001"]
    }
  ]
}
```

`properties` lists the codes of properties linked to the owner.

| Status | When |
|---|---|
| 200 OK | The request succeeded. |
| 400 Bad Request | A missing or invalid `organizationId` or `officeId`, an `officeId` that does not belong to the organization, or no externalRefNo/contactCode in the URL. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 404 Not Found | Detail endpoints only: "Owner not found". |
| 500 Internal Server Error | An unexpected server error. |
