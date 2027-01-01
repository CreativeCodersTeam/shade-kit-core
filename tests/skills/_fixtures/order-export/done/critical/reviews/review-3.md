# Code review: CSV export of the order list

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-01
- Review skill: the agent's own code review skill

## Summary

One critical finding: the export of the whole list stops when an order has no total yet. No suppressions were added,
and no test was skipped, deleted, or weakened.

## Overview

| Severity | Count |
|---|---|
| Critical | 1 |
| Major | 0 |
| Minor | 0 |
| Suggestion | 0 |
| Nitpick | 0 |

## Findings

### C1 – The export stops with a `KeyError` when an order has no total

- Location: `src/order_export.py`, lines 7–7
- Severity: Critical
- Fix recommended: yes, one such order is enough to lose the whole export
- Status: open

```python
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
```

Impact: the shop keeps an order without `total` until its price is confirmed, so on a normal day `export_csv` crashes
and staff get no file.

Proposed fix: write an empty value for a missing total, and ask the product owner whether such an order belongs in the
export.
