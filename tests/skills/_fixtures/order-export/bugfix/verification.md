# Verification: The order export drops the last order

Feature: `FEATURE-ID`

## Run

2026-12-01

## Review rounds

- Round 1 – 2026-12-01 – main agent: T-001 regression test, T-002 fixed the export of the last order; simplify: no
  change; review `reviews/review-1.md`, Blocking: no.

## Regression test

- Before the first production change – 2026-12-01: `python3 -m unittest discover tests` failed as diagnosed:
  `test_export_keeps_last_order` – the line `2,250` was missing.
- After the fix – 2026-12-01: passes.

## Commands

| Check | Command | Baseline | Result |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | 2026-12-01: passed | passed |
| Test | `python3 -m unittest discover tests` | 2026-12-01: 1 passed | passed, 3 tests |
| Lint | `python3 -m compileall -q src tests` | 2026-12-01: passed | passed |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` | 2026-12-01: ran | passed |

## Coverage

100 % of `src/order_export.py` (read from: output). `coverageThreshold` is not set.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_export_keeps_last_order` | passed |

## Manual check items

None.
