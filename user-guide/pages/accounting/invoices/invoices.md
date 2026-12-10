# Invoices

Every invoice for the selected office.

**Columns:** Reservation, Property, Recipient, Invoice, Period, Invoice Date, Due Date, Created, Total, Paid, Due and Apply. Tick **ShowPaid** to include fully paid invoices, **ShowUSD** for USD amounts, and **InActive** for inactive invoices.

## Opening an invoice

An invoice has its number, invoice date, due date, accounting period, start and end dates, and its lines (date, cost center, type, description, quantity, term, rate, amount, tenant charge). **Get Charges** fills the lines from the reservation's billing for the period. **View** shows the printable invoice, which you can **Print**, **Email** or save as a **Document**.

## Buttons

- **Apply Payment:** record a payment you received (check, ACH, wire and so on) against the checked invoices.
- **Process Payment:** shown when checked invoices are paid by **credit card or ACH debit** (they carry a CC or ACH badge). RentAll charges the **card on file** (the surcharge is added) or **debits the bank on file** for each invoice with a balance due. Invoices are grouped into one charge per payer according to the payer's **Charge Grouping** (on the contact). A summary shows each charge's result.
- **Export:** exports the checked invoices as an IIF file for QuickBooks.
- **Download:** downloads the checked invoices.
- **Add:** creates an invoice by hand.

> **Screenshot to add:** The invoice list with a few invoices checked and the Apply Payment and Process Payment buttons.
