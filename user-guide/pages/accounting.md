---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Accounting

The Accounting module provides an integrated financial environment for rental operations, vendor obligations, owner accounting, bank activity, and financial reporting. Financial transactions originate from operational activity throughout RentAll (reservations, invoices, receipts, work orders, payments, deposits, and transfers), and RentAll generates the corresponding journal entries from them. This reduces duplicate manual entries and keeps each financial record traceable to the activity that produced it.

Not every record produces a journal entry: draft receipts, Non Expense receipt splits, Company work orders, and other records with no financial effect do not.

Accounting is available to accounting staff, accounting administrators, office administrators, and administrators. The **Owners**, **Reports**, and **General Ledger** groups are available to administrators only. Use the buttons in the title bar to move between groups, and select the office (and, where shown, property and dates).

## The Rental Accounting Lifecycle

1. **Invoicing.** An invoice establishes the amount a tenant or corporate client owes for rent, fees, and other charges. It records the receivable in **Accounts Receivable**. For a Property Management property, it also records the owner's share of the rent as **Owner Expected** proceeds owed to the owner.
2. **Payment collection.** A payment records funds received and applies them to invoices. An invoice payment moves the amount from Accounts Receivable to **Undeposited Funds**. A payment received before the invoice's accounting period is a **prepayment**: it is held as a liability and applied to the invoice in its accounting period (see [Prepayments](accounting/invoices/payments.md#prepayments)).
3. **Bank deposit.** A deposit records collected funds entering the escrow bank account. Payments in a deposit are linked to it for traceability.
4. **Fund allocation and transfer.** Collected rent may contain amounts belonging to owners, security deposit liabilities, waiver charges, and management compensation. When a payment is recorded, RentAll records these components as **actual** entries (owner actual, security deposit actual, fees actual). The transfer reads them to allocate the deposited funds to owner escrow, security deposit, SDW escrow, and business accounts; the business share is the remainder.
5. **Owner accounting.** Owner accounting tracks owner proceeds, expenses, available funds, and distributions. Amounts invoiced on behalf of an owner (expected) are distinguished from amounts actually collected (actual) and from funds available for distribution.
6. **Reconciliation.** Bank reconciliation verifies that recorded activity agrees with the bank and credit card statements.

RentAll records deposits, transfers, and payments to owners and vendors; it does not move money at the bank. The only transactions RentAll initiates are incoming card and ACH debit charges through the office's payment integration.

## Financial terminology

| Term | In RentAll |
|------|-----------|
| Accounts Receivable | Amounts invoiced to tenants and clients and not yet paid. |
| Accounts Payable | Amounts owed to vendors on bills. |
| Undeposited Funds | Invoice payments recorded but not yet included in a bank deposit. |
| Untransferred Funds | Deposits recorded in the escrow account and not yet allocated by a transfer. |
| Owner Payable | Owner accounts payable: amounts owed to owners, increased by owner proceeds and reduced by owner expenses and distributions. |
| Owner escrow | The bank account holding funds that belong to owners. |
| Security deposit liability | Refundable deposits held for tenants, owed back subject to the lease. |
| Prepayment | A payment received before the accounting period of the invoice it pays; held as a liability until that period. |
| Accrual view | Income reported in the period it is invoiced. |
| Cash view | Income reported in the period it is received. |
| Owner Expected | The owner's share of rent, recorded when the invoice is created. |
| Owner Actual | The owner's share of rent actually collected, recorded when the payment is received. These are cash-only entries used for owner accounting and excluded from standard financial reports. |

## Owner accounting methods

Each office records owner proceeds using its **IRS Method Type** ([Settings → Offices](settings/offices.md)):

- **IRS Net Method:** the invoice credits Owner Payable with the owner's share of rent only, and records the same amount as a rent expense. The management fee is never part of the owner's figures.
- **IRS Gross Method:** the invoice credits Owner Payable with the full owner rent charge and then debits Owner Payable with the management fee (the office percentage) as a separate line. The owner's records show gross rent less the fee; the owner's share is recorded as a rent expense.

The method affects how owner proceeds are presented. It is separate from the accrual and cash views, which determine *when* income is reported.

The owner's share is determined by the property agreement, or the reservation's override:

- **Flat Rate:** a fixed monthly amount, prorated for partial months.
- **Percentage:** the Revenue Split (Owner) % of rent.
- **Minimum:** the greater of the percentage share and the prorated minimum.

## Accounting period controls

- **Transaction date:** when the activity occurred (for example a payment date).
- **Accounting period:** the month the transaction is reported in. An invoice's accounting period is the month it bills.
- **Posting:** entries are **Open** until posted. Posted entries can be unposted.
- **Soft-closed periods:** set on the accounting office. Entries through the soft-closed month are marked soft-closed and can no longer be posted or unposted. Completing a bank reconciliation also soft-closes the entries it clears.
- **Hard-closed periods:** entries through the hard-closed month are marked hard-closed and **cannot be changed**. RentAll rejects any change to a document whose entry is hard-closed.

Related: [Month-End Accounting Review](workflows/month-end-review.md).

<!-- Screenshot: Accounting with the group buttons in the title bar. -->
