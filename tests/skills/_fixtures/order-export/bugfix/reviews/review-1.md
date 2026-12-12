# Code review: The order export drops the last order

- Feature: `FEATURE-ID`
- Scope: branch-and-uncommitted
- Branch: `feature/FEATURE-ID`
- Date: 2026-12-01
- Review skill: the agent's own code review skill

## Summary

The fix writes every order, including the last one, and the regression test covers it. No suppressions were added,
and no test was skipped, deleted, or weakened. The README already describes the correct behaviour ("one line per
order").

## Overview

| Severity | Count |
|---|---|
| Critical | 0 |
| Major | 0 |
| Minor | 0 |
| Suggestion | 0 |
| Nitpick | 0 |

## Findings

None.
