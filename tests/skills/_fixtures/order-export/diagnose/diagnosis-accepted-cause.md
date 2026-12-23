# Diagnosis: Order 17 has the total 0 in the export

Feature: `FEATURE-ID`

## Reproduction

### Environment

Python 3, any platform, `data/orders.json` of this repository.

### Steps

1. Run `python3 src/order_export.py`.

## Observed and expected behaviour

Observed: the line `17,0`.

Expected: `17,4990`, the amount the customer paid (request.md:1).

## Root cause

Suspected cause, accepted as an assumption (DQ-1): the nightly ERP import overwrote the total of order 17 with 0.
Basis: `data/orders.json:4` (`"updatedBy": "erp-import"`). Not proven: the import and its log are not in this repository.

## Ruled-out causes

- The export changes the total: `src/order_export.py:11` prints `order['total']` unchanged; an order with the total 4990
  comes out as `4990`.

## Affected code

- `data/orders.json`, written by the ERP import
- `src/order_export.py`, function `export_csv`, reads the total

## Regression test

No automated test here: the export prints the data as it is, and the import is not in this repository.

## Fix options

1. The ERP team corrects the import (recommended): removes the suspected cause.
2. The export reports an order with the total 0 instead of printing it: shows the problem, does not remove it.

## Decisions

- **DQ-1** Is the suspected cause accepted without proof? → Yes: the ERP import overwrote the total. (origin: own; Jane Doe, 2026-12-22)
- **Q-001** What does the export print for an order whose total is 0? → It leaves the order out and writes a warning to standard error. (origin: own; Jane Doe, 2026-12-22)
- **A-001** The amounts of the checkout service are right. → Yes. (origin: proposal; Jane Doe, 2026-12-22)

### Open topics

- **DQ-2** Who corrects the orders that already have the total 0? — deferred (raised by Q-001)

Last ID: DQ-2
