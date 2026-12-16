# User Roles

User roles establish the responsibilities and permissions assigned to a user. A user may have several roles when their responsibilities span several areas, and receives everything any of those roles allows. Assign roles according to actual responsibilities, and avoid granting unnecessary administrative or financial access.

The table shows which roles can open each area. Within an area, some actions and tabs are further limited, as noted.

| Area | Roles |
|------|-------|
| Dashboard, Boards, Reservations, Properties, Maintenance, Owners, Documents, Contacts | All company users (Owners also requires Owner Admin, Admin, or Office Admin) |
| Leads | Super Admin, Admin, Agent, Agent Admin |
| Accounting, including Owners and Reports | Accounting, Accounting Admin, Office Admin, Admin |
| Accounting: General Ledger | Admin |
| Emails | All company users |
| Tickets | All company users. Facilities, Housekeeping, and Inspector users without an office role see only their own tickets (see [Tickets](../tickets.md)). The RentAll ticket tabs: Admin and IT Admin |
| Users | Super Admin, Admin, Office Admin |
| Settings | Admin, Super Admin, Office Admin, Agent, Agent Admin, Property Manager, Property Manager Admin, Partner Admin (sections vary; see [Settings](../settings.md)) |
| Logs | Super Admin, Admin |
| Organizations, Billing, Pricing, Admin | Super Admin |

## Action-level rules

- **Dashboard Commissions:** Super Admin, Admin, Agent, and Agent Admin (not property managers who are not agents). Accounting users and administrators see all agents.
- **Owner leads** (the Owner tab in Leads): Admin, and Office Admins or Owner Admins who also have a role that opens Leads.
- **Reservation and owner Information tabs:** Admin, Super Admin, and Office Admin.
- **User Guide pages** follow the same rules.
- **Office Admin settings:** every section of Settings except Colors. Offices and Accounting show only their own offices, and Partners is view only.

## All roles

Super Admin, Admin, Office Admin, Accounting, Accounting Admin, Agent, Agent Admin, Property Manager, Property Manager Admin, Partner Admin, Rent Roll Admin, Owner Admin, IT Admin, Facilities, Housekeeping, Inspector, Realtor, Company, Vendor, Tenant, and Owner.

**User Groups** lists only the roles that apply to the organization:

- **Office Admin** appears only when the organization has more than one active office.
- **Owner** and **Owner Admin** need the Owners feature.
- **Facilities, Housekeeping, Inspector, Property Manager Admin, Agent Admin, Realtor, Company, Vendor,** and **Tenant** need the Management feature.
- Partner and Property Provider organizations have only **Admin** and **Partner Admin**. **Partner Admin** doesn't appear for Property Management organizations.
- Only super administrators can assign **Super Admin**.
- The organization's **admin@** account and users with **AbleToChangeRoles** are the exception: in their own profile they always see every role except Super Admin. See [User Management](user-management.md#letting-an-administrator-change-their-own-roles).
