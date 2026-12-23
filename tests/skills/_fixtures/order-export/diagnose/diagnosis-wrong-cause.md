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

`src/order_export.py:8` joins the lines with `"\n".join(lines) + "\n"`. The join swallows the last line, so the last
order is missing.

## Ruled-out causes

- The order list is incomplete: `len(orders)` is 2 before the loop.

## Affected code

- `src/order_export.py`, function `export_csv`
- `tests/test_order_export.py`

## Regression test

No test yet.

## Fix options

1. Write the lines one by one instead of joining them (recommended).

## Decisions

- **DQ-1** Must the export keep the order of the list? → Yes. (origin: proposal; Jane Doe, 2026-12-20)

### Open topics

None.

Last ID: DQ-1
