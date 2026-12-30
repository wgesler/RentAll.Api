# Invoices

The Invoices tab is a consolidated view of customer receivables for the selected office. Use it to review outstanding balances, identify invoices requiring payment, distribute invoices, and record or process payments.

The list identifies each invoice's reservation, property, recipient, period, dates, total, paid, and due amounts. Select **ShowPaid** to include fully paid invoices, **ShowUSD** for USD amounts, and **InActive** to review inactive invoices.

## Opening an invoice

- **Invoice Date:** when the invoice is issued. **Due Date:** when payment is expected.
- **Accounting Period:** the reporting period of the invoice.
- **Kind:** what the invoice bills. **Standard** bills the reservation's nights; **Tenant Incidentals** is the tenant's own invoice on a Corporate reservation; **Manual** is for other items and corrections; **Referral** and **Work Order** are set when those invoices are created. New invoices default to Standard. Only Standard invoices count as billing the company's nights, and only Tenant Incidentals invoices count as billing the tenant, on the Pre-Billing and Missing Invoice reports. A Tenant Incidentals invoice is printed, emailed and charged to its own contact, the tenant.
- **Start Date** and **End Date:** the billing period its charges cover.
- **Lines:** date, cost center, type, description, quantity, term, rate, amount, and tenant charge.

**Get Charges** fills the lines from the reservation's billing for the period. **View** produces the printable invoice, which can be printed, emailed, or stored as a document.

## Apply Payment

**Apply Payment** records a payment that has already been received outside RentAll, such as a check or wire transfer. Select the invoices, then enter the payment and how it is allocated. No funds are collected by this action.

## Process Payment

**Process Payment** collects funds through the office's payment integration. It is available when the selected invoices are billed by credit card or ACH debit (marked with a CC or ACH indicator):

- **Credit card** invoices are charged to the payer's default card on file; the card surcharge is added unless the card has **Disable Surcharge**.
- **ACH debit** invoices are debited from the payer's bank account on file.
- Invoices are grouped into one charge per payer according to the payer's **Charge Grouping** ([Contacts → Companies](../../contacts/companies.md)).
- A summary reports the outcome of every charge. Review it before attempting any unsuccessful or uncertain charge again, to avoid charging twice.

Review the selected invoices, payment methods, balances, and surcharges before processing.

## Payment requests and authorizations

These are separate steps:

1. **Sending a payment request:** **Send Payment Email** (on the reservation or contact) sends a secure payment link.
2. **Obtaining a payment method:** through the link, the payer authorizes a card or bank account, which is stored with the payment integration and shown on the contact.
3. **Charging an existing method:** **Process Payment**, **Charge Card on File**, or **ACH Debit**.
4. **Recording a successful payment:** a successful charge is recorded as a payment against the invoices; a payment received any other way is recorded with **Apply Payment**.

Card and ACH processing are available when the office's accounting settings use a payment integration.

## Other actions

- **Export** creates an IIF file of the selected invoices for QuickBooks.
- **Download** downloads the selected invoices.
- **Add** manually creates an invoice.

Related: [Record a Payment Received Outside RentAll](../../workflows/record-outside-payment.md) and [Collect an Electronic Payment](../../workflows/collect-electronic-payment.md).

<!-- Screenshot: The invoice list with invoices selected, showing Apply Payment and Process Payment. -->
