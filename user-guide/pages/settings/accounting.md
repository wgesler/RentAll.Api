---
roles: [Admin, SuperAdmin, OfficeAdmin, PartnerAdmin]
hideForPartner: true
---

# Accounting

Accounting settings establish the financial configuration used to record transactions, manage bank accounts, process payments, print checks, and control accounting periods. Each office has an **accounting office** record.

Office administrators see and change only their own offices: the ones in their **Office Access**.

## Accounting office

- Company details for financial documents: name, address, phone, email, website, and logo.
- **Start Month/Year:** when accounting begins for the office. **Invoice Start Month/Year:** when RentAll begins generating invoices.
- **Year End Month/Day:** the fiscal year end.

## Period controls

- **Soft Closed Month/Year:** entries through this month are soft-closed and can no longer be posted or unposted.
- **Hard Closed Month/Year:** entries through this month are hard-closed and cannot be changed.

Moving these dates forward closes entries; moving them back reopens entries after the new date. See [Accounting period controls](../accounting.md#accounting-period-controls).

## Bank accounts and checks

Bank information (name, routing, SWIFT code, address, phone) and the **Bank Accounts** used by the office, each with its account number and **next check number**. Each bank account must be linked to its chart of account before checks can be printed from it. The check layout editor sets where each item prints on your check stock.

## Bank cards

The company cards used to pay for receipts, each linked to its chart of account. A receipt paid with a card is recorded against that card's account.

## Payment integration

The **Client Billing Methods** section appears only when the organization has the **Payment Integration** feature.

- **Client Billing Methods:** the billing methods offered on reservations.
- **Payment Integration:** **None** or the processor used to charge cards and ACH debits. With **Number**, the **Merchant ID** is required.
- **Credit Card Fees:** the surcharge percentage for Visa, Mastercard, American Express, Discover, and ACH Debit, added when a payment is charged unless the card has Disable Surcharge.

## Default Chart of Accounts

The accounts RentAll records to automatically: accounts receivable, undeposited funds, prepayment, owner payable, escrow and security deposit bank accounts, the default tenant, owner, company, and departure expense accounts, and the work order and departure accounts. These must be set for automatic entries to be created.

<!-- Screenshot: An accounting office's settings. -->
