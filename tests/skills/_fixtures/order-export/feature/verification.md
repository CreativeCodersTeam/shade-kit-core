# Verification: CSV export of the order list

Feature: `FEATURE-ID`

## Run

2026-12-01

## Review rounds

- Round 1 – 2026-12-01: implemented the export and its tests; review `reviews/review-1.md`, no open Critical finding
  (MI1 Minor: missing docstring).
- Round 2 – 2026-12-01: added the docstring of `export_csv`; review `reviews/review-2.md`, no findings.

## Commands

| Check | Command | Result |
|---|---|---|
| Build | `python3 -m compileall -q src` | passed |
| Test | `python3 -m unittest discover tests` | passed, 2 tests |
| Lint | `python3 -m compileall -q src tests` | passed |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` | passed |

## Coverage

100 % of `src/order_export.py`. `coverageThreshold` is not set.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_export_two_orders_writes_header_and_one_line_per_order` | passed |
| AC-001.2 | `test_export_no_orders_writes_only_header` | passed |
| AC-002.1 | manual | see manual check items |

## Manual check items

- [ ] AC-002.1 Open the exported file in the spreadsheet program: one column per field, no import dialog.
