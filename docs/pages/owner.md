# Owner API

## 1. External Owner Contact API (v1)

Host: https://api.rentallexchange.com

Method: POST

URL: /api/property/owners/external

Request body: One request object containing organizationId, officeId, vendorId, and a contacts array.

Authentication: Uses the same property API key as the External Property API. Supply it in the X-Api-Key header. Upsert: POST creates an owner when externalRefNo does not match an existing owner for the organization; otherwise it updates that owner.

### Headers

Content-Type (application/json)

X-Api-Key (Individual per client, get from RentAll)

## Contacts Request Object

Request-level values apply to the entire contacts array and are not repeated inside each Owner Contact object.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | GUID | Organization identifier. |
| officeId | Yes | Integer | Office identifier. |
| vendorId | Yes | GUID | Integration vendor identifier. |
| owners | Yes | Array<Owner> | Array of owner contact records. |

## Owner Contact Object

Fields are listed in the same order as the supplied JSON.

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| externalRefNo | Yes | String | External reference used to identify this contact in subsequent GET requests. |
| ownerTypeId | Yes | Integer | Owner type: 0 = Individual; 1 = Company. If Company (1) is selected, companyName is required. |
| companyName | No | String \| null | Company name when applicable. |
| firstName | Yes | String | Owner first name. |
| lastName | Yes | String | Owner last name. |
| preferredName | Conditional | String | Preferred name. |
| address1 | No | String | Street address. |
| address2 | No | String \| null | Additional address line. |
| city | No | String | City. |
| state | No | String | State or province. |
| zip | No | String | ZIP or postal code. |
| phone | No | String | Telephone number. |
| extension | Conditional | String | Phone extension. |
| email | Yes | String | Email address. |
| notes | Conditional | String | Additional contact notes. |
| isInternational | Conditional | Boolean | Whether this is an international contact. |
| propertyManagedBy | Conditional | Integer | Property managed by: 0 = Owner; 1 = PropertyManagementCompany. |
| dateOfBirth | Conditional | String | Date of birth in YYYY-MM-DD format. |
| federalTaxClassificationId | Conditional | Integer | Federal tax classification: 0 = IndividualProprietor; 1 = CCorporation; 2 = SCorporation; 3 = Partnership; 4 = TrustEstate. |
| ownerIdTypeId | Conditional | Integer | Owner ID type: 0 = SocialSecurity; 1 = EmployerIdentification. |
| identificationNumber | Conditional | String | Tax or identification number; handle as sensitive data. |
| ownerDocumentId | Conditional | Integer | Owner document type: 0 = DriversLicense; 1 = Passport; 2 = IdCard. |
| documentFront | Conditional | String | HTTPS URL for the front of the identification document; downloaded in background. |
| documentBack | Conditional | String | HTTPS URL for the back of the identification document; downloaded in background. |
| w9 | Conditional | String | HTTPS URL for the W-9 document; downloaded in background. |
| bankName | Conditional | String | Bank name. |
| routingNumber | Conditional | String | Bank routing number. |
| accountNumber | Conditional | String | Bank account number. |
| cardTypeId | No | Integer | Card type: 0 = Visa; 1 = MasterCard; 2 = Discover; 3 = AmericanExpress. |
| cardName | No | String | Name on payment card. |
| cardNumber | No | String | Full payment card number; handle securely. |
| isActive | Conditional | Boolean | Whether the contact is active. |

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
      "cardTypeId": 0,
      "cardName": "Jane Smith",
      "cardNumber": "4111111111111111",
      "isActive": true
    }
  ]
}
```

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
      "errorMessage": null
    }
  ]
}
```

### For multiples:

```json
{
  "successCount": 2,
  "failureCount": 0,
  "results": [
    {
      "index": 0,
      "email": "jane.smith@example.com",
      "externalRefNo": "OWNER-1001",
      "contactCode": "CO-000000001",
      "success": true,
      "updated": false,
      "errorMessage": null
    },
    {
      "index": 1,
      "email": "john.smith@example.com",
      "externalRefNo": "OWNER-1002",
      "contactCode": "CO-000000002",
      "success": true,
      "updated": false,
      "errorMessage": null
    }
  ]
}
```

Note: Confirm the HTTP method and exact endpoint before publishing this integration reference.

## 2. External Owner Retrieval API (v1)

Purpose: Retrieve owner contacts by organization and office, or retrieve a specific owner using externalRefNo.

### 2.1 GET Endpoints

Host: https://api.rentallexchange.com

Headers: X-Api-Key (same Property API key)

### 2.2 List Owners

Method: GET

URL: /api/property/owners/external?organizationId={guid}&officeId={id}

Returns owner contacts for the specified organization and office.

### 2.3 Get Owner Detail

Method: GET

URL: /api/property/owners/external/{externalRefNo}?organizationId={guid}&officeId={id}

Returns the owner contact identified by externalRefNo.

Query Parameters

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization containing the owners. |
| officeId | Yes | Integer | Office context for the owner lookup. |
| externalRefNo | Get One only | String (URL path) | External owner reference for detail lookup. |

Note: GET route patterns and response structure are proposed to mirror the Property API and should be confirmed against the implemented Owner API.
