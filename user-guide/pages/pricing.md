---
roles: [SuperAdmin]
---

# Pricing

## Feature prices

| Feature | Monthly price |
|---|---|
| Main Program | $250 |
| Accounting | $200 |
| Inspections/Maintenance | By tier (below) |
| Leasing | $100 |
| Owners | $100 |
| Leads | $50 |
| Ticketing | $50 |
| Partner Integration | $30 |
| Payment Integration | $25 |
| DocuSign | $25 |
| QuickBooks | $25 |

These are the starting prices. The Pricing page always shows the current ones.

## Pricing rules

| Component | Rate |
|---|---|
| First office | Included |
| Each additional office | $100 |

Deleted properties aren't counted.

**Inspections/Maintenance** is one flat monthly price, set by the organization's active properties:

| Active properties | Monthly price |
|---|---|
| 1–50 | $100 |
| 51–150 | $150 |
| 151–250 | $200 |
| 251 and up | $250 |

**Properties** are each charged at the price of the tier they fall in. Active and inactive properties are counted separately:

| Properties | Each active | Each inactive |
|---|---|---|
| 1–25 | Included | $0.50 |
| 26–150 | $5 | $0.50 |
| 151 and up | $4 | $0.50 |

## How a subscription is worked out

| Part | Amount |
|---|---|
| Features | The prices of the organization's features, including the Main Program and its Inspections/Maintenance tier |
| Property fees | The active properties in each tier × that tier's price |
| Inactive property fees | The inactive properties in each tier × that tier's inactive price |
| Office fees | (Active offices − Included Offices) × Each Additional Office, or nothing when at or under the included number |
| Monthly subscription | Features + Property fees + Inactive property fees + Office fees |
| Fixed monthly fee | An agreed monthly price for the organization, 0.00 when there is none; when more than 0.00, the final monthly pricing is this fee |
| Negotiated discount | The organization's agreed monthly discount, in dollars: −200 takes $200 off, and 200 adds $200. With a fixed monthly fee it is worked out as Fixed monthly fee − Monthly subscription |
| Final monthly pricing | Monthly subscription + Negotiated discount, never below zero (with a fixed monthly fee, the fee itself) |
| Annual subscription | Final monthly pricing × 12 |

**Example:** at the starting prices, an organization with 233 active properties, 115 inactive properties and 6 active offices pays:

- 125 × $5 + 83 × $4 = **$957** in property fees;
- 115 × $0.50 = **$57.50** in inactive property fees;
- (6 − 1) × $100 = **$500** in office fees;
- its features on top of that, with Inspections/Maintenance at **$200**.

## Default and organization pricing

Choose the pricing with **Organization** in the title bar:

- **All Organizations** shows the default pricing, used by every organization that has no pricing of its own. The table lists every organization, each at its own pricing or the default. Organizations marked **IsDemo** are left out of the table and its totals.
- **One organization** shows that organization's pricing, or the default if it has none. **Save** keeps the prices as that organization's own.

Choose an organization to enter its **Negotiated Discount** or its **Fixed Monthly Fee**; saving either gives the organization its own pricing.

With a **Fixed Monthly Fee**, the organization's price stays the same as its properties, offices and features change: the Negotiated Discount is worked out from the fee and can't be typed, and it goes down when the subscription goes up and up when the subscription goes down. If the subscription falls below the fee, the discount is positive, so the organization still pays the fee. Set the fee back to 0.00 to type a discount again.

Once an organization has its own pricing, later changes to the default don't change it.

## Change the prices

1. Type the new prices, counts or tier starts. A tier ends where the next one starts; use **Add Tier** or the delete button to change how many there are. The table and totals change as you type, so you can try prices before keeping them.
2. Select **Save** to keep the new prices. Leave the page or choose another organization without saving to discard them.

Prices take up to 2 decimals. Included offices and tier starts take whole numbers. The first tier always starts at 1.

Changing prices here doesn't change any invoice already created in **Billing**.
