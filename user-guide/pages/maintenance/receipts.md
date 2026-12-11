# Receipts

Receipts document expenditures incurred for property operations or company activity. A receipt records the vendor, transaction date, amount, supporting documentation, and allocation of the expense. One receipt can be allocated across several properties, accounts, or work orders according to the nature of the expense and who is responsible for it.

The list identifies each receipt's code, number, date, amount, vendor, bank card, property, work order, description, type, creator, and whether it is a utility. Select **Drafts** to review drafts instead.

## Recording a receipt

- **Properties**, **Vendor**, **Bill Number**, **Receipt/Bill Date**, **Due Date**, **Accounting Period**, **Amount**, and **Description**.
- **Choose Receipt** attaches the image or PDF. When none exists, select **No Receipt Available**.
- **IsUtility** identifies a utility bill (see below).
- **Business Private** identifies a company expense not associated with a property.
- For a foreign currency, select **ShowUSD** and enter the **Exchange Rate** (**Today's Rate** retrieves the current rate); RentAll calculates the **USD Amount**.
- **Save & New** saves and opens a new receipt.

A receipt paid with a company **bank card** is a paid expenditure. A receipt with no bank card is a **bill**: an amount owed to the vendor and paid later from [Accounting → Bills](../accounting/bills-receipts/bills.md).

## Expense Allocation and Financial Responsibility

Receipt splits determine how an expenditure is allocated and which party ultimately bears it. A single vendor transaction may contain expenses for different properties or responsible parties. **Add Split** adds an allocation; every split requires a description, which becomes the accounting memo.

| Type | Recorded as | How the responsible party is charged |
|------|-------------|--------------------------------------|
| Tenant (T) | Tenant expense account (or the account selected on the split) | Through a **Tenant** work order, which invoices the tenant. |
| Owner (O) | Owner expense account (or the selected account) | Through an **Owner** work order, which charges the owner. A **utility** bill's owner split charges the owner directly. |
| Company (C) | Company expense account | The company bears the cost. |
| Departure (D) | Departure expense account | Covered by the reservation's departure fee. |
| Non Expense (N) | No accounting entry | Not treated as an expense. |

A Tenant or Owner split does not by itself charge the tenant or owner. The charge is made when the split is added to a work order, and each split can be used on only one work order line. This prevents the same expense from being charged twice. The exception is a utility bill (**IsUtility**), whose owner split is charged to the owner immediately.

The receipt's accounting entry is created when it is saved with a receipt date and accounting period and at least one split that is not Non Expense.

## Draft receipts

Draft receipts are expenditures captured or imported but not yet finalized, for example a photograph taken with the RentAll mobile receipt capture, or a card transaction imported through [Credit Card Statement Matching](../accounting/bills-receipts/receipts.md). Drafts do not create accounting entries.

Open a draft and review the supporting image, amount, date, vendor, property, and allocation, correct anything the capture extracted incorrectly, and save it to finalize the receipt.

Related: [Record a Property Receipt](../workflows/record-receipt.md) and [Allocate a Receipt Across Parties](../workflows/split-receipt.md).

![The Receipts list](images/receipts-list.png)

![A receipt with splits of two different types](images/receipt-splits.png)

![A receipt split to a work order, with the receipt image](images/receipt-work-order.png)
