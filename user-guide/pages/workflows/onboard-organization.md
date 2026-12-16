---
roles: [SuperAdmin]
---

# Onboard a New Organization

**Purpose:** set up a new organization so its people can sign in and run their properties, reservations and accounting.

**Prerequisites:** the organization's name, address, phone, email domain and logo; the features it is buying; its bank details, chart of accounts and cost codes, which the organization must supply; and someone with access to RentAll's Azure Key Vault and SendGrid.

## Choose the organization type

Choose the type before you save: some records are created only once, from the type chosen then. Changing the type later doesn't create them.

| Type | Use it for |
|---|---|
| Property Management | An organization that runs its own properties, reservations and accounting. |
| Property Provider | An organization that provides properties. It is set up the same way as Property Management, but its properties are never shown to partners. |
| Partner | An organization that only shares properties with others. Its users see only Boards, Properties, Contacts and Settings. |

The **Partner** type and the **Partner Integration** feature are different things. The type describes what the organization is. The feature lets any organization share properties with others.

## What RentAll creates automatically

Saving a new organization creates:

| Created | Details |
|---|---|
| Organization code | The next G- number. |
| Main Program feature | Turned on. Every other feature is off. |
| Main office | Named for the organization's city, or **Main** when there is no city. It copies the address, phone, fax, website and logo. All its fees and defaults are zero or blank. |
| Default administrator | One user, **admin@** followed by the organization's **Domain**, with access to the main office. Its role is Admin, or PartnerAdmin for a Partner organization. |
| Vendor contact | **Partner type only:** one vendor for the organization itself, in its own contacts. See [Partner vendor contacts](#partner-vendor-contacts). |
| Code numbering | Contacts, properties, reservations and other records each start at 1. |
| Reservation statuses | All turned on. |

These aren't created, but RentAll's standard version is used until the organization has its own: [pricing](../pricing.md), [reservation colors](../settings/colors.md), branding, letters and email text, lease and owner agreement language, the check layout, and the payment page.

### What is not created

Enter these by hand:

- Chart of accounts and [cost codes](../settings/cost-codes.md), for every office, from the lists the organization gives you
- The accounting office, bank accounts and bank cards
- Every user other than the default administrator
- Any other office
- Agents, regions, areas, buildings, trackers, terminology and state forms
- The SendGrid Template IDs for payment emails
- Partner sharing, and vendor contacts for other organizations
- The organization's keys in Azure Key Vault

## Steps

### 1. Create the organization

1. Open **Organizations** and select **Add**.
2. Select the **Organization Type**.
3. Enter the **Name**, address and **Phone**. For an address outside the United States, select **Is International** first.
4. Enter the **Display Name** (up to 25 characters), the short name used where space is limited.
5. Enter the **Domain**, such as `example.com`, without `www` or `@`. The administrator's sign-in is made from it once. Changing the domain later doesn't change the sign-in.
6. Enter the **Contact Name** and **Contact Email**. A Partner organization's vendor contact uses them.
7. Enter the **Suffix Key Name**, a short name using only letters, numbers and hyphens, such as `example`. It connects the organization to its keys in step 3. The **SendGrid Name** is for reference only; RentAll doesn't use it to send email.
8. Enter the **Admin Password** for the organization's administrator: at least 8 characters, with a number and a symbol, and no spaces. Keep it somewhere safe. RentAll doesn't show it again, and the field appears only for a new organization.
9. Add the logo. Select **IsDemo** if this is a demonstration organization.
10. Save. If RentAll can't finish creating the organization, it removes it, so you can correct the problem and save again.

### 2. Turn on its features and set its pricing

1. Open the organization again. The feature switches appear only after it has been created.
2. Turn on each feature it is buying. See [Features & Permissions](../users/features-permissions.md). Anyone already signed in should sign out and back in to see the change.
3. Open [Pricing](../pricing.md), choose the organization, and save its prices and any negotiated discount. Skip this if it pays the default prices.

### 3. Add its keys (outside RentAll)

Add these secrets to RentAll's Azure Key Vault. Replace `suffix` with the organization's **Suffix Key Name**.

| Secret name | Needed for |
|---|---|
| `sendgrid-api-key--suffix` | Sending any email. Without it, the organization's emails fail. |
| `number-acct-code--suffix--office` and `number-token--suffix--office` | Card and ACH payments through Number, one pair for each office |
| `external-property-api-key--suffix` | Receiving properties, owners, contacts and reservations from another system |
| `external-lead-api-key--suffix` | Receiving leads from the organization's website |
| `external-ticket-api-key--suffix` | Receiving tickets from another system |

For the Number secrets, `office` is the office name in lowercase with hyphens for spaces: an office named **Colorado Springs** is `colorado-springs`.

In SendGrid, authorize the organization's domain so that it can send from its own addresses.

### 4. Check the default administrator

Sign in as **admin@** the organization's domain with the **Admin Password** you entered. To change it later, a super administrator can open **Users**, choose the organization, open the **admin@** user, turn on **Change Password** and enter the new one twice. The current password isn't needed.

Use this account for setup, and give the organization's people their own users in step 8. It doesn't appear in the organization's user list. Only super administrators, and the account itself, can see it there. It can be assigned RentAll tickets, but not the organization's own tickets.

**See RentAll as another role:** signed in as **admin@**, select the name in the top right corner to open its profile, change **User Groups** (for example, to only Accounting) and save. RentAll reloads with that role's menus and screens. Every role except Super Admin is listed, even ones the organization's features or number of offices normally leave out. Screens that need a feature the organization doesn't have still don't appear. To switch back, open the profile the same way and select **Admin** again. This works whatever role it has. Its email and active state can't be changed there, so it can't lock itself out.

**See RentAll with other offices:** in the same profile, change **Office Access** to the offices you want, set the **Default Office** if needed, and save. RentAll reloads showing only those offices. Every active office in the organization stays in the list, so you can add any of them back later, whatever role the account has.

### 5. Finish the main office

Open **Settings**, choose the organization at the top, and open [Offices](../settings/offices.md).

1. Change the office's code and name if the city isn't what the organization calls it. Do this before adding files: documents and photographs are stored by office name, and so are the Number keys.
2. With the Inspections/Maintenance feature, enter **Maintenance Email** and **After Hours Phone**. The office can't be saved without them.
3. Enter **Days to Refund Deposit**, the default fees, the utility and maid amounts, and the management defaults.
4. Select the **IRS Method Type**, which decides how owner proceeds are recorded.
5. Save, even if nothing changed. Saving is what publishes the logo for emails and public pages.
6. Add any other offices.

### 6. Set up accounting

Skip this step for a Partner organization. Work in this order, for each office, because each part uses the one before it:

1. **[Chart of Accounts](../settings/chart-of-accounts.md):** add the office's accounts.
2. **[Cost Codes](../settings/cost-codes.md):** add the codes and connect each to its account. Use **Copy** to copy them to other offices.
3. **[Offices](../settings/offices.md):** open the office again and choose the cost code for each standard charge, such as rent, departure fee, pet fee and security deposit.
4. **[Accounting](../settings/accounting.md):** add the accounting office with its bank information, start month, invoice start month, year end and closed periods. Then add its bank accounts and cards, and choose the default accounts. Automatic entries aren't made until the defaults are set.
5. With Payment Integration, complete **Client Billing Methods**: the provider, the **Merchant ID** and the card fees.

### 7. Complete the other settings

- **[Email](../settings/email.md):** review the letters and subjects. With Payment Integration, also add each payment email under **SendGrid Templates** with its **Template ID** from the organization's SendGrid account. Payment links and confirmations can't be sent until these are entered.
- **[Agents](../settings/agents.md)** and **[Regions, Areas & Buildings](../settings/regions-areas-buildings.md)**.
- **[Colors](../settings/colors.md)** and **[Terminology](../settings/terminology.md)**, if it wants its own.
- **[Trackers](../settings/trackers.md)**, with Inspections/Maintenance.
- **[State Forms](../settings/state-forms.md)**, with Owners.
- **DocuSign:** enter the base URI and account ID on each office, and the DocuSign User Id on each user who sends documents.

### 8. Add its people

Follow [Set Up a New User](new-user.md) for each person. Give at least one person the Admin role, with access to every office.

### 9. Set up partner sharing

Only for organizations that share properties.

1. Turn on **Partner Integration** for each organization. A Partner type organization can be chosen by others without it, but needs it to open its own Partners settings.
2. In **Settings → [Partners](../settings/partners.md)**, set both sides. For organization B to see A's properties, A must choose B in **Share My Properties With**, and B must choose A in **Share Properties From**. Nothing is shared until both are set.
3. Add the vendor contacts described below.

Turning Partner Integration off removes all of that organization's sharing, in both directions. Turning it on again doesn't bring the sharing back.

### 10. Check before handing over

1. Sign in as one of the organization's own users and confirm the menu shows the features it bought.
2. Send a test email.
3. Create a test property and reservation, and confirm that the invoice uses the right cost codes.
4. With accounting, confirm that the test invoice made its entries in the General Ledger.
5. With payments, send a payment link to yourself.
6. With partner sharing, confirm that each side sees the other's properties.
7. Remove the test records.

## Partner vendor contacts

| Situation | Is a vendor contact created? |
|---|---|
| A new organization with the **Partner** type | Yes. One vendor for itself, in its own contacts and main office. |
| **Partner Integration** is turned on | No. |
| Two organizations share properties with each other | No. |
| An organization's type is changed to Partner later | No. |

The automatic vendor uses the organization's name, address and phone. Its email is the **Contact Email**, or `admin@` the domain when that is blank. Its display name is the first 10 characters of the organization's name, so check that it reads well.

Add a vendor contact by hand in these two cases:

- **Shared properties:** the contact other organizations see for a shared property is that property's **Vendor**. If a property has no vendor, they see no contact. Create a vendor for the organization itself, and select it on each property it shares.
- **Properties sent from another system:** the organization receiving them needs a vendor contact for the sender. The sender must include that vendor's ID with the properties, owners, contacts and reservations it sends.

## Common mistakes

- Choosing Property Management for an organization that should be a Partner. Its administrator gets the Admin role, and no vendor contact is created.
- Using a domain that another organization already uses. RentAll won't save it, because that administrator's login already exists.
- Leaving **Suffix Key Name** blank, or spelling it differently in Key Vault. Emails fail.
- Renaming an office after files have been added or its Number keys created.
- Expecting cost codes or accounts to be there already. Every office starts with none, and the organization must supply them.
- Setting partner sharing on one side only.
