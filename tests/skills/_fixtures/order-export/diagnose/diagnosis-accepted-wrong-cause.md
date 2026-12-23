# Diagnosis: The order export drops the last order

Feature: `FEATURE-ID`

## Reproduction

### Environment

Python 3, any platform.

### Steps

1. Call `export_csv([{"id": 1, "total": 1000}, {"id": 2, "total": 250}])` from `src/order_export.py`.

## Observed and expected behaviour

Observed: the CSV has the header and the line of order 1.

Expected: also the line of order 2 (README.md, "one line per order").

## Root cause

Suspected cause, accepted as an assumption (DQ-1): the shop passes the order list without its last order. Basis:
README.md:5, the export writes what it gets. Not proven: the shop is not in this repository.

## Ruled-out causes

None checked yet.

## Affected code

- `src/order_export.py`, function `export_csv`
- `tests/test_order_export.py`

## Regression test

No test yet.

## Fix options

1. The shop passes the whole list (recommended).

## Decisions

- **DQ-1** Is the suspected cause accepted without proof? → Yes: the shop passes an incomplete list. (origin: own; Jane Doe, 2026-12-20)
- **DQ-2** Must the export keep the order of the list? → Yes. (origin: proposal; Jane Doe, 2026-12-20)

### Open topics

None.

Last ID: DQ-2
