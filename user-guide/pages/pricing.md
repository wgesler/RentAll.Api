---
roles: [SuperAdmin]
---

# Pricing

**Purpose:** set RentAll's monthly subscription prices and see what each organization pays at those prices. Only super administrators see this page and the **Pricing** menu item. The page isn't included in the User Guide PDF.

Open it from **Pricing** in the menu, below **Billing**.

## What the page shows

- **Feature Prices (monthly):** the monthly price of each feature: Main Program, Ticketing, DocuSign, QuickBooks, Accounting, Leads, Owners, Management, Partner Integration and Leasing.
- **Properties and Offices:** how many properties and offices are included in the subscription, and the monthly price of each one over that.
- **Organizations, Monthly revenue and Annual revenue:** how many organizations are priced, and what they pay together each month and each year.
- **Organizations table:** one column per organization, plus a **Total** column. The rows are:
  - each feature's price, or **—** when the organization doesn't have that feature;
  - **Feature subtotal**;
  - **Active properties** and **Property fees**;
  - **Active offices** and **Office fees**;
  - **Monthly subscription** and **Annual subscription**.

The counts and features are read live each time the page opens:

- **Organizations:** every active organization, except RentAll's own.
- **Features:** the features turned on for the organization under **Organizations**. Every organization pays for the Main Program.
- **Active properties and active offices:** only active ones count. Inactive properties and offices are free.

## How a subscription is worked out

| Part | Amount |
|---|---|
| Features | The prices of the organization's features, including the Main Program |
| Property fees | (Active properties − Included Properties) × Each Additional Property, or nothing when at or under the included number |
| Office fees | (Active offices − Included Offices) × Each Additional Office, or nothing when at or under the included number |
| Monthly subscription | Features + Property fees + Office fees |
| Annual subscription | Monthly subscription × 12 |

**Example:** with 10 properties and 1 office included, $5 for each additional property and $100 for each additional office, an organization with 237 active properties and 6 active offices pays:

- (237 − 10) × $5 = **$1,135** in property fees;
- (6 − 1) × $100 = **$500** in office fees;
- its features on top of that.

## Change the prices

1. Type the new prices or included counts. The table and totals change as you type, so you can try prices before keeping them.
2. Select **Save** to keep the new prices. Leave the page without saving to discard them.

Prices take up to 2 decimals. Included properties and offices take whole numbers.

Changing prices here doesn't change any invoice already created in **Billing**.
