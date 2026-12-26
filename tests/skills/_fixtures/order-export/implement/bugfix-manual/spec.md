# Spec: The order print drops the last order

Feature: `FEATURE-ID`

## Goal

The morning print of the order file shows every order, so that the team plans with the whole list.

## Glossary

None.

## Requirements

### REQ-001 – Print every order

- Priority: must
- Status: active
- Rationale: A missing order is not packed in time.

The order print shows one line for each order of the order file.

Acceptance criteria:

- **AC-001.1** Given the order file with the orders 1, 2, and 3, when `python3 scripts/print_orders.py` runs, then it prints the header and one line for each of the three orders; the last line is `3,990`. (manual) Reason: the script reads the live order file and prints to the terminal; the team checks it by hand (diagnosis.md, "Regression test").

## Edge cases

- The order file holds exactly one order, which is also the last one → AC-001.1

## Security considerations

None identified. The fix changes which orders are printed, not who can see them.

## Out of scope

- A test harness for the scripts

## Assumptions

None.

## Open questions

None.

## Decisions

None.
