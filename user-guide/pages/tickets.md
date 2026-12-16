---
features: [Ticketing]
featureExemptRoles: [Admin, ITAdmin]
---

# Tickets

The Tickets module provides a structured process for managing tenant requests, property issues, operational tasks, and other activities that require follow-up. A ticket establishes accountability by identifying the affected property, associated reservation, responsible staff member, current state, and documented progress. Its notes provide a record of communications, actions, and state changes through resolution.

The list identifies each ticket's property, reservation, dates, state, assignee, agent, and title. **State** and **Assignee** can be changed directly from the list.

## Ticket states

| State | Meaning |
|-------|---------|
| Created | The request has been recorded and needs evaluation or assignment. A Created ticket has no assignee. |
| Assigned | Responsibility has been established. |
| Scheduled | The work has been scheduled. |
| In Progress | Work is under way. |
| In Review | Completed or proposed work requires review. |
| On Hold | Progress is temporarily suspended. |
| Complete | The requested work is done. The ticket remains open. |
| Closed | The ticket has reached its final disposition and moves to the Closed tab. |

Selecting an assignee sets the state to **Assigned**; clearing the assignee returns it to **Created**.

A ticket can be assigned to active company users, and to Facilities, Housekeeping, and Inspector users, with access to its office. Tickets marked **For RentAll** can be assigned only to administrators.

Facilities, Housekeeping, and Inspector users see only **My Tickets** and **Closed**, with just their own tickets: the ones assigned to them, and the ones they opened that haven't been assigned yet. A user who also has an office role, such as Agent, sees every ticket in their offices.

## The ticket

- Office, property, reservation, state, assignee, and title.
- **Checklist:** Need Permission to Enter, Permission Granted, Owner Contacted, Confirmed with Tenant, Followed Up with Owner, and Work Order Completed. The checklist supports consistent handling of property access, owner communication, tenant coordination, and work completion.
- **Notes:** add a note for each development. RentAll also records a note automatically when the assignee, state, property, or reservation changes.
- **Print** produces the ticket (save it first).

## Closing a ticket

When the office has **Use Strict Checkboxes on Permission to Enter** enabled ([Settings → Offices](settings/offices.md)), a ticket linked to a reservation cannot be closed until every checklist item is selected. RentAll displays a message and retains the previous state.

## Receipts and work orders

A ticket documents the request and its resolution. **Receipt** records a related expenditure, and **Work Order** establishes the work performed and who is financially responsible for it. These records serve different purposes and are not interchangeable: closing a ticket does not charge anyone, and a work order is required to charge a tenant or owner. See [Receipts](maintenance/receipts.md) and [Work Orders](maintenance/work-orders.md).

## Tabs

- [My Tickets](tickets/my-tickets.md), [Others](tickets/others.md), and [Closed](tickets/closed.md).
- Administrators also see **RentAll**, **Review**, and **Complete**, which hold tickets raised **For RentAll** (requests to the RentAll support team): new requests, those In Review, and those Complete or Closed. The checklist rule does not apply to them.

A **●** indicator on My Tickets, RentAll, or Review identifies tickets requiring your attention.

<!-- Screenshot: A ticket showing the checklist and notes. -->
