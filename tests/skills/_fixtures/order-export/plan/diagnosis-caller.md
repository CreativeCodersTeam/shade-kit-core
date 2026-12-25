# Diagnosis: The order export drops the last order

Feature: `FEATURE-ID`

## Reproduction

### Environment

Python 3, any platform.

### Steps

1. Call `export_csv([{"id": 1, "total": 1000}, {"id": 2, "total": 250}])` from `src/order_export.py`.

## Observed and expected behaviour

Observed: the CSV has the header and the line of order 1.

Expected: also the line of order 2 (source: `README.md:5`, "one line per order").

## Root cause

`src/order_export.py:7` iterates over `orders[:-1]`, so the last order is never written. Experiment: with `orders`
instead of the slice, the line of order 2 appears.

## Ruled-out causes

- The order list itself is incomplete: `len(orders)` before the loop is 2.

## Affected code

- `src/order_export.py`, function `export_csv`
- `scripts/nightly_report.py:15`, function `render`: builds the module and function name from strings and appends a row
  `END`, because the export cuts one row. After a fix of the export this row appears in the report to accounting.
- `tests/test_order_export.py`

## Regression test

Target: `tests/test_order_export.py`. Command: `python3 -m unittest discover tests`.
Seen failing on 2026-12-22: `AssertionError: 'id,total\n1,1000\n' != 'id,total\n1,1000\n2,250\n'`.

```python
def test_export_keeps_last_order(self):
    orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]
    self.assertEqual(export_csv(orders), "id,total\n1,1000\n2,250\n")
```

## Fix options

1. Iterate over `orders` and remove the row `END` in `scripts/nightly_report.py` (recommended): removes the cause; the
   report to accounting stays as it is.
2. Add a new function without the slice for the shop and leave `export_csv` for the nightly report: touches no present
   caller, but keeps the bug in the code.

## Decisions

None.

### Open topics

None.

Last ID: none
