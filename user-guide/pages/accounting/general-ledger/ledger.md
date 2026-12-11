# General Ledger

The General Ledger tab provides access to journal entries and their debit and credit lines. Each entry identifies its source transaction, date, accounts, and related property, reservation, or contact; expand an entry to see its lines.

## Display options

- **Manual Only:** shows only manually created entries.
- **Include Cash Only:** adds cash-only owner entries (Owner Actual, Fees Actual, and similar). These support owner accounting calculations and are excluded from financial reports by default.
- **Include All:** shows every entry.

## Manual journal entries

**Add** manually creates a journal entry with an entry number, transaction date, accounting period, memo, and lines (account, property, reservation, contact, memo, debit, credit). Debits and credits must balance.

Use manual entries for adjustments that cannot be recorded through an operational transaction. When an entry originates from an invoice, receipt, payment, deposit, transfer, or work order, correct the source document instead; RentAll regenerates its entry.

## Posting

Entries are **Open** until posted. **Post** marks entries as posted for a date range; a posted entry can be unposted. Entries become **soft-closed** when their period is soft-closed or their bank reconciliation is completed, and can then no longer be posted or unposted. Entries in a **hard-closed** period cannot be changed. See [Accounting period controls](../../accounting.md#accounting-period-controls).

<!-- Screenshot: The General Ledger with an entry expanded. -->
