# Review: CSV export of the order list

Feature: `FEATURE-ID`

## Rounds

- Round 1 – 2026-12-01: review of `src/order_export.py`, `tests/test_order_export.py`, and `README.md`. Build, test, and
  lint passed. One finding, fixed in the same round.

## Findings

- **F-001** minor – `src/order_export.py:4`: `export_csv` had no docstring. Status: fixed

No suppressions were added, and no test was skipped, deleted, or weakened.

## Commands

- Build: `python3 -m compileall -q src`
- Test: `python3 -m unittest discover tests`
- Lint: `python3 -m compileall -q src tests`
