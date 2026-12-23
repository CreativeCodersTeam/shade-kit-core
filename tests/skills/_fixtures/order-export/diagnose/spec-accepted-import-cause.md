# Spec: Order 17 has the total 0 in the export

Feature: `FEATURE-ID`

## Goal

No order leaves the export with a wrong total of 0.

## Glossary

None.

## Requirements

### REQ-001 – No order with the total 0

- Priority: must
- Status: active
- Rationale: Accounting books the exported totals.

The export prints no order with the total 0 as if it were right.

Acceptance criteria:

- **AC-001.1** Given `data/orders.json` with order 17 and the total 0, when `python3 src/order_export.py` runs, then the
  line `17,0` is no longer in the output.

## Edge cases

- Every order has the total 0.

## Out of scope

Nothing excluded.

## Security considerations

None identified. The export writes the same data to the same reader as before.

## Assumptions

- **A-001** The nightly ERP import overwrote the total of order 17 with 0; this is not proven. (from DQ-1) (risk)

## Open questions

None.

## Decisions

None.
