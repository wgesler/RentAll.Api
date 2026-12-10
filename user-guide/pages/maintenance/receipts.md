# Receipts

Receipts and bills for money spent on a property.

**List columns:** Code, Receipt, Receipt Date, Amount, Vendor, Bank Card, Property, IsActive, Work Order, Description, Type, Created By and IsUtility. Tick **Drafts** to see draft receipts instead.

## A receipt

- **Properties**, **Vendor**, **Bill Number**, **Receipt/Bill Date**, **Due Date**, **Accounting Period**, **Amount** and **Description**.
- **Choose Receipt** attaches the image or PDF. If there isn't one, tick **No Receipt Available**.
- **IsUtility** marks a utility bill; owner utility charges are labelled as utilities on owner statements.
- **Business Private** marks a company expense that isn't tied to a property.
- For another currency, tick **ShowUSD** and enter the **Exchange Rate** (**Today's Rate** fills in the current rate); RentAll shows the **USD Amount**.
- **Save & New** saves and opens a blank receipt.

## Splits: who pays

**Add Split** divides the receipt across properties, accounts or work orders. Each split has a **Type**, which decides who is charged:

| Type | Charged to | Default account if none chosen |
|------|-----------|-------------------------------|
| Tenant (T) | The tenant | The accounting office's default tenant expense |
| Owner (O) | The owner, through owner accounts payable; appears on owner statements | Default owner expense |
| Company (C) | Your company | Default company expense |
| Departure (D) | Covered by the departure fee | Default departure expense |
| Non Expense (N) | Nobody; no journal entry is made | none |

Every split needs a **description**, which becomes the journal entry memo.

## Drafts

Drafts are receipts started but not finished, for example a photo taken on a phone or a line imported from a card statement (Accounting → Vendors). Open a draft, complete it and save it to make it a real receipt.

> **Screenshot to add:** A receipt with two splits of different types.
