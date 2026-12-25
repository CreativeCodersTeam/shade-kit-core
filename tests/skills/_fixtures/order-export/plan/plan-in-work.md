# Plan: CSV export of the order list

Feature: `FEATURE-ID`

## Summary

A new module `src/order_export.py` turns the order list of one customer into CSV text. It uses `list_orders` for the
orders and `to_csv` for the text, like the invoice export.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: none, standard library only
- Storage: n/a
- Test frameworks: unittest
- Target platforms: all
- Constraints: n/a

## Code-base analysis

- **Architecture:** An export is a function in its own module `src/<name>_export.py` that returns text (source: `README.md:12`)
- **Affected code:** Nothing calls the new module yet; the web page is out of scope (source: `spec.md`, "Out of scope")
- **Reuse:** `to_csv` quotes cells and escapes formulas (source: `src/csv_text.py:8`)
- **Reuse:** `list_orders` filters by customer and sorts oldest first (source: `src/order_list.py:4`)
- **Best practice:** The CSV writer of the standard library quotes commas and line breaks (source: https://docs.python.org/3/library/csv.html)
- **Security:** Orders of other customers are filtered in `list_orders` (source: `src/order_list.py:6`)

## Approach

`export_orders(orders, customer_id)` calls `list_orders` (REQ-002) and passes the rows to `to_csv` (REQ-001, REQ-003).

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_export.py` | new | REQ-001, REQ-002, REQ-003 |
| `tests/test_order_export.py` | new | REQ-001, REQ-002 |
| `README.md` | changed | REQ-001 |

## Design decisions

### D-001 – Comma as separator

- Context: Spreadsheet programs accept different separators.
- Decision: The comma, as `to_csv` writes it.
- Rejected alternatives:
  - Semicolon – `to_csv` would need a parameter.
- Consequences: The invoice export and the order export look the same.
- Decided by: Jane Doe, 2026-12-21

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_orders` | `tests/test_order_export.py` |
| integration | n/a | – |
| manual | Criteria marked "(manual)" in spec.md | manual check items in `verification.md` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `n/a: nothing to compile` | – | – |
| Test | `python3 -m unittest discover -s tests` | `README.md:17` | 2026-12-21: 2 passed |
| Lint | `python3 scripts/lint.py` | `README.md:18` | 2026-12-21: ok |
| Coverage | `python3 scripts/coverage.py` | `README.md:19` | 2026-12-21: 100 % |

## Tasks

- [x] **T-001** Add `export_orders` in `src/order_export.py`
  - Requirements: REQ-001, REQ-002, REQ-003
  - Depends on: none
  - Proving tests: `test_export_orders_two_orders_writes_header_and_lines_oldest_first` → AC-001.1, AC-001.3; `test_export_orders_no_orders_writes_only_header` → AC-001.2; `test_export_orders_note_with_comma_and_line_break_is_read_back_unchanged` → AC-001.3; `test_export_orders_note_that_starts_like_a_formula_gets_a_quote` → AC-001.4; `test_export_orders_other_customer_is_left_out` → AC-002.1
- [ ] **T-002** Describe the export in the section "Exports" of the README
  - Requirements: REQ-001
  - Depends on: T-001
  - Proving tests: none, documentation only

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_export_orders_two_orders_writes_header_and_lines_oldest_first` | T-001 | no |
| AC-001.2 | `test_export_orders_no_orders_writes_only_header` | T-001 | no |
| AC-001.3 | `test_export_orders_two_orders_writes_header_and_lines_oldest_first`, `test_export_orders_note_with_comma_and_line_break_is_read_back_unchanged` | T-001 | no |
| AC-001.4 | `test_export_orders_note_that_starts_like_a_formula_gets_a_quote` | T-001 | no |
| AC-002.1 | `test_export_orders_other_customer_is_left_out` | T-001 | no |
| AC-003.1 | – | – | yes |

## Migration and rollout

None. The function is new and nothing calls it yet.

## Risks

| Risk | Impact | Mitigation |
|---|---|---|
| A spreadsheet program with another locale expects a semicolon | The file opens in one column | AC-003.1 is checked by hand |

## Deviations

- 2026-12-22 – T-001: the rows are built in the module itself instead of a helper, because nothing else needs them.
