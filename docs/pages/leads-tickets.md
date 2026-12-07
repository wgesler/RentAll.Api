# Leads & Tickets API

## 1. External Rental Lead Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/leads/external/rentals

### Headers

- **Content-Type** (application/json)

- **X-Api-Key** (Individual per client, get from RentAll)

### Request Body

| Parameter | Req. | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID |  |
| officeId | Yes | Integer | Must be > 0. |
| firstName | Yes | String | Non-empty. |
| lastName | Yes | String | Non-empty. |
| email | Yes | String | Valid email format. |
| phone | Yes | String | Non-empty. |
| desiredLocation | No | String |  |
| propertyRefId | No | String |  |
| estimatedArrivalDate | No | String |  |
| estimatedDepartureDate | No | String |  |
| maxMonthlyBudget | No | Number | If provided, must be >= 0. |
| minBedrooms | No | Integer | If provided, must be >= 0. |
| numberOfOccupants | No | String |  |
| whatBringsYouToTown | No | String |  |
| howDidYouFindUs | No | String |  |
| tellUsMoreAboutHowYouFoundUs | No | String |  |
| petFriendly | No | Boolean |  |
| decisionDate | No | Date | YYYY-MM-DD. |
| organizationName | No | String |  |
| additionalInformation | No | String |  |
| notes | No | String | Internal notes stored with the lead. |
| iNeedAsap | No | Boolean | Defaults to false if omitted. |
| emailPhoneConsent | No | Boolean | Defaults to false if omitted. |
| smsConsent | No | Boolean | Defaults to false if omitted. |

### Example Request JSON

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

### Responses

| Status | When |
|---|---|
| 200 OK | The rental lead was created. The body returns the lead as it was sent, with the same fields as the request. No internal IDs are returned. |
| 400 Bad Request | Missing or invalid data, an invalid `organizationId`, or an `officeId` that does not belong to the organization. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 500 Internal Server Error | An unexpected server error. |

## 2. External Owner Lead Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/leads/external/owners

### Headers

- **Content-Type** (application/json)

- **X-Api-Key** (Individual per client, get from RentAll)

Request Body

| Parameter | Req. | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID |  |
| officeId | Yes | Integer | Must be > 0. |
| firstName | Yes | String | Non-empty. |
| lastName | Yes | String | Non-empty. |
| email | Yes | String | Valid email format. |
| phone | Yes | String | Non-empty. |
| locationOfProperty | No | String |  |
| programInterest | No | String |  |
| whatIsPromptingContact | No | String |  |
| timeFrame | No | Boolean |  |
| targetRentReadyDate | No | Date | YYYY-MM-DD. |
| propertyGoals | No | String |  |
| tellUsMoreAboutYourGoals | No | String |  |
| yearsOfExperienceWithRentals | No | Integer | If provided, must be >= 0. |
| tellUsMoreAboutProperty | No | String |  |
| address | No | String |  |
| city | No | String |  |
| state | No | String |  |
| zip | No | String |  |
| numberOfBeds | No | String |  |
| numberOfBaths | No | String |  |
| approxSqFootage | No | String |  |
| typeOfProperty | No | String |  |
| propertyCode | No | String | Code of the related property, if any. |
| propertyOffice | No | String | Office of the related property, if any. |
| tellUsWhatYouLikeMostAboutYourProperty | No | String |  |
| tellUsAnyDrawbacks | No | String |  |
| preferredContactMethod | No | String |  |
| timeDateForContact | No | String |  |
| notes | No | String | Internal notes stored with the lead. |
| emailPhoneConsent | No | Boolean | Defaults to false if omitted. |
| smsConsent | No | Boolean | Defaults to false if omitted. |

### Example Request JSON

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

### Responses

| Status | When |
|---|---|
| 200 OK | The owner lead was created. The body returns the lead as it was sent, with the same fields as the request. No internal IDs are returned. |
| 400 Bad Request | Missing or invalid data, an invalid `organizationId`, or an `officeId` that does not belong to the organization. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 500 Internal Server Error | An unexpected server error. |

