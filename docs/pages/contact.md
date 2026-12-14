# Contact API

## 1. External Contact Intake (POST)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/contact/external

**Request body:** One request object containing organizationId, officeId, vendorId, and a contacts array (1–50 contacts per request).

**Authentication:** Uses the same property API key as the External Property API. Supply it in the X-Api-Key header.

**Contact types:** Each contact sets its own `entityTypeId`: 3 = Company; 4 = Owner; 5 = Tenant; 6 = Vendor. Which fields are required depends on the type (see Required Fields by Type).

**Upsert:** each contact is matched to an existing contact of the same type in the organization by externalRefNo, then by email. If a match is found it is updated; otherwise a new contact is created. Each contact is handled on its own; one bad contact does not stop the rest.

**Cards:** Payment card fields are not accepted on contacts and are ignored; cards are added through the payment interface.

### Headers

- Content-Type (application/json)

- X-Api-Key (Individual per client, get from RentAll)

### Request Object

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization identifier. |
| officeId | Yes | Integer | Office identifier. Must be > 0. |
| vendorId | Yes | String / GUID | Integration vendor identifier. |
| contacts | Yes | Array\<Contact\> | Array of contact records. 1–50 items per request. |

### Contact Object

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| entityTypeId | Yes | Integer | Contact type: 3 = Company; 4 = Owner; 5 = Tenant; 6 = Vendor. |
| externalRefNo | No | String | Optional. When given, it is used first to find an existing contact of the same type; if none matches (or it is not given), the contact is matched by email and type, and a new contact is created if neither matches. Max 100 characters. |
| email | Yes | String | Email address. |
| firstName | By type | String | See Required Fields by Type. |
| lastName | By type | String | See Required Fields by Type. |
| companyName | By type | String \| null | See Required Fields by Type. Also required for an Owner when ownerTypeId = 1 (Company). |
| ownerTypeId | No | Integer | Owners: 0 = Individual; 1 = Company. If omitted, Company is used when companyName is supplied, otherwise Individual. |
| vendorTypeId | By type | Integer | Vendors: 0 = Individual; 1 = Company. Required for Vendors. |
| displayName | No | String | Companies: display name. Defaults to companyName. |
| companyEmail | No | String | Companies: company email. Defaults to email. |
| preferredName | No | String | Preferred name. Max 100 characters. |
| address1 | By type | String | Street address. Max 100 characters. |
| address2 | No | String \| null | Additional address line. |
| city | By type | String | City. Max 100 characters. |
| state | By type | String | 2-letter US code or full state name. |
| zip | By type | String | ZIP or postal code. Max 10 characters. |
| phone | By type | String | Telephone number. Max 25 characters. |
| extension | No | String | Phone extension. Max 20 characters. |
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
| nameOnAccount | No | String | Name on the bank account. Max 100 characters. Defaults to the contact's name. |
| isActive | No | Boolean | Whether the contact is active. Defaults to true. |

### Required Fields by Type

| Type | Required |
|---|---|
| 3 = Company | email, companyName, phone, address1, city, state, zip. <span class="new">When isInternational = true: email, companyName, phone, address1 (city, state and zip are not required).</span> |
| 4 = Owner | email, firstName, lastName; companyName when ownerTypeId = 1 |
| 5 = Tenant | email, firstName, lastName |
| 6 = Vendor | email, vendorTypeId; companyName when vendorTypeId = 1 (Company); firstName and lastName when vendorTypeId = 0 (Individual) |

