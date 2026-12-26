# Plan: The order print drops the last order

Feature: `FEATURE-ID`

## Summary

Fix option 1 of [diagnosis.md](diagnosis.md): loop over every order of the order file. It removes the cause and is
one line.

## Technical context

n/a in bugfix

## Code-base analysis

n/a in bugfix

## Approach

n/a in bugfix

## Affected components

n/a in bugfix

## Design decisions

### D-001 – Loop over every order

- Context: [diagnosis.md](diagnosis.md) names two fix options.
- Decision: Option 1, loop over every order of the file.
- Rejected alternatives:
  - Append an empty order to the file – hides the cause and breaks the file for the warehouse system.
- Consequences: none outside `scripts/print_orders.py`.
- Decided by: Jane Doe, 2026-12-19

## Test strategy

| Level | Scope | Location |
|---|---|---|
| manual | the reproduction of diagnosis.md | "Regression test" in `verification.md` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src scripts` | `README.md:16` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:14` | 2026-12-19: 2 passed |
| Lint | `python3 -m compileall -q src tests scripts` | `README.md:15` | 2026-12-19: passed |
| Coverage | `n/a: the scripts have no tests, so a coverage value says nothing about the fix` | – | – |

## Tasks

- [ ] **T-001** Regression check by hand: the reproduction of diagnosis.md shows the bug
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: none, manual check: run `python3 scripts/print_orders.py`; before the fix the line `3,990` is missing, after the fix it is the last line. Reason: no test harness for the scripts (diagnosis.md, "Regression test", DQ-1).
- [ ] **T-002** Loop over every order in `scripts/print_orders.py`
  - Requirements: REQ-001
  - Depends on: T-001
  - Proving tests: none, the manual check of T-001 after the fix

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | – | T-001, T-002 | yes |

## Migration and rollout

n/a in bugfix

## Risks

None.

## Deviations

- None.
