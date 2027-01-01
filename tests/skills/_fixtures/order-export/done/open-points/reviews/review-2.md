# Code review: CSV export of the order list

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-01
- Review skill: the agent's own code review skill

## Summary

MI1 of the first review is fixed: `export_csv` has a docstring. Two new findings that do not block: the export builds the
whole text in memory, and it does not use the csv module. No suppressions were added, and no
test was skipped, deleted, or weakened.

## Overview

| Severity | Count |
|---|---|
| Critical | 0 |
| Major | 0 |
| Minor | 1 |
| Suggestion | 1 |
| Nitpick | 0 |

## Findings

### MI1 – The export builds the whole text in memory

- Location: `src/order_export.py`, lines 7–8
- Severity: Minor
- Fix recommended: no, the shop has a few hundred orders
- Status: open

```python
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
    return "\n".join(lines) + "\n"
```

Impact: a list with millions of orders would need much memory.

Proposed fix: write the lines to a stream one by one.

### S1 – Use the csv module of the standard library

- Location: `src/order_export.py`, lines 7–7
- Severity: Suggestion
- Fix recommended: yes, it quotes a value with a comma
- Status: not an issue: both columns are numeric, so no value can hold a comma (D-001 in plan.md)

```python
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
```

Impact: a text column added later would produce a broken CSV.

Proposed fix: build the lines with `csv.writer`.
