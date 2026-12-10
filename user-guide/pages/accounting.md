---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
---

# Accounting

Invoicing, payments, vendor bills, bank deposits and transfers, owner statements, financial reports and the general ledger. Every accounting document (invoice, payment, receipt, bill, deposit, transfer, work order) creates its own **journal entry** automatically.

Accounting is open to accounting staff, accounting admins, office admins and admins. **Owners, Reports** and **General Ledger** are for **admins only**.

## How the money moves

For a normal tenant invoice:

1. **Invoice:** charges the tenant. Money is owed in **Accounts Receivable**.
2. **Payment:** the tenant pays. The amount leaves Accounts Receivable and sits in **Undeposited Funds** (account 1499).
3. **Deposit:** one or more payments are deposited into an **escrow bank** account. This removes them from Undeposited Funds.
4. **Transfer:** the deposit is moved out of escrow to where it belongs: **owner escrow**, **security deposit**, **business**, and any other escrow bucket. The business share is what is left over.

The payment's journal entry only touches Undeposited Funds and Accounts Receivable. The owner, security deposit and fee amounts are separate "actual" entries linked to the payment, and the transfer reads those to decide how to split the money.

## Groups

Use the buttons in the title bar to switch between **Invoices**, **Vendors**, **Bank**, **Owners**, **Reports** and **General Ledger**. Choose an office and, where shown, a property and dates at the top.

> **Screenshot to add:** Accounting with the group buttons in the title bar.
