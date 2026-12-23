# Spec: The order export drops the last order

Feature: `FEATURE-ID`

## Goal

The CSV export holds every order of the list.

## Glossary

None.

## Requirements

### REQ-001 – Export every order

- Priority: must
- Status: active
- Rationale: A missing order makes the export useless for accounting.

The export writes one line per order, also for the last one.

Acceptance criteria:

- **AC-001.1** Given two orders, when `export_csv` runs, then the CSV holds the header and both orders; the last order is
  no longer missing.

## Edge cases

- One order in the list: AC-001.1.

## Out of scope

Nothing excluded.

## Security considerations

None identified. The export writes the same data to the same reader as before.

## Assumptions

- **A-001** The shop passes the order list without its last order; this is not proven. (from DQ-1) (risk)

## Open questions

None.

## Decisions

None.
