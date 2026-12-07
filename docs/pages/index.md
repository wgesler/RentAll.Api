# RentAll External API

The RentAll external API lets integration partners send properties and other records into RentAll and read them back.

## Host

`https://api.rentallexchange.com`

## Authentication

Every request sends your API key in the `X-Api-Key` header, along with `Content-Type: application/json`. Each client has its own key; get it from RentAll. Requests with a missing or invalid key return **401 Unauthorized**.

## Request-level identifiers

Intake requests (POST / PUT) send `organizationId`, `officeId` and `vendorId` once, on the outer request object, with an array of records. GET requests send them as query parameters.

## Batches

A request can carry 1–50 records. Each record is handled on its own: the response lists a result for every record, so one bad record does not stop the others. Only request-level problems (identifiers, the records array, more than 50 records) reject the whole request.

## Reference

[Download the full reference as a PDF](https://docs.rentallexchange.com/api/pdf/RentAll-API.pdf) (cover, table of contents and every page below; updated with each release).

- [Property API](property.md): create, update and read properties.
- [Owner API](owner.md): create, update and read property owners.
- [Reservation API](reservation.md): create, update and read reservations.
- [Leads & Tickets API](leads-tickets.md): send rental, owner, general and partner leads, and maintenance tickets.
- [What's new](changelog.md): recent changes, newest first. Items that changed recently are also highlighted in yellow on the reference pages.
