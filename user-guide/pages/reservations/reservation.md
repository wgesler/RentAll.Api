# Reservation

The main reservation form, in three sections: **Reservation**, **Billing and Fees**, and the panels below them.

## Reservation section

- **Required:** property, tenant name, contact, reservation type, status, notice, arrival date, departure date, check-in time and check-out time.
- Check-in defaults to **4 PM** and check-out to **11 AM**. Notice defaults to **30 Days**.
- **Notice** choices: 30 Days, 15 Days, 14 Days, 60 Days, or Firm End Date.
- **Arrival date** can't be changed once the reservation has started (today is on or after arrival), unless the reservation is still **Pre-Booking**. RentAll asks you to confirm if you need to override it.
- The departure date must be after the arrival date.
- **+ Add Contact** adds more people responsible for the reservation.
- **Allow Extensions:** prints on the lease as extensions "Yes" when ticked, or "Based on Availability" when not.
- **Billed to Employer** (Corporate only): the lease lists the company as the responsible party and shows the tenant's name separately.

## Billing and Fees

- **Billing Type:** Monthly, Daily or Nightly. Nightly stays don't count the departure day.
- **Billing Method:** Invoice, ACH Debit, Realtime, or Credit Card (the card type and its surcharge are decided when the card is charged).
- **Billing Rate**, **Currency** and **Client Prorate Month** (whether a partial month is billed in the First Month or the Second Month).
- **Billing Start** can't be before arrival and **Billing End** can't be after departure. They default to the arrival and departure dates.
- **Deposit Type:** Deposit, CLR or SDW, and the deposit amount.
- **Fees:** property protection, departure (required), administrative, application and taxes.
- **Pets:** when ticked, enter pet fee, pet security deposit, number of pets and a description.
- **Maid Service:** when ticked, enter the maid fee, frequency and start date. These drive the Dashboard's Maid Service tab.
- **Collapse Charges on Invoice:** prints all charges as one rent line on the invoice.
- **Invoice Method:** what happens to new invoices: Create, Download, Email or Print.

## Owner payout

**Override Owner Payout** lets this reservation use its own management fee instead of the property's: **Flat Rate**, **Percentage** (Revenue Split Owner % and Office %), or **Minimum**.

## Referral fee

Only for properties with a **Direct** or **Third Party** lease type. Choose the method (Net Invoice, Separate Invoice or Bill) and a percentage or flat rate.

## Panels

- **Tenant Incidentals:** extra charges to the tenant. **Send Payment Email** sends a payment link, and **Charge Card on File** or **ACH Debit** collects payment directly (for offices using card payments).
- **Lease Agreement:** upload the signed lease.
- **Payment History:** the rate history for the stay. **Initialize Payment History** creates the first period from the billing start, billing end and billing rate. Add a row when the rate changes.
- **Add Extra Fee:** a recurring or one-time charge with its cost code, frequency, start and end dates, and whether the tenant pays.

> **Screenshot to add:** The Reservation tab, top section, and the Billing and Fees section.
