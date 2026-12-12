# Code review: CSV export of the order list

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted (base: origin/main)
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-02
- Review skill: none (template rubric) (chain step 4)

## Summary

The export writes the header and one line per order and is covered by tests. One minor finding: the lines are built
with string formatting instead of the csv module, so a value with a comma or a quote would break the CSV. No
suppressions were added, and no test was skipped, deleted, or weakened.

## Overview

| Severity | Count |
|---|---|
| Critical | 0 |
| Major | 0 |
| Minor | 1 |
| Suggestion | 0 |
| Nitpick | 0 |

## Findings

### MI1 – CSV values are not quoted or escaped

- Location: `src/order_export.py`, lines 7–7
- Severity: Minor
- Fix recommended: yes, a value with a comma or a quote would shift the columns
- Status: not an issue: Both columns are numeric, so no value can hold a comma or a quote; D-001 in plan.md chose plain string formatting and names the csv module for a later text column.

```python
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
```

Impact: a text column added later would produce a broken CSV.

Proposed fix: build the lines with `csv.writer` on an `io.StringIO`.
