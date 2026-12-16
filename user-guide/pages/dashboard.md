# Dashboard

The Dashboard is the central operational workspace for managing upcoming reservations, property availability, service assignments, and other time-sensitive activities. It consolidates current and upcoming responsibilities so staff can identify priorities, coordinate property preparation, and monitor activities that require attention.

The Dashboard displays activity for the **current calendar month and the following calendar month**. For example, on August 11 it covers August 1 through September 30.

## Operational Summary

The summary indicators at the top provide an immediate overview of upcoming arrivals, departures, availability changes, occupancy, maintenance requirements, and commissions. Use them to identify priorities before reviewing the detailed tabs.

- **Office:** limits the Dashboard to one office or **All Offices**. This selection applies only to the Dashboard and does not change your working office elsewhere in RentAll.
- **Arrive/Depart Today** and **Tomorrow:** the number of reservations arriving or departing on that day.
- **On/Offline Today** and **Tomorrow:** the number of properties whose availability begins (Avail-From) or ends (Avail-Until) on that day.
- **Properties:** the number of properties currently **Occupied** and **Vacant**, as defined on those tabs.
- **Maintenance:** the number of preventive maintenance items that are **Red** (overdue) and **Yellow** (due within one month).
- **Commissions:** your commission for the current month. Press and hold the amount to display it. Accounting users and administrators see the total for all agents, and holding the amount displays each agent's share.

## Tabs

| Tab | Purpose |
|-----|---------|
| [Arrivals](dashboard/arrivals.md) | Reservations arriving in the current or next month. |
| [Departures](dashboard/departures.md) | Reservations departing in the current or next month. |
| [Online](dashboard/online.md) | Properties whose availability begins in the current or next month. |
| [Offline](dashboard/offline.md) | Properties with the Offline status, or whose availability ends in the current or next month. |
| [Occupied](dashboard/occupied.md) | Properties with the Occupied status. |
| [Vacant](dashboard/vacant.md) | Properties that are unoccupied, by stage of preparation. |
| [Maintenance](dashboard/maintenance.md) | Preventive maintenance that is overdue or due soon. |
| [Maid Service](dashboard/maid-service.md) | Recurring housekeeping visits scheduled on reservations. |
| [Schedules](dashboard/schedules.md) | All cleaning, carpet cleaning, and inspection assignments by service date. |
| [Commissions](dashboard/commissions.md) | Agent commissions for the current month. |

### Availability by user

- **Online, Offline, Occupied, and Vacant** require your organization's **Inspections/Maintenance** feature.
- **Maintenance, Maid Service, and Schedules** also require Inspections/Maintenance and are not shown to agents who are not also property managers.
- **Commissions** is available to super administrators, administrators, agents, and agent administrators, except property managers who are not also agents.

## Service assignments

Service assignments connect reservation and property events with the staff responsible for preparing and inspecting properties.

Beneath each arrival, departure, online, and offline record are its cleaning, carpet cleaning, and inspection. Select the service provider and enter the scheduled service date directly on the record. The available providers are the users in the property's office who have the corresponding user type (housekeeping, carpet cleaning, or inspector).

These assignments appear on the [Schedules](dashboard/schedules.md) tab and on the assigned user's own Dashboard, providing a coordinated view of operational responsibilities.

## Trackers

Trackers are configurable operational checkpoints that let an organization monitor completion of its internal procedures, such as preparing keys, sending arrival instructions, confirming property readiness, or completing departure procedures.

Each organization establishes its own trackers in [Settings → Trackers](settings/trackers.md); they appear as additional checkbox or drop-down columns on Arrivals, Departures, Online, and Offline. Each record also offers options to complete or clear all of its trackers at once. This lets RentAll accommodate different operational procedures without changes to the application.

## Calendar

Selecting a day or an event on the Dashboard calendar opens the corresponding tab and highlights the related record.

## Specialized Dashboards

RentAll provides specialized Dashboard views based on the responsibilities of the signed-in user:

- **Housekeeping personnel, carpet cleaners, and inspectors** see only the services assigned to them, without navigating the full application.
- **Owners** see a dedicated view of their properties, current reservations, and past reservations.

![The Dashboard with the operational summary and calendar](images/dashboard.png)
