---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Collect an Electronic Payment

**Purpose:** charge a payer's authorized card or bank account through the payment integration.

**Prerequisites:** the office uses a payment integration; the payer has an authorized payment method (or will receive a payment link).

## Steps

1. If the payer has no payment method, use **Send Payment Email** on the reservation or contact; the payer authorizes a card or bank account, or pays through the link.
2. Confirm the default payment method on the contact, and whether the card surcharge applies.
3. **Accounting → Invoices:** select the CC or ACH invoices and choose **Process Payment** (or use **Charge Card on File** or **ACH Debit** on the reservation).
4. Review the results summary for each charge.

## Results

Successful charges are recorded as payments against the invoices and appear in Undeposited Funds.

## Common mistakes

- Processing again after an uncertain result without checking the summary and the payment list.
- Forgetting that the surcharge is added unless the card has Disable Surcharge.
