# Shop

## Order export

`export_csv(orders)` in `src/order_export.py` returns the order list as CSV with the columns `id` and `total`, one line
per order, in the order of the list. An empty list gives only the header line, a missing total an empty value.

## Development

- Test: `python3 -m unittest discover tests`
- Lint: `python3 -m compileall -q src tests`
- Build: `python3 -m compileall -q src`
