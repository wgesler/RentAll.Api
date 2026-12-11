---
roles: [SuperAdmin, Admin]
---

# Logs

Logs are technical records used to diagnose and resolve problems. They are available to super administrators and administrators. Each log provides **Refresh** and **Delete All**.

- [Application Log](logs/application-log.md): application errors and diagnostics.
- [Accounting Log](logs/accounting-log.md): accounting process events.
- [Accounting Error](logs/accounting-error.md): errors creating journal entries.
- [Database Error](logs/database-error.md): database errors.
- [General Error](logs/general-error.md): the earlier error log.
- **Property Uploads:** each property received through the external API, with its event, status, and message.
- **Health:** checks accounting documents for problems (issue, document, related record, office, amount, date, posting status, and detail). **Check** identifies issues and **Fix** repairs them, individually or with **Check All** and **Fix All**. **Download Transactions** exports the results. Health repairs address historical data; current transactions are recorded correctly when saved.

<!-- Screenshot: The Logs area. -->
