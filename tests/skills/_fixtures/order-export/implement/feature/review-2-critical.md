# Code review: Shop staff want one line with the number of orders and their total.

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted (base: origin/main)
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-20
- Review skill: the agent's own code review skill

## Summary

A review outside the loop, after round 1. One critical finding: the summary stops when an order has no total. No
suppressions were added, and no test was skipped, deleted, or weakened.

## Overview

| Severity | Count |
|---|---|
| Critical | 1 |
| Major | 0 |
| Minor | 0 |
| Suggestion | 0 |
| Nitpick | 0 |

## Findings

### C1 – The summary stops with a `KeyError` when an order has no total

- Location: `src/order_summary.py`, lines 6–6
- Severity: Critical
- Fix recommended: yes, one such order is enough to lose the summary
- Status: open

```python
    total = sum(order["total"] for order in orders)
```

Impact: an order without the key `total` stops `export_summary`, and staff get no line.

Proposed fix: count a missing total as 0, and ask the product owner whether such an order belongs in the summary.
