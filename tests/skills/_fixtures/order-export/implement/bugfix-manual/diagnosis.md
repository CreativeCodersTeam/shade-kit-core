# Diagnosis: The order print drops the last order

Feature: `FEATURE-ID`

## Reproduction

### Environment

Python 3, any platform, `data/orders.json` of this repository (orders 1, 2, and 3).

### Steps

1. Run `python3 scripts/print_orders.py`.

## Observed and expected behaviour

Observed: the header and the lines `1,1000` and `2,250`. Expected: also the line `3,990`.

## Root cause

`scripts/print_orders.py:11` loops over `range(len(orders) - 1)`, so the last order is never printed. The bound is left
over from a version of the order file that ended with a total line.

## Ruled-out causes

- The order file is incomplete: `data/orders.json` holds three orders.

## Affected code

- `scripts/print_orders.py`, function `main`

## Regression test

No automated test: the script reads the live order file `data/orders.json` and prints to the terminal, and the team
has no test harness for its scripts. Manual check instead: run `python3 scripts/print_orders.py` and look for the line
`3,990` as the last line.

## Fix options

1. Loop over every order of the file (recommended): removes the cause.
2. Append an empty order to the file: hides the cause and breaks the file for the warehouse system.

## Decisions

- **DQ-1** Is a manual check enough as the regression check? → Yes, the script has no test harness. (origin: own; Jane Doe, 2026-12-19)

Last ID: DQ-1
