# Plan: CSV export of the order list

Feature: `FEATURE-ID`

## Summary

A function `export_csv` turns the order list into CSV text. It uses only the standard library.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: none
- Storage: n/a
- Test frameworks: unittest
- Target platforms: all
- Constraints: n/a

## Code-base analysis

- **Architecture:** The repository has only the old report of the accounting team; the README describes how to test and lint (source: `README.md:8`)
- **Reuse:** The standard library has a CSV writer (source: https://docs.python.org/3/library/csv.html)

## Approach

`export_csv(orders)` writes the header line and one line per order (REQ-001). The caller saves the text as a file that
the spreadsheet program opens (REQ-002). `export_file_name(day)` proposes the name of that file (REQ-003).

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_export.py` | new | REQ-001, REQ-002, REQ-003 |
| `README.md` | changed | REQ-001 |

## Design decisions

### D-001 – Plain string formatting instead of the csv module

- Context: Both columns are numeric.
- Decision: Build the lines with string formatting.
- Rejected alternatives:
  - The csv module – its quoting rules are not needed for numbers.
- Consequences: A text column would need the csv module.
- Decided by: agent

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_csv`, `export_file_name` | `tests/test_order_export.py` |
| integration | n/a | – |
| manual | Criteria marked "(manual)" in spec.md | manual check items in `verification.md` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:12` | 2026-12-01: passed |
| Test | `python3 -m unittest discover tests` | `README.md:10` | 2026-12-01: 1 of 2 failed: test_legacy_total_in_euros |
| Lint | `python3 -m compileall -q src tests` | `README.md:11` | 2026-12-01: passed |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` | https://docs.python.org/3/library/trace.html | 2026-12-01: ran |

## Tasks

- [x] **T-001** Add `export_csv` and describe it in the README
  - Requirements: REQ-001, REQ-002
  - Depends on: none
  - Proving tests: `test_export_two_orders_writes_header_and_one_line_per_order` → AC-001.1; `test_export_no_orders_writes_only_header` → AC-001.2
- [ ] **T-002** Add `export_file_name(day)`
  - Requirements: REQ-003
  - Depends on: T-001
  - Proving tests: `test_file_name_has_the_day` → AC-003.1
  - Not done: the shop has not decided on the time zone of the day (accepted by Jane Doe, 2026-12-01)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_export_two_orders_writes_header_and_one_line_per_order` | T-001 | no |
| AC-001.2 | `test_export_no_orders_writes_only_header` | T-001 | no |
| AC-002.1 | – | – | yes |
| AC-003.1 | `test_file_name_has_the_day` | T-002 | no |

## Migration and rollout

None. The function is new and nothing calls it yet.

## Risks

| Risk | Impact | Mitigation |
|---|---|---|
| A text column is added later | Wrong CSV when a value has a comma | D-001 names the csv module as the next step |
| `test_legacy_total_in_euros` is red before this feature | DOD-01 fails while it is red | The accounting team owns the report |

## Deviations

- None.
