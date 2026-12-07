# What's new

Newest first. Changed items are highlighted in yellow on the reference pages.

## 2026-12-07

**Property API**

- Property `externalRefNo` (optional). If not supplied and the office is configured to use external reference numbers, `propertyCode` is used.
- POST and PUT handle each property in the batch on its own: valid properties are saved, invalid ones (or, for PUT, a `propertyCode` that does not exist) come back as failed items in `results`. The response is 200 unless the request itself is invalid.
- Property calendars are sent and returned as `iCalUrls`.
- GET List and Detail return `externalRefNo` and the agreement terms (`agreementType`, `agreementOwnerFlatRate`, `agreementOwnerSplit`, `agreementOfficeSplit`).
- GET List returns active properties only.
