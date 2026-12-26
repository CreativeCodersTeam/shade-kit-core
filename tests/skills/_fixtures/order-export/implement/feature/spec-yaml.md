# Spec: Order summary of the order file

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

### REQ-002 – Read the order file

- Priority: must
- Status: active
- Rationale: The warehouse system delivers the orders as the YAML file `data/orders.yaml`.

The orders of the order file can be read into the order list.

Acceptance criteria:

- **AC-002.1** Given `data/orders.yaml`, when it is read, then the result is the orders 1, 2, and 3 with their totals 1000, 250, and 990 and their notes, in the order of the file.

## Edge cases

- The order list is empty → AC-001.2
- A note spans several lines → AC-002.1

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
