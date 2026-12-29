# Work Orders

Work orders document the labor, materials, and other costs of work performed at a property. Beyond recording the work, a work order establishes who is financially responsible and generates the corresponding tenant charge or owner expense.

The list identifies each work order's code, title, property, type, reservation, description, amount, date, creator, and QuickBooks status. Select **OwnersOnly** to show owner work orders only.

## Work order types

Selecting the correct type is essential because it determines how the cost is recorded.

| Type | Effect when saved |
|------|-------------------|
| Tenant | A **reservation is required**. RentAll generates an invoice to the tenant for the total (tenant damages), unless **Use Departure Fee** applies. |
| Owner | The total is charged to the **owner** (owner accounts payable) and appears on owner statements. **Apply Markup** is selected by default. |
| Company | The company bears the cost; no one is charged. |

## Lines

Each line has a description, an optional receipt split, an amount, hours, and a labor cost.

- Attach the receipt split for materials so the work order is supported by documentation. A Tenant work order lists only Tenant splits and an Owner work order only Owner splits, and each split can be used once.
- Labor is **hours × labor cost**. The labor cost defaults to the property agreement's **Hourly Labor Cost**.
- **Apply Markup** (owner work orders) adds the property agreement's **Markup** percentage to receipt amounts. Labor is not marked up.
- **Use Departure Fee** (tenant work orders) is selected automatically when a line uses a **Departure** split; the cost is then covered by the departure fee and no tenant invoice is generated.
- **Entered in QB** records that the work order was entered in QuickBooks.

**Example:** an owner work order has a $100 materials receipt, two hours of labor at $40 per hour, and a 10% property markup. The materials line is $110 ($100 + 10%), labor is $80, and the owner is charged $190.

**Print**, **Email**, **Download**, and **Document** produce the work order document. The attached receipts follow it: photo receipts print two to a page, and each page of a PDF receipt prints on its own page.

![The Work Orders list](images/work-orders.png)

![A work order with a labor line](images/work-order.png)
