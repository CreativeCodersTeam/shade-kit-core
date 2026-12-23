# Shop

## Order export

`python3 src/order_export.py` prints the orders of `data/orders.json` as CSV with the columns `id` and `total` (in
cents), one line per order.

## Data

`data/orders.json` is a copy of the production file. Two programs write that file, both from repositories of other
teams: the checkout service adds an order, and the nightly ERP import updates it. Neither the programs nor their logs are
in this repository; the ERP team keeps the import log.

## Development

- Test: `python3 -m unittest discover tests`
