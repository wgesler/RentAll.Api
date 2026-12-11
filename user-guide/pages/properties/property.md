# Property

The Property tab establishes the primary configuration of a rental accommodation. Other areas use this information to determine availability, evaluate suitability for prospective tenants, prepare reservation documents, coordinate operational activities, and apply financial arrangements.

## Required information

Office, code (when adding), lease type, style (Standard, Corporate, or Vacation), status, property type, unit level, accommodates (at least 1), address, city, state, ZIP code, bedrooms, bathrooms (at least 1), square footage (at least 1), trash pickup day, check-in time, check-out time, and the daily rate, monthly rate, departure fee, maid fee, and pet fee (which may be 0.00). A Property Management property requires **Owner 1**; a Direct or Third Party property requires a **Vendor**.

## Availability

Availability dates define the period during which the property may be offered for rental. Existing reservations and operational restrictions must also be considered when evaluating availability.

- **Avail-From:** the first day the property can be rented. Earlier days appear as **B** (blocked) on the [Boards](../boards.md), and the property appears on the Dashboard's [Online](../dashboard/online.md) tab when this date is in the current or next month.
- **Avail-Until:** the last day it can be rented. Later days appear as **B**, and the property appears on the Dashboard's [Offline](../dashboard/offline.md) tab when this date is in the current or next month.
- **Min-Stay** and **Max-Stay**.

## Rates and fees

Property-level rates and fees (monthly and daily rates, and departure, maid, and pet fees) establish the standard pricing for the accommodation and are proposed on quotes and new reservations. When a rate has been negotiated or additional charges apply, review the reservation's own billing settings.

## Property Agreements (management agreement)

The **Property Agreements** section establishes the property's financial arrangement with its owner or vendor.

- **Management fee:**
  - **Flat Rate:** the owner receives a fixed monthly amount, prorated for partial months at the monthly amount ÷ 30 per day.
  - **Percentage:** the owner receives the **Revenue Split (Owner) %** of rent; the office retains the **Revenue Split (Office) %** as management compensation.
  - **Minimum:** the owner receives the greater of the percentage share and the prorated minimum amount.
  A reservation can override this arrangement with **Override Owner Payout**.
- **Markup:** the percentage added to materials (receipt amounts) on owner work orders when **Apply Markup** is selected.
- **Hourly Labor Cost:** the default labor rate on new work order lines.
- **Working Capital Balance:** an amount retained from owner proceeds as an operating reserve. On the cash owner report, the owner payment is the available balance less the working capital balance.
- **Linen and Towel Fee:** charged to the owner either monthly or annually (select **Monthly**). An annual fee is charged in full in the first year and, from the second year, prorated over 365 days for the days the property is available; when the property goes offline, the unused annual portion is credited back.
- **Payment details:** how the owner is paid (payment type and bank information).
- **Agreement lines:** recurring costs owed to a vendor (for example rent to a landlord), with terms, chart of account, dates, deposit, and one-time, monthly, or daily amounts. These populate the [Rent Roll](../accounting/bills-receipts/rentRoll.md).

How these settings are used in owner accounting is described in [Accounting](../accounting.md#owner-accounting-methods).

## Other information

- **Location:** unit level, building number, mailbox, trash pickup and removal, community address, neighborhood, cross street, view, and coordinates.
- **Size:** bedrooms (with a bed size for each), bathrooms, accommodates, and square footage.
- **Amenities:** pet policies, parking, furnishing, climate control, building features, appliances, laundry, entertainment, internet, outdoor space, and recreation. These are the characteristics searched by **Selection**.

## Access information

Alarm, mail, building, unit master, gate, trash, and storage codes, and the Wi-Fi network and password. The ✨ button next to a code inserts a marker symbol (⭐, ✅, ↩️). Access codes and passwords are sensitive; keep them current and share them only with authorized individuals.

## Calendars

RentAll exchanges reservation calendars with external booking sites in both directions:

- **Add iCal** associates an external calendar feed URL (for example from a listing site) with the property. RentAll reads the feed each time the [Boards](../boards.md) load and displays its bookings; they are not saved as RentAll reservations.
- RentAll also publishes each property's own calendar feed, containing its active reservations, so external sites can subscribe to it. The feed URL is available from the property list.

<!-- Screenshot: The Property tab, availability and Property Agreements sections, with demonstration data. -->
