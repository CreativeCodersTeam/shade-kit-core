# Code review: CSV export of the order list

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-01
- Review skill: the agent's own code review skill

## Summary

The export writes the header and one line per order and is covered by tests. One minor finding: `export_csv` has no
docstring. No suppressions were added, and no test was skipped, deleted, or weakened.

## Overview

| Severity | Count |
|---|---|
| Critical | 0 |
| Major | 0 |
| Minor | 1 |
| Suggestion | 0 |
| Nitpick | 0 |

## Findings

### MI1 – `export_csv` has no docstring

- Location: `src/order_export.py`, lines 4–4
- Severity: Minor
- Fix recommended: yes, it is the public function of the module
- Status: open

```python
def export_csv(orders):
```

Impact: callers have to read the code to learn the output format.

Proposed fix: add a docstring that says the function returns CSV text with a header line.
