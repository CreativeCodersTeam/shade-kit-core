# Verification: Order summary

Feature: `FEATURE-ID`

## Run

2026-12-20

## Review rounds

- Round 1 – 2026-12-20 – main agent: T-001, T-002; simplify: no change; review `reviews/review-1.md`, Blocking: no.

## Commands

| Check | Command | Baseline | Result |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | 2026-12-19: passed | passed |
| Test | `python3 -m unittest discover tests` | 2026-12-19: 2 passed | passed |
| Lint | `python3 -m compileall -q src tests` | 2026-12-19: passed | passed |
| Coverage | `python3 scripts/coverage.py` | 2026-12-19: 100 % | passed |

## Coverage

100 % (read from: output). `coverageThreshold` is not set.

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | passed |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | passed |
| AC-002.1 | manual | see manual check items |

## Manual check items

- [ ] AC-002.1 Read the section "Order summary" of the README and try the function it describes: the text is clear and
  says what the function does.
