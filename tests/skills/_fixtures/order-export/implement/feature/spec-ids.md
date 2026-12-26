# Spec: Order summary

Feature: `FEATURE-ID`

## Goal

Shop staff see how many orders a list holds and what they add up to, so that they no longer count by hand.

## Glossary

| Term | Kind | Meaning |
|---|---|---|
| Order | entity | A customer's purchase. Has a numeric ID and a total in cents. |
| Summary | value | One line of text with the number of orders and the sum of their totals. |

## Requirements

### REQ-001 – Summarise the order list

- Priority: must
- Status: active
- Rationale: Counting by hand takes time and causes mistakes.

A function returns the summary of an order list.

Acceptance criteria:

- **AC-001.1** Given the orders with the totals 1000 and 250, when the summary is made, then it is the text `orders: 2, total: 1250`.
- **AC-001.2** Given an empty list, when the summary is made, then it is the text `orders: 0, total: 0`.

### REQ-002 – Document the summary

- Priority: should
- Status: active
- Rationale: Other developers find the function.

The README describes the summary function.

Acceptance criteria:

- **AC-002.1** The README has a section "Order summary" that names `export_summary` and its file. (manual) Reason: whether the text is clear needs a human reader.

### REQ-003 – List the order IDs

- Priority: could
- Status: active
- Rationale: Staff paste the IDs into the shipping form.

A function returns the IDs of an order list.

Acceptance criteria:

- **AC-003.1** Given the orders with the IDs 1 and 2, when the IDs are exported, then they are the text `1,2`.

## Edge cases

- The order list is empty → AC-001.2

## Security considerations

None identified. The summary shows only counts and totals that the same staff already see in the order list.

## Out of scope

- Showing the summary on the web page

## Assumptions

- **A-001** Totals are whole numbers of cents. (confirmed)

## Open questions

None.

## Decisions

- **Q-001** (REQ-001) Is the total of the summary shown in cents? → Yes, in cents, like the order list. (Jane Doe, 2026-12-18)
