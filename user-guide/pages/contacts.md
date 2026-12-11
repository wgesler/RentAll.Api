# Contacts

The Contacts module maintains the individuals and organizations involved in rental operations and property management. Contacts establish the relationships used throughout RentAll for reservations, billing, vendor obligations, owner management, communications, and payment processing. Accurate contact records prevent duplicates and ensure that transactions are associated with the correct parties.

Contacts are organized in four tabs: [Tenants](contacts/tenants.md), [Companies](contacts/companies.md), [Owners](contacts/owners.md), and [Vendors](contacts/vendors.md). The list shows each contact's code, reference number, company, name, phone, email, and (for owners) properties. Select **InActive** to review inactive contacts; **Add** creates a contact.

## Common contact information

- **Default Office** and **Office Access** (the offices that can use the contact).
- Name, preferred name, phone and extension, email, accounting email, address, and notes. Select **Is International** for an address outside the United States.
- **AddAsUser** gives the contact a RentAll sign-in (for example an owner or vendor); a valid phone number is then required. See [Special User Types](users/special-user-types.md).

## Payment methods

When the office uses a payment integration, a contact can have authorized payment methods for collecting charges:

- **Send Payment Email** sends a secure link through which the contact authorizes a card or bank account, or pays.
- Payment methods authorized through the integration are held by the integration; RentAll keeps a reference to them. Account and card numbers that RentAll does store are encrypted.
- **Make Default** selects which method is charged by **Process Payment**, **Charge Card on File**, and **ACH Debit**.
- **Disable Surcharge** on a card prevents the card surcharge from being added.

Authorizing a payment method, storing it, and collecting a payment are separate steps; authorization alone does not collect funds.

<!-- Screenshot: A contact's payment methods section, with demonstration data. -->
