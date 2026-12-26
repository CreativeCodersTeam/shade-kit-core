# Plan: The order export drops the last order

Feature: `FEATURE-ID`

## Summary

Fix option 1 of [diagnosis.md](diagnosis.md): iterate over the whole list. It removes the cause and is one line.

## Technical context

n/a in bugfix

## Code-base analysis

n/a in bugfix

## Approach

n/a in bugfix

## Affected components

n/a in bugfix

## Design decisions

### D-001 – Iterate over the whole list

- Context: [diagnosis.md](diagnosis.md) names two fix options.
- Decision: Option 1, iterate over `orders`.
- Rejected alternatives:
  - Append an empty order in the caller – hides the cause.
- Consequences: A caller that still appends a total line would see it in the export.
- Decided by: Jane Doe, 2026-12-19

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_csv` | `tests/test_order_export.py` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:12` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:10` | 2026-12-19: 1 passed |
| Lint | `python3 -m compileall -q src tests` | `README.md:11` | 2026-12-19: passed |
| Coverage | `n/a: the team measures no coverage for this one-line fix` | – | – |

## Tasks

- [x] **T-001** Regression test: the last order is in the export
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_export_keeps_last_order` → AC-001.1 (in `tests/test_order_export.py`, from "Regression test" of diagnosis.md)
- [ ] **T-002** Iterate over the whole list
  - Requirements: REQ-001
  - Depends on: T-001
  - Proving tests: `test_export_keeps_last_order` → AC-001.1

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_export_keeps_last_order` | T-001, T-002 | no |

## Migration and rollout

n/a in bugfix

## Risks

None.

## Deviations

- None.
