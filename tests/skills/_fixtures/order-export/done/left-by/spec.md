# Spec: CSV export of the order list

Feature: `FEATURE-ID`

## Goal

Shop staff can download the order list as a CSV file, so that they no longer copy it into a spreadsheet by hand.

## Glossary

| Term | Kind | Meaning |
|---|---|---|
| Order | entity | A customer's purchase. Has a numeric ID and a total in cents. |

## Requirements

### REQ-001 – Export the order list

- Priority: must
- Status: active
- Rationale: Copying by hand takes time and causes mistakes.

The order list can be exported as CSV text.

Acceptance criteria:

- **AC-001.1** Given a list of two orders, when it is exported, then the CSV has the header `id,total` and one line per order, in the order of the list.
- **AC-001.2** Given an empty list, when it is exported, then the CSV has only the header line.

### REQ-002 – Open the export in the spreadsheet program

- Priority: should
- Status: active
- Rationale: Staff go on working with the list in the spreadsheet program.

The exported file opens in the spreadsheet program without an import dialog.

Acceptance criteria:

- **AC-002.1** The exported file opens with one column per field. (manual) Reason: needs the desktop program of the staff.

### REQ-003 – Name the export file after the day

- Priority: should
- Status: active
- Rationale: Staff keep the files of several days in one folder.

The export proposes a file name with the day of the export.

Acceptance criteria:

- **AC-003.1** Given the day 2026-11-30, when the file name is asked for, then it is `orders-2026-11-30.csv`.

## Edge cases

- The order list is empty → AC-001.2

## Security considerations

None identified. The export holds only numeric IDs and totals that the same staff already see in the order list.

## Out of scope

- Export of other lists

## Assumptions

- **A-001** The spreadsheet program of the staff reads UTF-8 CSV files. (confirmed)

## Open questions

None.

## Decisions

- **Q-001** (REQ-001) Which columns does the export have? → `id` and `total`. (Jane Doe, 2026-11-30)
