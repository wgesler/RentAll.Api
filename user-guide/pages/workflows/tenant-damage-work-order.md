---
features: [Management]
---

# Create a Tenant Damage Work Order

**Purpose:** charge a tenant for damage repairs.

**Prerequisites:** the reservation; any related receipts recorded with **Tenant** splits.

## Steps

1. **Maintenance → Work Orders → Add.** Select the property, type **Tenant**, and the **reservation** (required).
2. Add lines: attach the Tenant receipt splits for materials, and add labor (hours × labor cost).
3. Save.

## Results

RentAll creates an invoice to the tenant for the work order total. If a line uses a **Departure** split, **Use Departure Fee** is selected and no invoice is created, because the departure fee covers it.

## Common mistakes

- Using an Owner or Company receipt split (only Tenant splits are listed).
- Forgetting the reservation.
