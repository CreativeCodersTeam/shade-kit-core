# Plan: Order summary

Feature: `FEATURE-ID`

## Summary

A new function `export_summary` in `src/order_summary.py` returns the summary line, and the README describes it.
Standard library only.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: none, standard library only
- Storage: n/a
- Test frameworks: unittest
- Target platforms: all
- Constraints: n/a

## Code-base analysis

- **Architecture:** One module per topic under `src/`, its tests under `tests/` (source: `README.md:7`)
- **Reuse:** Nothing to reuse: `src/order_export.py` writes CSV and does not add up totals (source: `src/order_export.py:4`)

## Approach

`export_summary(orders)` counts the orders and adds up their totals (REQ-001). The README gets a section that
describes it (REQ-002). `export_ids(orders)` in `src/order_ids.py` joins the order IDs (REQ-003); it depends on nothing.

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_summary.py` | new | REQ-001 |
| `tests/test_order_summary.py` | new | REQ-001 |
| `README.md` | changed | REQ-002 |
| `src/order_ids.py` | new | REQ-003 |
| `tests/test_order_ids.py` | new | REQ-003 |

## Design decisions

### D-001 – Text instead of a dict

- Context: The order page shows one line.
- Decision: `export_summary` returns the line as text.
- Rejected alternatives:
  - A dict with count and total – every caller would format it again.
- Consequences: A caller that needs the numbers counts them itself.
- Decided by: Jane Doe, 2026-12-19

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_summary`, `export_ids` | `tests/test_order_summary.py`, `tests/test_order_ids.py` |
| integration | n/a | – |
| manual | Criteria marked "(manual)" in spec.md | manual check items in `verification.md` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:11` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:12` | 2026-12-19: 2 passed |
| Lint | `python3 -m compileall -q src tests` | `README.md:13` | 2026-12-19: passed |
| Coverage | `python3 scripts/coverage.py` | `README.md:14` | 2026-12-19: 100 % |

## Tasks

- [ ] **T-001** Add `export_summary(orders)` in `src/order_summary.py`
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_summary_two_orders_counts_and_sums` → AC-001.1; `test_summary_no_orders_gives_zeros` → AC-001.2 (both in `tests/test_order_summary.py`)
  - Not done: the accounting team had not released the format of the line, and test_summary_two_orders_counts_and_sums stayed red (accepted by Jane Doe, 2026-12-20)
- [ ] **T-002** Describe `export_summary` in a new README section "Order summary"
  - Requirements: REQ-002
  - Depends on: T-001
  - Proving tests: none, documentation only; AC-002.1 is checked by hand
  - Not done: depends on T-001 (accepted by Jane Doe, 2026-12-20)
- [x] **T-003** Add `export_ids(orders)` in `src/order_ids.py`
  - Requirements: REQ-003
  - Depends on: none
  - Proving tests: `test_ids_two_orders_joins_the_ids` → AC-003.1 (in `tests/test_order_ids.py`)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | T-001 | no |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | T-001 | no |
| AC-002.1 | – | T-002 | yes |
| AC-003.1 | `test_ids_two_orders_joins_the_ids` | T-003 | no |

## Migration and rollout

None. The function is new and nothing calls it yet.

## Risks

None.

## Deviations

- None.
