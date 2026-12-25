# Spec: CSV export of the order list

Feature: `FEATURE-ID`

## Goal

Customers download their order list as a file, so that they can work with it in a spreadsheet program.

## Glossary

| Term | Kind | Meaning |
|---|---|---|
| Order | entity | A customer's purchase. Always has an ID, a date (`yyyy-mm-dd`), a total in whole cents, and a free-text note of the customer, which can be empty. |

## Requirements

### REQ-001 – Export the order list

- Priority: must
- Status: active
- Rationale: Customers copy the list by hand today.

A customer can export their order list as CSV text with the columns `id`, `date`, `total`, and `note`, in this order and
separated by commas. Date and total are written as they are stored.

Acceptance criteria:

- **AC-001.1** Given a customer with two orders, when they export the list, then the CSV has a header line and one line per order, oldest first.
- **AC-001.2** Given a customer without orders, when they export the list, then the CSV has only the header line.
- **AC-001.3** Given an order whose note is `two boxes, please` with a line break (`\n`) after the comma, when it is exported, then a CSV reader returns the note unchanged. An empty note is an empty cell.
- **AC-001.4** Given an order whose note starts with `=`, `+`, `-`, or `@`, when it is exported, then the note in the CSV has a `'` in front, as in the invoice export.
- **AC-001.5** Given any order list, when it is exported, then every line has a date in the form `yyyy-mm-dd`.

### REQ-002 – Only own orders

- Priority: must
- Status: active
- Rationale: Orders are personal data.

The export holds only the orders of the customer who asks for it.

Acceptance criteria:

- **AC-002.1** Given orders of two customers, when one of them exports the list, then no order of the other one is in the CSV.

### REQ-003 – Open the export in a spreadsheet program

- Priority: should
- Status: active
- Rationale: Customers go on working with the list there.

The exported file opens in a spreadsheet program without an import dialog.

Acceptance criteria:

- **AC-003.1** The exported file opens without an import dialog and with one column per field. (manual) Reason: needs a desktop program.

## Edge cases

- The customer has no orders → AC-001.2
- The note holds a comma or a line break → AC-001.3
- The note is empty → AC-001.3

## Security considerations

- Orders are personal data → AC-002.1
- A note that starts with `=`, `+`, `-`, or `@` could run as a formula in the spreadsheet program → AC-001.4

## Out of scope

- Export of other lists
- A button on the web page; its developers call the export with the signed-in customer
- Line breaks other than `\n` in a note

## Assumptions

- **A-001** The spreadsheet programs of the customers read UTF-8 CSV files with commas. (confirmed)
- **A-002** Every order in the order list has a date. (confirmed)

## Open questions

None.

## Decisions

- **Q-001** (REQ-001) Which columns does the export have? → `id`, `date`, `total`, and `note`. (Jane Doe, 2026-12-20)
