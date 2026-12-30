---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Generate Monthly Invoices

**Purpose:** invoice all recurring reservation charges for a month.

**Prerequisites:** reservations with billing dates and rates; office cost codes configured.

## Steps

1. **Accounting → Invoices → Pre-Billing Report:** select the billing month.
2. Review each expected invoice's rate, period, and lines; correct the reservation where needed.
3. Select the rows and create the invoices.
4. Distribute them from **Invoices** (Email or Print) according to each client's invoice method.
5. Run the **Missing Invoice Report** with **Start Date** and **End Date** cleared (it opens with Start Date blank, through the end of the current month) to confirm no earlier period was missed; Ignore only intentional exclusions.

## Consequences

Each invoice records the receivable and, for managed properties, the owner's share. Owner statements and the Escrow report reflect invoiced owner rent.

## Common mistakes

- Creating invoices before correcting reservation rates.
- Using Ignore to clear exceptions that are not intentional.
- Expecting these reports to create Tenant Incidentals invoices (they do not).
