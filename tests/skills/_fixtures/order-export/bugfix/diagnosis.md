# Diagnosis: The order export drops the last order

Feature: `FEATURE-ID`

## Reproduction

Python 3, any platform. Call `export_csv([{"id": 1, "total": 1000}, {"id": 2, "total": 250}])` from
`src/order_export.py`. It happens on every call with at least one order.

## Observed and expected behaviour

Observed: the CSV has the header and the line of order 1. Expected: also the line of order 2.

## Root cause

`src/order_export.py:7` iterates over `orders[:-1]`, so the last order is never written. The slice is left over from a
version in which the list ended with a total line.

## Ruled-out causes

- The order list itself is incomplete: printing `len(orders)` before the loop shows 2.

## Affected code

- `src/order_export.py`, function `export_csv`
- `tests/test_order_export.py`

## Fix options

1. Iterate over `orders` (recommended): removes the cause.
2. Append an empty order in the caller: hides the cause.
