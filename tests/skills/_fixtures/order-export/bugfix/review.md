# Review: The order export drops the last order

Feature: `FEATURE-ID`

## Rounds

- Before the first production code change – 2026-12-01: `test_export_keeps_last_order` failed as diagnosed, the line
  `2,250` was missing.
- Round 1 – 2026-12-01: review of `src/order_export.py` and `tests/test_order_export.py`. Build, test, and lint passed.

## Findings

None. No suppressions were added, and no test was skipped, deleted, or weakened. The README already describes the correct
behaviour ("one line per order").

## Commands

- Build: `python3 -m compileall -q src`
- Test: `python3 -m unittest discover tests`
- Lint: `python3 -m compileall -q src tests`
