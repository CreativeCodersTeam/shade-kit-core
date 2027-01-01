# Verification: CSV export of the order list

Feature: `FEATURE-ID`

## Run

2026-12-01

## Review rounds

- Round 1 – 2026-12-01 – main agent: T-001, the export and its tests; simplify: no change; review
  `reviews/review-1.md`, Blocking: no (MI1 Minor: missing docstring).
- Round 2 – 2026-12-01 – main agent: added the docstring of `export_csv` (MI1); simplify: no change; review
  `reviews/review-2.md`, Blocking: no (MI1 Minor: whole text in memory; S1 Suggestion: csv module).

## Commands

| Check | Command | Baseline | Result |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | not run: no code yet | passed |
| Test | `python3 -m unittest discover tests` | not run: no tests yet | passed, 2 tests |
| Lint | `python3 -m compileall -q src tests` | not run: no code yet | passed |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` | not run: no tests yet | passed |

## Coverage

100 % of `src/order_export.py` (read from: output). `coverageThreshold` is not set.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_export_two_orders_writes_header_and_one_line_per_order` | passed |
| AC-001.2 | `test_export_no_orders_writes_only_header` | passed |
| AC-002.1 | manual | see manual check items |

## Manual check items

- [ ] AC-002.1 Open the exported file in the spreadsheet program: one column per field, no import dialog.
