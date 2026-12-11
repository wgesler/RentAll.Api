---
roles: [Accounting, AccountingAdmin, OfficeAdmin, Admin]
features: [Accounting]
---

# Record Deposits and Transfer Funds

**Purpose:** record bank deposits of collected payments and allocate deposited funds to owner, security deposit, and business accounts.

## Steps

1. Make the deposit at your bank.
2. **Accounting → Bank → Undeposited Funds:** select the payments in that bank deposit and choose **Make Deposit**; select the escrow account and date.
3. Make the transfers at your bank.
4. **Untransferred Funds:** select the deposits and choose **Make Transfer**. RentAll allocates each deposit to owner escrow, security deposit, SDW escrow, and business.
5. **Transfer Reports:** confirm **Out of Balance** is zero.

## Consequences

Undeposited Funds and Untransferred Funds return to zero for the items processed; escrow and destination accounts reflect the allocation. RentAll records these movements; it does not perform them.

## Common mistakes

- Combining payments in RentAll that were deposited separately at the bank, which complicates reconciliation.
- Ignoring an out-of-balance amount.
