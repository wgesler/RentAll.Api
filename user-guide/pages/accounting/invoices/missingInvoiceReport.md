# Missing Invoice Report

The Missing Invoice Report is a billing control that identifies reservation billing periods in the selected dates for which no invoice exists. Review it regularly to catch omissions in recurring billing and prevent gaps in receivables.

Each row shows the invoice RentAll would create, with its lines. Before creating invoices, review the reservation's billing dates, rates, fees, and billing arrangements.

- Use **Start Date** and **End Date** in the top bar to choose the billing periods listed. **Start Date** starts blank and **End Date** starts as the last day of the current month, so every month through this month is checked. A row is shown when any part of its billing period falls within the dates. Changing either date reloads the report and clears any selected rows.
- Choosing a **Start Date** sets **End Date** to the last day of that month. To cover more months, move **End Date** later.
- Dates can include future months, so you can check next month's invoices before it starts. To check earlier months, change the dates; clear both to see everything through the current month.
- **Create** an invoice for one row, or select several rows and create them together.
- Select **Ignore** only when a billing period has been intentionally excluded from invoicing. Do not use Ignore to hide an unresolved billing problem.
- Select the reservation to open it.

Rows include the company invoice, the tenant's invoice when the reservation has Tenant Incidentals, and the referral invoice when the referral fee is billed separately.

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

<!-- Screenshot: The Missing Invoice Report with a row expanded. -->
