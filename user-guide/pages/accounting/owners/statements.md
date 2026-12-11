# Accrual & Cash

The Accrual & Cash report provides two perspectives on the performance of managed properties, by property, for a selected period. Select **Cash** to change perspective.

- **Accrual view:** owner income is the owner's share of rent **invoiced** (Owner Expected) in the period.
- **Cash view:** owner income is the owner's share of rent **collected** (Owner Actual) in the period.

The two views let management distinguish rental activity from collected funds.

| Column | Meaning |
|--------|---------|
| Invoiced Income / Received Income | Owner rent invoiced (accrual) or received (cash). |
| Owner Expenses | Bills, utilities, and work orders charged to the owner. |
| Owner Profit | Invoiced income less owner expenses, shown as zero when expenses exceed income. This is a RentAll summary value, not conventional net profit: expenses in excess of income still reduce the owner's balance. |
| Starting Balance, Owner Payment, Ending Balance | The owner's balance at the start of the period, the amount payable, and the balance carried forward (cash view). |

## Accrual rules

- Income lines are grouped by **invoice**. When an invoice and its payment both fall in the range, they appear as one line.
- A payment in the range for an invoice outside the range is omitted from the accrual view (it appears in the cash view).
- Each expense appears as its own line.
- A prepayment appears as a prepaid line in the month received, but is not income until the month it applies to.

## Cash rules

- **Owner Payment** = Starting Balance + Received Income − Owner Expenses − the property's **Working Capital Balance**, and is never less than zero.
- Prepayment receipts are not received income in the month the money arrives; they are recognized when applied.

**Example:** a May invoice paid in June contributes to May income in the accrual view and to June received income in the cash view. Neither the invoice nor the payment alone establishes the amount available to distribute, which also depends on expenses, working capital, and previous distributions.

Select an amount to drill down to the journal entries behind it.

Related: [Review Owner Income and Expenses](../../workflows/review-owner-income.md).

<!-- Screenshot: The owner report in the accrual view and in the cash view. -->
