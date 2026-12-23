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

Suspected cause, accepted as an assumption (DQ-2): the checkout service stored order 17 with the total 0. Basis:
`data/orders.json:4`, `README.md:10`. Not proven: the checkout service and its log are not in this repository.

## Ruled-out causes

- The nightly ERP import overwrote the total with 0 (accepted in DQ-1): its log shows that the total was 0 before it ran.
- The export changes the total: `src/order_export.py:11` prints `order['total']` unchanged.

## Affected code

- `data/orders.json`, written by the checkout service and the ERP import
- `src/order_export.py`, function `export_csv`, reads the total

## Regression test

No automated test here: the export prints the data as it is, and the checkout service is not in this repository.

## Fix options

1. The checkout team corrects its service (recommended): removes the suspected cause.
2. The export reports an order with the total 0 instead of printing it: shows the problem, does not remove it.

## Decisions

- **DQ-1** Is the suspected cause accepted without proof? → Yes: the ERP import overwrote the total. (origin: own; Jane Doe, 2026-12-20) Superseded 2026-12-22: the cause is refuted.
- **DQ-2** Is the suspected cause accepted without proof? → Yes: the checkout service stored the total 0. (origin: own; Jane Doe, 2026-12-22)

### Open topics

None.

Last ID: DQ-2
