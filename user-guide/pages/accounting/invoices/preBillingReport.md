# Pre-Billing Report

The Pre-Billing Report lets accounting staff review and generate expected reservation invoices for a selected **billing month**, so recurring invoices can be prepared and checked before distribution.

Review rates, reservation extensions, billing periods, and additional charges, then select the rows to create. If no reservations need billing, the report says so.

The Missing Invoice Report finds billing periods that should already have been invoiced; the Pre-Billing Report prepares invoices for an upcoming month. Rows include the company invoice, the tenant's invoice when the reservation has Tenant Incidentals, and the referral invoice when the referral fee is billed separately.

## How the report works

The Pre-Billing and Missing Invoice reports use the same rules; they differ only in the dates they cover.

| | Pre-Billing Report | Missing Invoice Report |
|---|---|---|
| Dates | One billing month. | Any range of dates. |
| Opens on | The billing month you choose. | **Start Date** blank and **End Date** the last day of the current month, so every earlier month is checked too. |
| Earliest month | The office's invoice start month. | The office's invoice start month. |
| When a month is listed | When the company's invoices bill fewer nights than the stay has in that month. | Same. |
| Partly billed month | Listed, for the nights not yet billed. | Same. |
| Ignored months | Left out. | Left out. Use **Ignore** on this report to exclude a month. |
| Invoices that count | Found by reservation number. Only **Standard** invoices cover the company's nights; **Tenant Incidentals** invoices cover the tenant's months. **Manual**, **Referral** and **Work Order** invoices never count. | Same. |
| Tenant Incidentals | A tenant invoice is listed for each month, from the month Tenant Incidentals was added, that has no tenant invoice. | Same. |
| Referral invoice | When the reservation bills its referral fee as a separate invoice, a referral invoice is listed with the company invoice. | Same. |
| Brought up to date | The reservations in the billing month. | Every active reservation. |

<!-- Screenshot: The Pre-Billing Report. -->