### Example Request

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "vendorId": "22222222-2222-2222-2222-222222222222",
  "contacts": [
    {
      "entityTypeId": 5,
      "externalRefNo": "TEN-2001",
      "firstName": "Tina",
      "lastName": "Tenant",
      "email": "tina.tenant@example.com",
      "phone": "555-999-0000"
    },
    {
      "entityTypeId": 6,
      "externalRefNo": "VEN-3001",
      "vendorTypeId": 1,
      "companyName": "Fix-It Plumbing",
      "email": "office@fixitplumbing.example.com",
      "phone": "555-444-1212"
    }
  ]
}
```

### Responses

Each contact in the batch is handled on its own. Valid contacts are saved; invalid ones come back as failed items with an `errorMessage`. One bad contact does not stop the rest.

| Status | When |
|---|---|
| 200 OK | The request was processed. Check each item in `results`. |
| 400 Bad Request | A request-level problem: `organizationId`, `officeId`, `vendorId`, a missing or empty `contacts` array, or more than 50 contacts. Nothing is saved. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |

**Result item fields**

| Field | Format/Type | Description |
|---|---|---|
| index | Integer | Position of the contact in the request's `contacts` array. |
| email | String | The contact's email. |
| externalRefNo | String \| null | The contact's external reference number. |
| contactCode | String \| null | RentAll's code for the contact. Null when the item failed. |
| success | Boolean | Whether this contact was saved. |
| updated | Boolean | `true` when an existing contact was updated; `false` when a new one was created. |
| errorMessage | String \| null | Why this contact failed. |
| contact | Contact \| null | The contact as it was sent; null if the item could not be read. Bank fields and identificationNumber are never returned. |

```json
{
  "successCount": 1,
  "failureCount": 1,
  "results": [
    {
      "index": 0,
      "email": "tina.tenant@example.com",
      "externalRefNo": "TEN-2001",
      "contactCode": "T-000000001",
      "success": true,
      "updated": false,
      "errorMessage": null,
      "contact": {
        "entityTypeId": 5,
        "externalRefNo": "TEN-2001",
        "firstName": "Tina",
        "lastName": "Tenant",
        "email": "tina.tenant@example.com",
        "phone": "555-999-0000"
      }
    },
    {
      "index": 1,
      "email": "office@fixitplumbing.example.com",
      "externalRefNo": "VEN-3001",
      "contactCode": null,
      "success": false,
      "updated": false,
      "errorMessage": "Contacts[1].phone is 30 characters; max is 25.",
      "contact": null
    }
  ]
}
```

The `contact` example is shortened; every field that was sent is returned, and unsent fields come back as null.

## 2. External Contact Retrieval (GET)

Only active contacts are returned. Bank, card and identificationNumber data are never returned.

| Purpose | URL | Query |
|---|---|---|
| List | GET /api/contact/external | organizationId, officeId |
| Detail by externalRefNo | GET /api/contact/external/{externalRefNo} | organizationId, officeId |
| Detail by code | GET /api/contact/code/{contactCode} | organizationId, officeId |

**Query Parameters**

| Parameter | Required | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID | Organization containing the contacts. |
| officeId | Yes | Integer | Office whose contacts are requested. |

**Response (200)**

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "contacts": [
    {
      "contactCode": "T-000000001",
      "entityTypeId": 5,
      "externalRefNo": "TEN-2001",
      "ownerTypeId": 0,
      "vendorTypeId": 0,
      "companyName": null,
      "displayName": null,
      "companyEmail": null,
      "firstName": "Tina",
      "lastName": "Tenant",
      "preferredName": null,
      "address1": null,
      "address2": null,
      "city": null,
      "state": null,
      "zip": null,
      "phone": "555-999-0000",
      "extension": null,
      "email": "tina.tenant@example.com",
      "notes": null,
      "isInternational": false,
      "propertyManagedBy": null,
      "dateOfBirth": null,
      "federalTaxClassificationId": null,
      "ownerIdTypeId": null,
      "ownerDocumentId": null,
      "isActive": true,
      "properties": []
    }
  ]
}
```

`properties` lists the codes of properties linked to the contact.

Detail by code looks up by RentAll's `contactCode`; detail by externalRefNo looks up by your `externalRefNo`. Both return the same shape with every matching contact. One externalRefNo can match more than one contact when contacts of different types share it (for example an owner and a tenant).

| Status | When |
|---|---|
| 200 OK | The request succeeded. |
| 400 Bad Request | A missing or invalid `organizationId` or `officeId`, or no externalRefNo/contactCode in the URL. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 404 Not Found | Detail endpoints only: "Contact not found". |
| 500 Internal Server Error | An unexpected server error. |
