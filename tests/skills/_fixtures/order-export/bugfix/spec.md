# Spec: The order export drops the last order

Feature: `FEATURE-ID`

## Goal

The CSV export contains every order of the list, so that staff can rely on it.

## Glossary

None.

## Requirements

### REQ-001 – Export every order

- Priority: must
- Status: active
- Rationale: A missing order makes the export useless.

The export contains every order of the list.

Acceptance criteria:

- **AC-001.1** Given a list with at least one order, for example the list of the reproduction in diagnosis.md, when it is exported, then the CSV has one line for each order.

## Edge cases

- A list with exactly one order, which is also the last one → AC-001.1

## Security considerations

None identified. The fix changes which orders are written, not who can see them (diagnosis.md, "Affected code").

## Out of scope

- New columns

## Assumptions

None.

## Open questions

None.

## Decisions

None.
