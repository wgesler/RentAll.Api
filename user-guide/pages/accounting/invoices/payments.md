# Payments

The Payments tab is a consolidated record of funds received and disbursed. Each payment identifies the date, type, amount, and the obligations it was applied to, providing traceability between invoices, bills, owner transactions, and later bank activity.

| Kind | What it records |
|------|-----------------|
| Invoice | Funds received from a tenant or client against invoices. |
| Bill | Funds paid to a vendor against bills. |
| Owner Outbound | A distribution to an owner. |
| Owner Inbound | Funds received from an owner. |

**Payment types:** Check, ACH, EFT, Online Banking, Wire Transfer, Credit Card, Credit Card Refund, and Security Deposit.

A payment's **Amount** and **Allocated** amount can differ; expand the payment to see exactly how it was applied. For invoice payments, the **Deposit** column shows the deposit that included it. The deposit workflow applies to incoming invoice payments; bill and owner payments do not pass through Undeposited Funds.

Once an invoice payment is included in a deposit, it is locked: its amount, date, and invoice allocation cannot be changed from the invoice. Remove it from the deposit first.

## Prepayments

A payment dated **before the accounting period of the invoice it pays** is a prepayment:

1. When received, the payment is recorded as usual (Undeposited Funds and Accounts Receivable), and an additional entry moves the amount to the **prepayment liability**.
2. In the invoice's accounting period, RentAll applies it: the prepayment liability is cleared against Accounts Receivable, and the owner's share is recognized as collected.

Receiving a prepayment is not rental income; the income is recognized in the period the invoice covers. A payment that covers more than one period is split across them, and any unapplied amount remains a prepayment.

Related: [Receive and Apply a Prepayment](../../workflows/prepayment.md).

<!-- Screenshot: The payments list with one payment expanded. -->
