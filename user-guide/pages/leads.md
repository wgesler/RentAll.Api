---
roles: [SuperAdmin, Admin, Agent, AgentAdmin]
features: [Leads]
---

# Leads

The Leads module manages prospective business opportunities from initial inquiry through final disposition. It supports rental inquiries, prospective property owners, general inquiries, and potential business partnerships. Lead records let staff maintain communication history, evaluate opportunities, coordinate follow-up, and monitor conversion results.

Leads is available to super administrators, administrators, agents, and agent administrators when the organization has the **Leads** feature.

## Tabs

- [Rental](leads/rental.md): prospective tenants.
- [Owner](leads/owner.md): prospective management relationships (administrators, and office or owner administrators who also have a role that opens Leads).
- [General](leads/general.md): other inquiries.
- [Partner](leads/partner.md): prospective business partners.
- [Reports](leads/reports.md): open and closed lead activity.

A **●** indicator on a tab means at least one lead in that tab has the **New** status in the selected office.

## Lead statuses

Lead status distinguishes opportunities requiring continued attention (open) from those that have been resolved (closed). The labels below appear exactly as shown in RentAll.

| Status | Open or closed | Typical meaning |
|--------|----------------|-----------------|
| New | Open | Received; no contact yet. |
| ReachedOut | Open | Staff has attempted contact. |
| MadeContact | Open | Two-way contact established. |
| Interested | Open | The prospect wants to proceed. |
| NeverHeardBack | Closed | The prospect did not respond. |
| NotInterested | Closed | The prospect declined. |
| Denied | Closed | The organization declined the prospect. |
| ChoseAnotherOption | Closed | The prospect chose another provider or property. |
| BudgetTooLow | Closed | The prospect's budget did not fit available inventory. |
| BookedWithUs | Closed | The lead resulted in business. |
| DifferentOffice | Closed | The lead belongs to another office. |

Status can be changed from the lead's row in the list or on the lead itself. The Reports tab uses the open and closed classification above.

## Common lead information

- First name, last name, email, and phone are required.
- **Email/Phone Consent** and **SMS Consent** record whether the person agreed to be contacted by those methods.
- **IsActive:** clear it to remove the lead from the active list. Select **InActive** on the list to review inactive leads.
- **Notes** are internal and are not shared with the prospect.

<!-- Screenshot: Leads with the Rental tab and a New indicator. -->
