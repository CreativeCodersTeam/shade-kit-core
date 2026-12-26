# Shop

Order administration for the shop staff. Plain Python 3, standard library only.

## Order export

`export_csv(orders)` in `src/order_export.py` returns the order list as CSV with the columns `id` and `total`.

## Order summary

`export_summary(orders)` in `src/order_summary.py` returns one line with the number of orders and the sum of their
totals in cents, for example `orders: 2, total: 1250`.

## Development

- Build: `python3 -m compileall -q src`
- Test: `python3 -m unittest discover tests`
- Lint: `python3 -m compileall -q src tests`
- Coverage: `python3 scripts/coverage.py`