## 3. External General Lead Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/leads/external/general

### Headers

- **Content-Type** (application/json)

- **X-Api-Key** (Individual per client, get from RentAll)

### Request Body

| Parameter | Req. | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID |  |
| officeId | Yes | Integer | Must be > 0. |
| firstName | Yes | String | Non-empty. |
| lastName | Yes | String | Non-empty. |
| email | Yes | String | Valid email format. |
| phone | Yes | String | Non-empty. |
| message | Yes | String | Non-empty. |
| notes | No | String | Internal notes stored with the lead. |

### Example Request JSON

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

### Responses

| Status | When |
|---|---|
| 200 OK | The general lead was created. The body returns the lead as it was sent, with the same fields as the request. No internal IDs are returned. |
| 400 Bad Request | Missing or invalid data, an invalid `organizationId`, or an `officeId` that does not belong to the organization. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 500 Internal Server Error | An unexpected server error. |

## 4. External Partner Lead Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/leads/external/partners

### Headers

- **Content-Type** (application/json)

- **X-Api-Key** (Individual per client, get from RentAll)

### Request Body

| Parameter | Req. | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID |  |
| officeId | Yes | Integer | Must be > 0. |
| name | Yes | String | Non-empty. |
| companyName | No | String |  |
| title | No | String |  |
| email | Yes | String | Valid email format. |
| phone | Yes | String | Non-empty. |
| marketsCitiesServed | No | String |  |
| furnishedPropertiesInPortfolio | No | String |  |
| aboutYourBusiness | No | String |  |
| howHearAboutUs | No | String | How the partner heard about you. |
| notes | No | String |  |
| emailPhoneConsent | No | Boolean | Defaults to false if omitted. |
| smsConsent | No | Boolean | Defaults to false if omitted. |

### Example Request JSON

```json
{
  "organizationId": "11111111-1111-1111-1111-111111111111",
  "officeId": 1,
  "name": "Jane Partner",
  "companyName": "Partner Realty Group",
  "title": "Managing Director",
  "email": "jane.partner@example.com",
  "phone": "555-111-2222",
  "marketsCitiesServed": "Austin, Dallas, Houston",
  "furnishedPropertiesInPortfolio": "25",
  "aboutYourBusiness": "We manage furnished rentals across Texas.",
  "emailPhoneConsent": true,
  "smsConsent": true
}
```

### Responses

| Status | When |
|---|---|
| 200 OK | The partner lead was created. The body returns the lead as it was sent, with the same fields as the request. No internal IDs are returned. |
| 400 Bad Request | Missing or invalid data, an invalid `organizationId`, or an `officeId` that does not belong to the organization. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 500 Internal Server Error | An unexpected server error. |

## 5. External Ticket Intake API (v1)

**Host:** https://api.rentallexchange.com

**Method:** POST

**URL:** /api/ticket/external

### Headers

- **Content-Type** (application/json)

- **X-Api-Key** (Individual per client, get from RentAll)

### Request Body

| Parameter | Req. | Format/Type | Description |
|---|---|---|---|
| organizationId | Yes | String / GUID |  |
| officeId | Yes | Integer | Must be > 0. |
| firstName | Yes | String | Non-empty. |
| lastName | Yes | String | Non-empty. |
| location | Yes | String | Non-empty. |
| email | Yes | String | Non-empty. |
| phone | Yes | String | Non-empty. |
| address | Yes | String | Non-empty. |
| hasPermissionToEnter | Yes | Boolean |  |
| issueDescription | Yes | String | Non-empty. |
| communicationConsent | Yes | Boolean |  |
| smsConsent | No | Boolean |  |

### Example Request JSON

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

### Responses

| Status | When |
|---|---|
| 200 OK | The ticket was created. The body returns the ticket as it was sent, with the same fields as the request. No internal IDs are returned. |
| 400 Bad Request | Missing or invalid data, an invalid `organizationId`, or an `officeId` that does not belong to the organization. |
| 401 Unauthorized | Missing or invalid `X-Api-Key`. |
| 500 Internal Server Error | An unexpected server error. |
