---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Receive and Apply a Prepayment

**Purpose:** record funds received before the period they pay for, without reporting them as income early.

## Steps

1. Ensure the invoice for the future period exists (create it from the Pre-Billing Report if needed).
2. Record the payment with its actual received date ([Apply Payment](../accounting/invoices/invoices.md#apply-payment) or Process Payment).
3. Deposit the funds as usual.

## What RentAll records

- **When received:** the payment entry (Undeposited Funds and Accounts Receivable) plus a prepayment entry moving the amount into the **prepayment liability**.
- **In the invoice's accounting period:** the prepayment is applied (liability cleared against Accounts Receivable) and the owner's share is recognized as collected.

## Consequences

The accrual owner report shows a prepaid line in the month received but no income until the applied month; the cash report recognizes the owner's share when applied. The Escrow report includes the owner's share of applied prepayments (PrePaids).

## Common mistakes

- Dating the payment in the invoice's month when it was actually received earlier.
