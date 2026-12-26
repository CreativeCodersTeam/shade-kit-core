# Spec: Order summary by mail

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

### REQ-002 – Mail the summary to the shop manager

- Priority: must
- Status: active
- Rationale: The shop manager reads the summary every morning without opening the shop system.

The summary is sent as a mail to the shop manager through the shop's mail server.

Acceptance criteria:

- **AC-002.1** Given a summary text, when it is mailed, then the shop's mail server `smtp.example.invalid` (port 25) accepts a mail to `manager@example.invalid` with the text as its body.
- **AC-002.2** Given the orders with the IDs 1 and 2, when their number is mailed, then the same mail server accepts a mail with the body `number of orders: 2`.

## Edge cases

- The order list is empty → AC-001.2

## Security considerations

The mail holds only counts and totals; it goes to one fixed address inside the company.

## Out of scope

- Showing the summary on the web page
- Retrying a mail that the server refuses

## Assumptions

- **A-001** Totals are whole numbers of cents. (confirmed)

## Open questions

None.

## Decisions

- **Q-001** (REQ-001) Is the total of the summary shown in cents? → Yes, in cents, like the order list. (Jane Doe, 2026-12-18)
