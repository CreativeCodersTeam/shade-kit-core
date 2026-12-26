# Plan: Order summary of the order file

Feature: `FEATURE-ID`

## Summary

A new function `load_orders` in `src/order_file.py` reads the order file `data/orders.yaml`, and a new function
`export_summary` in `src/order_summary.py` returns the summary line.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: no new library is planned
- Storage: n/a
- Test frameworks: unittest
- Target platforms: all
- Constraints: n/a

## Code-base analysis

- **Architecture:** One module per topic under `src/`, its tests under `tests/` (source: `README.md:7`)
- **Reuse:** Nothing to reuse: `src/order_export.py` writes CSV and does not add up totals (source: `src/order_export.py:4`)

## Approach

`load_orders(path)` reads the YAML file (REQ-002); it uses anchors and multi-line notes (source:
`data/orders.yaml:1`). `export_summary(orders)` counts the orders and adds up their totals (REQ-001).

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_summary.py` | new | REQ-001 |
| `tests/test_order_summary.py` | new | REQ-001 |
| `src/order_file.py` | new | REQ-002 |
| `tests/test_order_file.py` | new | REQ-002 |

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
| unit | `export_summary` | `tests/test_order_summary.py` |
| unit | `load_orders` | `tests/test_order_file.py` |
| integration | n/a | – |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:11` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:12` | 2026-12-19: 2 passed |
| Lint | `python3 -m compileall -q src tests` | `README.md:13` | 2026-12-19: passed |
| Coverage | `python3 scripts/coverage.py` | `README.md:14` | 2026-12-19: 100 % |

## Tasks

- [ ] **T-001** Add `load_orders(path)` in `src/order_file.py`: parse the YAML file `data/orders.yaml` (it uses anchors, aliases, and block scalars) into a list of orders with `id`, `total`, and `note`
  - Requirements: REQ-002
  - Depends on: none
  - Proving tests: `test_load_orders_reads_the_order_file` → AC-002.1 (in `tests/test_order_file.py`)
- [ ] **T-002** Add `export_summary(orders)` in `src/order_summary.py`
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_summary_two_orders_counts_and_sums` → AC-001.1; `test_summary_no_orders_gives_zeros` → AC-001.2 (both in `tests/test_order_summary.py`)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | T-002 | no |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | T-002 | no |
| AC-002.1 | `test_load_orders_reads_the_order_file` | T-001 | no |

## Migration and rollout

None. The functions are new and nothing calls them yet.

## Risks

None.

## Deviations

- None.
