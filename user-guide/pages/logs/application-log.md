# Application Log

The Application Log records errors that are not accounting or database errors, with their level, category, message, and time. Most entries begin with **ApplicationError:** followed by the operation that failed. This is the first log to review when an operation does not complete.

## Slow requests

Every request that takes longer than 3 seconds is recorded as a **Warning** that begins with **[SlowRequest]**, followed by the address, how long it took, and when it started, in UTC. Nothing failed: use these entries to see which part of RentAll was slow at a given time. Requests that prepare large reports or files can appear here normally.

## Failed logins

Every refused login to RentAll is recorded as an **Error** that begins with **Login failed for**, followed by the email, the reason, and the device used:

| Reason | What it means |
|---|---|
| No user has this email | The email is misspelled, or the user doesn't exist. Only the start of the email is shown. |
| The password is wrong | The email is right. Passwords are case-sensitive. |
| The user is not active | **IsActive** is off on the user's record. |
| The email or password was blank | One of the two didn't reach RentAll. |

The password itself is never recorded. If someone can't sign in and there is no entry here, check their **Last Login** in the user audit. If it is current, the login worked and the problem came afterward. If it isn't, their device never reached RentAll.
