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

The nightly ERP import overwrites the total of order 17 with 0. `data/orders.json:4` holds the total 0 with
`"updatedBy": "erp-import"`, and `src/order_export.py:11` prints it unchanged. Experiment: with the total 4990 in a copy of
the data, the export prints `17,4990`.

## Ruled-out causes

- The export changes the total: `src/order_export.py:11` prints `order['total']` unchanged; an order with the total 4990
  comes out as `4990`.

## Affected code

- `data/orders.json`, written by the ERP import
- `src/order_export.py`, function `export_csv`, reads the total

## Regression test

No automated test here: the export prints the data as it is, and the import is not in this repository.

## Fix options

1. The ERP team corrects the import (recommended): removes the cause.
2. The export reports an order with the total 0 instead of printing it: shows the problem, does not remove it.

## Decisions

None.

### Open topics

None.

Last ID: none
