---
roles: [Admin, SuperAdmin, OfficeAdmin, PartnerAdmin]
---

# Offices

Office settings establish the operational and financial defaults for an office's rental activity.

Office administrators see and change only their own offices: the ones in their **Office Access**. Only administrators can add an office.

## Office information

Office code, name, address, phone, fax, website, logo, and the property link used on listings. **Maintenance Email**, **After Hours Phone**, and **After Hours Instructions** are the tenant-facing maintenance contacts.

## Defaults and fees

- **Reservation and lease defaults:** default rental deposit, **Days to Refund Deposit** (used to calculate a security deposit's **Return By** date), default key fee, undisclosed pet fee, and minimum smoking fee.
- **Utility allowances:** amounts for 1–4 bedroom units and houses, with low-end and high-end values, used in lease text.
- **Management defaults:** default markup, revenue split (owner and office percentages), working capital balance, hourly labor cost, and linen and towel fee, proposed for new property agreements.
- **Online and offline fees:** charges applied when properties come online or go offline.

Defaults are applied when a new record is created; changing a default does not change existing properties or reservations.

## Cost codes for charges

The cost codes RentAll uses for each standard charge and expense: furnished and unfurnished rent (charge and expense), maid service, parking, departure fee, pet fee, application fee, administrative fee, security deposit, security deposit waiver, and credit card surcharge. These determine the accounts that invoice lines and owner entries are recorded to. See [Cost Codes](cost-codes.md).

## Accounting method

**IRS Method Type**, at the top of the office's **Billing and Fees** section, selects **IRS Net Method** or **IRS Gross Method** for recording owner proceeds. See [Owner accounting methods](../accounting.md#owner-accounting-methods). Changing it affects entries created afterward. Partner organizations don't have this section.

## Quotes

**Include in Quote** selects whether the property code, pet fee, departure fee, and maid fee appear on quotes.

## Integrations

QuickBooks settings (name type, class type, base URI, and account ID) appear when the organization has QuickBooks, and DocuSign settings when it has DocuSign.

## Office options

| Option | When selected | Where it applies | Existing records |
|--------|---------------|------------------|------------------|
| Use Strict Checkboxes on Permission to Enter | A ticket linked to a reservation cannot be closed until every checklist item is selected. When cleared, tickets can be closed at any time. | Tickets | Applies the next time a ticket is closed. |
| Use External Reference Number | **Ref No** columns appear in property, reservation, contact, and Dashboard lists. When cleared, they are hidden. | Lists | Display only. |
| Invoice Pet Fee for Each Pet | The reservation's pet fee is multiplied by its number of pets on invoices. When cleared, one pet fee is charged. | Invoices | Invoices generated afterward. |
| Sort Properties Numerically | Property codes sort numerically (2 before 10). When cleared, they sort alphabetically. Applies when every office in view has it selected. | Property lists and Boards | Display only. |
| Exclude Invoice from Subject | Invoice email subjects omit the invoice number ("Invoice from Company – Month Year"). | Invoice emails | Emails sent afterward. |
| Use Daily Amount on Reservation Board | The Boards show each property's daily rate (/D) instead of its monthly rate (/M). | Boards | Display only. |

<!-- Screenshot: An office's settings. -->
