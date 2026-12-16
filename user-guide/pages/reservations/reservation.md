# Reservation

The Reservation tab is the primary workspace for establishing and maintaining the terms of a rental stay. Information entered here determines the operational schedule, contractual documents, billing calculations, applicable fees, and financial allocation. Review all details before generating lease documents or invoices.

## Reservation section

Occupancy dates determine when the property is reserved and drive arrival and departure activity. The tenant, contact, and company may be different parties: the **tenant** (occupant) is the person staying at the property, while the **contact** or **company** may carry the contractual or financial obligations.

- **Required:** property, tenant name, contact, reservation type, status, notice, arrival date, departure date, check-in time, and check-out time.
- **Tenant Name(s)** is the full list of everyone staying, up to 200 characters. RentAll fills it with the names of the selected contacts, separated by commas, and you can edit it.
- Check-in defaults to **4 PM**, check-out to **11 AM**, and notice to **30 Days**. Notice options are 30 Days, 15 Days, 14 Days, 60 Days, and Firm End Date.
- The departure date must be after the arrival date.
- Once a reservation has started (today is on or after the arrival date), the **arrival date** is locked unless the reservation is still **Pre-Booking**. RentAll requests confirmation to override it.
- **+ Add Contact** adds further responsible parties.
- **Allow Extensions:** when selected, the lease states that extensions are permitted; otherwise it states they are "Based on Availability."
- **Billed to Employer** (Corporate reservations): the lease identifies the company as the responsible party.

## Billing and Fees

Billing settings establish how rental charges are calculated and how invoices are generated. Occupancy dates and billing dates serve different purposes: occupancy dates represent the physical stay, while **Billing Start** and **Billing End** establish the period for which rent is charged. Billing Start cannot precede arrival and Billing End cannot follow departure; both default to the occupancy dates.

### Billing Type

The billing type sets how rent is charged:

- **Monthly:** rent is charged at the monthly rate.
- **Daily:** rent is charged at the daily rate for each day.
- **Nightly:** rent is charged at the nightly rate for each night, excluding the departure day.

### Prorate

The prorate setting (**Client Prorate Month**) is separate from the billing type. It determines where a partial month falls when rent is charged monthly; a partial month is prorated at the **monthly rate ÷ 30** per day.

- **First Month:** the arrival month is billed from arrival to month end, then full months follow from the first of each month.
- **Second Month:** the first 30 days from arrival are billed as one period; the following partial month is prorated, and full months follow.

### Billing Method

The billing method identifies how payment is expected to be collected: **Invoice**, **ACH Debit**, **Realtime**, or **Credit Card** (the card type, and its surcharge, are determined when the card is charged). The billing method does not indicate that payment has been received.

### Deposit Type

| Deposit Type | Meaning | Treatment |
|--------------|---------|-----------|
| Deposit | A refundable security deposit in the amount entered. | Collected and held as a liability, tracked in [Security Deposits](../accounting/bank/securityDeposits.md), and returned by the office's refund deadline after departure. |
| CLR | **Corporate Letter of Responsibility.** No cash deposit is collected; the company accepts responsibility in writing. | The lease shows a deposit of $0.00 and includes the Corporate Letter of Responsibility. |
| SDW | **Security Deposit Waiver.** A monthly charge in place of a deposit. | The lease shows the amount per month, included with monthly rent. It is not tracked as a refundable deposit. |

### Fees

Property protection, departure (required), administrative, application, and taxes. When **Pets** is selected, enter the pet fee, pet security deposit, number of pets, and description. When **Maid Service** is selected, enter the maid fee, frequency, and start date; these drive the Dashboard's [Maid Service](../dashboard/maid-service.md) tab.

- **Collapse Charges on Invoice:** prints all charges as a single rent line on the invoice.
- **Invoice Method:** what RentAll does with new invoices: Create, Download, Email, or Print.

## Owner compensation

Owner compensation is normally determined by the property's management agreement (see [Property](../properties/property.md)). **Override Owner Payout** lets authorized users establish a reservation-specific arrangement when the standard agreement does not apply:

- **Flat Rate:** the owner receives a fixed monthly amount, prorated for partial months.
- **Percentage:** the owner receives the **Revenue Split (Owner) %** of the rent; the office retains the **Revenue Split (Office) %**.
- **Minimum:** the owner receives the greater of the percentage share and the prorated minimum amount.

The selected arrangement determines the owner proceeds and management compensation recorded for the reservation's invoices.

## Referral fee

Referral fees are available for **Direct** and **Third Party** properties. The fee is a rebate to the client company, calculated as a percentage of rent or a flat rate. The **Referral Method** determines how it is recorded:

- **Net Invoice:** a credit line on the company's invoice reduces the amount due.
- **Separate Invoice:** the referral credit is issued on its own invoice.
- **Bill:** a bill payable to the company is created. If the company does not yet exist as a vendor, RentAll creates the vendor record from the company.

## Tenant Incidentals

Tenant Incidentals record and collect additional charges for which the tenant is responsible outside the standard rental billing, such as damages or added services. **Send Payment Email** sends the tenant a secure payment link; **Charge Card on File** and **ACH Debit** collect payment through the office's payment integration.

## Payment History

Payment History is the **rental rate schedule** for the stay, not a record of payments received. Each row establishes the effective rate for a billing period. When the rate changes during a reservation, add a period so the previous rate is preserved for earlier dates and the new rate applies from its effective date. **Initialize Payment History** creates the first period from the reservation's billing dates and billing rate.

## Extra Fees

**Add Extra Fee** establishes an additional charge with a cost code, frequency, effective date range, and whether the tenant pays. Extra fees support one-time or recurring charges beyond the standard rate and fees.

## Lease Agreement

Upload the signed lease to the reservation here. See [Lease](lease.md).

Related: [Create a Corporate Reservation](../workflows/corporate-reservation.md), [Extend a Reservation](../workflows/extend-reservation.md), and [Change the Rental Rate During a Stay](../workflows/change-rental-rate.md).

<!-- Screenshot: The Reservation tab, Reservation and Billing and Fees sections, with demonstration data. -->
