---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Accounting

The Accounting module provides an integrated financial environment for rental operations, vendor obligations, owner accounting, bank activity, and financial reporting. Financial transactions originate from operational activity throughout RentAll (reservations, invoices, receipts, work orders, payments, deposits, and transfers), and RentAll generates the corresponding journal entries from them. This reduces duplicate manual entries and keeps each financial record traceable to the activity that produced it.

Not every record produces a journal entry: draft receipts, Non Expense receipt splits, Company work orders, and other records with no financial effect do not.

Accounting is available to accounting staff, accounting administrators, office administrators, and administrators. The **General Ledger** group is available to administrators only. Use the buttons in the title bar to move between groups, and select the office (and, where shown, property and dates).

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

Each office records owner proceeds using its **IRS Method Type** ([Settings → Offices](settings/offices.md)): **IRS Net Method** or **IRS Gross Method**. Both methods leave the owner with the same amount. They differ in what the owner's records show: Net shows only the owner's share, and Gross shows the full rent with the management fee taken out as a separate line. The method is separate from the accrual and cash views, which determine *when* income is reported.

Owner entries are created only for **Property Management** properties with a property agreement.

**Amounts used**

- **Rent:** the invoice lines that post to a rental income account.
- **Owner's share of rent:** set by the property agreement, or the reservation's override:
    - **Flat Rate:** a fixed monthly amount, prorated for partial months.
    - **Percentage:** the Revenue Split (Owner) % of rent.
    - **Minimum:** the greater of the percentage share and the prorated minimum.
- **Charge Owner lines** (Gross only): invoice lines whose cost code has the Transaction Type **Charge Owner Prorate** or **Charge Owner One Time** ([Cost Codes](settings/cost-codes.md)).

**Accounts used**

- **Rent Expense:** the office's furnished or unfurnished rent expense account, depending on the property.
- **Owner Payable:** the accounting office's **Owner A/P** account ([Accounting settings](settings/accounting.md)).

### IRS Net Method

**Owner Expected** (created with the invoice):

| Account | Debit | Credit |
|---------|-------|--------|
| Rent Expense | Owner's share of rent | |
| Owner Payable | | Owner's share of rent |

The management fee never appears in the owner's figures. Charge Owner lines are not included.

**Owner Actual** (created with each payment, cash-only): payments are applied in date order to the security deposit first, then rent, then fees. Each Owner Actual records the owner's share of the rent paid so far, less the Owner Actuals already recorded for earlier payments. Once the rent is paid in full, the Owner Actuals add up to the Owner Expected. The lines are the same two as Owner Expected.

Example: rent of $4,999.00 with an 88% owner split records $4,399.12 to Owner Payable.

### IRS Gross Method

**Owner Expected** (created with the invoice):

| Part | Account | Debit | Credit |
|------|---------|-------|--------|
| Rent | Rent Expense | Full rent | |
| Rent | Owner Payable | | Full rent |
| Management Fee | Owner Payable | Rent less the owner's share | |
| Management Fee | Rent Expense | | Rent less the owner's share |
| Each Charge Owner line | Owner Payable | | Full line amount |
| Each Charge Owner line | Owner Payable | Office % of the line | |
| Charge Owner lines | Rent Expense | Owner's share of those lines | |

- **Management Fee:** the rent less the owner's share, so it follows the agreement's fee type. For Percentage it is the office's share of rent; for Flat Rate and Minimum it is the rent less the flat or minimum amount. Its lines are described **Owner: Management Fee**.
- **Charge Owner line fee:** the agreement's **Revenue Split (Office) %** (or 100% less the owner's %, or the reservation's override), applied to each line separately. It applies to Percentage agreements only; Flat Rate and Minimum agreements have no fee on these lines. Each fee line is described with the line and the percentage, for example **Pet Fee (12%)**.
- For the rent, Owner Payable ends at the owner's share, the same amount the Net method records.

**Owner Actual** (created with each payment, cash-only):

- **Rent:** each payment records the same rent and Management Fee lines for the rent it covers, in proportion to the owner's share collected so far. Once the rent is paid in full, the Owner Actuals add up to the Owner Expected.
- **Charge Owner lines:** recorded with their fee lines once the payments reach the owner's share of those lines. A partial amount is recorded without the fee lines.

Example: rent of $4,999.00 with an 88% / 12% Percentage agreement records:

| Account | Debit | Credit |
|---------|-------|--------|
| Rent Expense | $4,999.00 | |
| Owner Payable | | $4,999.00 |
| Owner Payable (Management Fee) | $599.88 | |
| Rent Expense (Management Fee) | | $599.88 |

Owner Payable and Rent Expense both end at $4,399.12, the owner's share.

### Owner statements and reports

- The **cash** owner statement and report use Owner Actual entries; the **accrual** owner report uses Owner Expected entries.
- With the Gross method, the owner's income shows the full rent, and the Management Fee appears once as a charge, with the dates of the rent it was taken from: from the Owner Actual on the cash statement and from the Owner Expected on the accrual report. On the cash statement, each Charge Owner line fee is its own charge.
- Changing the IRS Method Type affects owner entries created afterward. An existing invoice's owner entries are rebuilt in the new method when the invoice is saved again (and, for a deposited payment, when the payment is saved), or when the invoice health fix runs.

## Accounting period controls

- **Transaction date:** when the activity occurred (for example a payment date).
- **Accounting period:** the month the transaction is reported in. An invoice's accounting period is the month it bills.
- **Posting:** entries are **Open** until posted. Posted entries can be unposted.
- **Soft-closed periods:** set on the accounting office. Entries through the soft-closed month are marked soft-closed and can no longer be posted or unposted. Completing a bank reconciliation also soft-closes the entries it clears.
- **Hard-closed periods:** entries through the hard-closed month are marked hard-closed and **cannot be changed**. RentAll rejects any change to a document whose entry is hard-closed.

Related: [Month-End Accounting Review](workflows/month-end-review.md).

<!-- Screenshot: Accounting with the group buttons in the title bar. -->
