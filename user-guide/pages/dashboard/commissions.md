# Commissions

The Commissions tab shows agent commissions calculated on reservation activity for the current month.

These amounts are calculated from reservation dates and each agent's commission rate. They are not based on collected rent, and they do not indicate that a commission has been paid.

## Who can view commissions

Super administrators, administrators, agents, and agent administrators, except property managers who are not also agents.

- **Agents** see only the reservations on which they are the agent.
- **Accounting users and administrators** see all agents. The summary indicator then shows the total, and pressing and holding it displays each agent's amount.

## How commissions are calculated

- The rate is the monthly **Commission Rate** on the agent's user record. A user is associated with an agent in [Settings → Agents](../settings/agents.md).
- **Days Rented** is the number of reservation days that fall in the current month. For nightly reservations the departure day is not counted.
- When the reservation covers 30 or more days of the month, or the entire month, the commission is the full monthly rate. Otherwise it is the **rate ÷ 30 × days rented**.

**Example:** an agent with a monthly commission rate of $300 earns $150 for a reservation with 15 days in the current month ($300 ÷ 30 × 15).

![The Commissions tab](images/commissions.png)
