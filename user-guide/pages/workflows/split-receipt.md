---
features: [Management]
---

# Allocate a Receipt Across Parties

**Purpose:** divide one vendor transaction among properties or responsible parties.

**Example:** a $300 hardware store receipt covers $200 of repairs a tenant damaged at one property and $100 of supplies for the company.

## Steps

1. Record the receipt for $300.
2. Add a **Tenant** split for $200 on the property, with a description.
3. Add a **Company** split for $100, with a description.
4. Save, then create a **Tenant** work order for the reservation using the $200 split ([Create a Tenant Damage Work Order](tenant-damage-work-order.md)).

## Consequences

The company's $100 is a company expense; the $200 is invoiced to the tenant through the work order. Confirm that the splits total the receipt amount.

## Common mistakes

- Using one split for mixed responsibilities.
- Omitting split descriptions (required for the accounting memo).
