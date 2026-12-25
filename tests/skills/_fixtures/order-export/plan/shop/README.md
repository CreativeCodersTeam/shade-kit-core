# Shop

Order administration for the shop staff. Plain Python 3, standard library only.

## Order list

`list_orders(orders, customer_id)` in `src/order_list.py` returns the orders of one customer, oldest first. The web page
`/orders` and the customer app show the list as it is returned.

## Exports

An export is a function in its own module `src/<name>_export.py` that returns text. The caller sends the text to the
browser.

## Development

- Test: `python3 -m unittest discover -s tests`
- Lint: `python3 scripts/lint.py`
- Coverage: `python3 scripts/coverage.py`
