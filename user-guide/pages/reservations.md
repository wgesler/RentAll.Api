# Reservations

The Reservations module manages the contractual, operational, and financial details of rental occupancy. A reservation establishes the property, occupant, responsible billing parties, occupancy dates, rental terms, fees, payment arrangements, and owner compensation structure.

Reservation information is used throughout RentAll: it generates lease documents, drives arrival and departure activity on the [Dashboard](dashboard.md), establishes billing schedules, and supports financial and owner reporting.

The list identifies each reservation's code, reference number, property, agent, occupant, contact, company, dates, billing method, and currency. **Selection** filters by property characteristics. Select **InActive** to review inactive reservations.

## Tabs

[Reservation](reservations/reservation.md), [Information](reservations/information.md), [Lease](reservations/lease.md), [Invoices](reservations/invoices.md), [Emails](reservations/emails.md), and [Documents](reservations/documents.md). Information and Lease require the organization's **Leasing** feature; Information is available to administrators.

## Reservation statuses

Reservation status identifies the current stage or purpose of a reservation, and determines its color on the [Boards](boards.md). Some statuses represent tenant occupancy; others represent inventory restrictions, owner use, or maintenance blocks.

| Status | Category |
|--------|----------|
| Pre-Booking | Tentative; the arrival date can still be changed freely. |
| Confirmed | Booked occupancy. |
| Checked-In | The tenant is in residence. |
| Month to Month | Occupancy continuing on a month-to-month basis. |
| Gave Notice | The tenant has given notice to vacate. |
| First Right of Refusal | Held for a party with first refusal. |
| Early Move Out | The tenant is leaving before the scheduled departure. |
| Maintenance | Inventory block for maintenance. |
| Owner Blocked | Inventory block for the owner's use or hold. |
| Offline | Inventory block while the property is offline. |
| Checked-Out | The tenant has departed. |

Only statuses enabled in [Settings → Colors](settings/colors.md) can be selected.

## Reservation types

- **Individual:** a reservation for an individual tenant, billed according to the reservation's billing arrangements.
- **Corporate:** a reservation for a corporate client, typically housing an employee or other designated occupant. **Billed to Employer** becomes available: when selected, the lease identifies the company as the responsible party and lists the tenant separately.
- **Owner:** the owner's use of their own property rather than a revenue-generating rental. Billing, fee, and owner compensation fields are locked, no agent is assigned, and the reservation is excluded from security deposit tracking.
- **Platform:** a reservation originating through an external rental or booking platform.

<!-- Screenshot: The reservation list. -->
