# Shop

## Order export

`export_csv(orders)` in `src/order_export.py` returns the order list as CSV with the columns `id` and `total`.

## Order print

`python3 scripts/print_orders.py` prints the orders of the order file `data/orders.json` for the morning meeting, one
line per order. The warehouse system rewrites the order file every night.

## Development

- Test: `python3 -m unittest discover tests`
- Lint: `python3 -m compileall -q src tests scripts`
- Build: `python3 -m compileall -q src scripts`
