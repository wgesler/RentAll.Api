# Escrow (E2)

The Escrow report compares each property's owner obligations, prepaid funds, and uncollected rent, to determine how much of the owner escrow account is required to cover owners and how much may be transferred.

| Field | Definition |
|-------|-----------|
| AP Balance | The owner payable balance for the property as of the report date (credits less debits). |
| PrePaids | The owner's share of prepayments applied to invoices, that is, funds collected in advance for the owner. |
| Not Collected | The owner's share of rent invoiced but not yet collected (Owner Expected less Owner Actual, per invoice period, never negative). |
| Total | AP Balance + PrePaids − Not Collected. |
| E2 | The Total when it is positive; zero otherwise. E2 is the escrow the property requires. |

## Transfer

The report footer shows the **escrow owners** bank account balance. Enter a **Cushion** (a reserve to keep in the account). **Transfer** is calculated as:

**Escrow owners balance − (total E2 + Cushion)**

A positive Transfer is the amount in escrow beyond what owners require, which may be transferred out; a negative Transfer means the escrow account is short of owner obligations and should be investigated. **Transfer** starts a transfer from the report. **Print** and **Excel** export it.

<!-- Screenshot: The Escrow report with its footer. -->
