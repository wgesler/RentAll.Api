# User Management

User Management establishes a user's identity, access scope, roles, preferences, and integration settings.

## Setting up a user

1. Select the user's **Organization** and the offices they may work in (**Office Access**).
2. Select their **Default Office**.
3. Enter **First Name**, **Last Name**, **Email** (their sign-in), and **Phone**.
4. Assign the **User Groups** (roles) required for their responsibilities.
5. For owners and similar users, select the **Properties** they may see.
6. Enter the **Commission Rate** for agents, and the **DocuSign User Id** for users who send documents for signature (when the organization has DocuSign).
7. Select the **Startup Page** and **Default Page Size**.
8. Set the initial **Password**, save, and confirm that the resulting access is appropriate.

A profile picture can be added with **Choose Image** and removed with **Delete Image**. To change a password later, select **Change Password** and enter the current password and the new password twice.

When access is no longer required, clear **IsActive**. Deactivating keeps the user's history associated with their records, while preventing them from signing in.

The user audit shows each user's sign-in status, last sign-in, last activity, and last sign-out.

## Letting an administrator change their own roles

**AbleToChangeRoles**, next to **IsActive**, appears on the record of a user with the **Admin** role. It is off by default, and only a super administrator can change it. Other users see it but can't change it.

A user who has it can open their own profile (select the name in the top right corner), change **User Groups** and **Office Access**, and save. RentAll reloads with those roles and offices. Every role except Super Admin and every active office stays listed, whatever role they have switched to, so they can always switch back. They can't deactivate their own user.

- It takes effect right away. If the user's profile is already open, they close it and open it again. Nobody needs to sign out.
- The checkbox stays visible while it is on, even after the user switches to a role other than Admin. Removing someone's Admin role doesn't turn it off, so clear it too if they shouldn't be able to switch back.
- The organization's **admin@** account can always do this, so its record doesn't show the checkbox.

Related: [Set Up a New User](../workflows/new-user.md).

![A new user on the Employees tab](images/new-user.png)

![An employee's user record](images/employee.png)
