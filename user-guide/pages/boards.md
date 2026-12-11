# Boards

The Boards provide a visual representation of property inventory, reservation activity, and rental availability across a selected date range. Properties are listed vertically and calendar days horizontally, and reservation status colors identify occupancy, upcoming arrivals and departures, availability restrictions, and open dates.

The Boards are particularly useful when evaluating a prospective tenant's requirements, preparing quotes, reviewing reservation extensions, and coordinating property turnover.

## Using the Boards

- Select an **Office**, **Start Date**, and **End Date**.
- **Selection** filters the properties shown by bedrooms, rent, location, amenities, and other criteria. Your selection is saved and applied each time you open the Boards; the same selection also applies to the property list.
- **Create a Quote** builds a quote from the properties you select.
- Select a property code to open the property, or a reservation to open the reservation.
- Each property row includes a **status** drop-down, so property status (Vacant, Cleaned, Inspected, Ready, Occupied, Maintenance, Offline) can be updated directly from the Boards.

The columns at the left identify the property code, address, rent, bedrooms and bathrooms (**B/B**), and status (**ST**).

When evaluating a property for a prospective reservation, review the entire requested occupancy period rather than relying on the property's current status. A vacant property may have a future reservation, and an occupied property may become available during the requested period.

## External calendars

When a property has external calendar feeds (see [Property](properties/property.md)), RentAll reads them each time the Boards load and displays their bookings alongside RentAll reservations. External bookings are displayed only; they are not saved as reservations.

## Reservation Status and Availability Indicators

Each day is colored according to the reservation on that day. Colors are configured by each organization in [Settings → Colors](settings/colors.md), one per reservation status, so your colors may differ from other organizations'.

- **Arrival and departure days** use the **Arrival/Departure** color. A departure day for a reservation with pets is shown in brown, to highlight the additional cleaning required.
- **Checked-In** reservations use the Checked-In color, or a notice color when the reservation has a 14-, 15-, 30-, or 60-day notice period configured with its own color.
- **All other days** use the color of the reservation's status.
- **B** (in the Offline color) marks a blocked day: before the property's **Avail-From** date or after its **Avail-Until** date.

Text is displayed in black or white, whichever is more legible on the background color.

<!-- Screenshot: The Boards for one month, with a legend of a demonstration color configuration, showing an arrival, a checked-in stay, and a blocked day. -->
