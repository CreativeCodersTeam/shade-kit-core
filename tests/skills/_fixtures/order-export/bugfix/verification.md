# Verification: The order export drops the last order

Feature: `FEATURE-ID`

## Run

2026-12-01

## Review rounds

- Round 1 – 2026-12-01: fixed the export of the last order; review `reviews/review-1.md`, no findings.

## Regression test

Before the first production code change – 2026-12-01: `test_export_keeps_last_order` failed as diagnosed, the line
`2,250` was missing.

## Commands

| Check | Command | Result |
|---|---|---|
| Build | `python3 -m compileall -q src` | passed |
| Test | `python3 -m unittest discover tests` | passed, 3 tests |
| Lint | `python3 -m compileall -q src tests` | passed |
| Coverage | `python3 -m trace --count --summary --module unittest discover tests` | passed |

## Coverage

100 % of `src/order_export.py`. `coverageThreshold` is not set.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_export_keeps_last_order` | passed |

## Manual check items

None.
