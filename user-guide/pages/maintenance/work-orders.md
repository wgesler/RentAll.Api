# Work Orders

A work order records work done at a property, with its materials and labour, and decides who pays for it.

**List columns:** Code, Title, Property, Type, Reservation, Description, Amount, Work Order Date, Created By, QB and IsActive. Tick **OwnersOnly** to show only owner work orders.

## Work order types

| Type | What happens on save |
|------|---------------------|
| Tenant | A **reservation is required**. RentAll creates an **invoice** to the tenant for the total (tenant damages), unless **Use Departure Fee** is on. |
| Owner | The total is charged to the **owner** (owner accounts payable) and appears on owner statements. **Apply Markup** is on by default. |
| Company | Your company pays. |

## Lines

Each line has a description, an optional receipt, the amount, hours and labour cost. The **labour cost per hour** defaults from the property agreement's **Hourly Labor Cost**. **Add Item** adds a line.

- **Apply Markup** (owner work orders only) adds the property's markup to receipt amounts.
- **Use Departure Fee** (tenant work orders) is ticked automatically when a line's receipt split is a **Departure** split. The cost is then covered by the departure fee and no tenant invoice is created.
- **Entered in QB** marks the work order as entered in QuickBooks (the **QB** column).
- **Print** and **Email** produce the work order document.

> **Screenshot to add:** An owner work order with lines and Apply Markup ticked.
