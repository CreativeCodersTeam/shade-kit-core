# Plan: The order export drops the last order

Feature: `FEATURE-ID`

## Summary

Fix option 1 of [diagnosis.md](diagnosis.md): iterate over the whole list. It removes the cause and is one line.

## Technical context

n/a in bugfix

## Approach

n/a in bugfix

## Affected components

n/a in bugfix

## Design decisions

n/a in bugfix

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_csv` | `tests/test_order_export.py` |

Quality commands:

| Check | Command |
|---|---|
| Build | `python3 -m compileall -q src` |
| Test | `python3 -m unittest discover tests` |
| Lint | `python3 -m compileall -q src tests` |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` |

## Tasks

- [x] **T-001** Regression test: the last order is in the export
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_export_keeps_last_order` → AC-001.1
- [x] **T-002** Iterate over the whole list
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
