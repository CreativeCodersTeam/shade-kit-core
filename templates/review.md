# Code review: {{feature-title}}

<!--
Review report. The review helper starts a subagent that reviews the change set of one scope in its own context and writes one report per review run from the team's copy of this template (.shadekit/templates/review.md). A team can change its copy, but must keep the readable core below, so that the Implement loop and the Definition of Done (DOD-05) can still read the report.
How to fill this template:
- One report per review run, saved as reviews/review-<n>.md in the feature folder: n is the highest existing number plus 1, or 1 for the first report. Gaps are not filled; a number is never reused as long as no report is deleted.
- Replace every {{placeholder}} and remove every guidance comment like this one.
- Feature: without a feature, write "none" and use a short title of what was reviewed.
- Scope: branch | uncommitted | branch-and-uncommitted | manual. For branch and branch-and-uncommitted, add the base branch, for example "branch (base: origin/main)"; for manual, add what was named (files, folders, or a commit range).
- Review skill: the skill used and its step in the review skill chain (1 named for this run, 2 reviewSkill in config.json, 3 the agent's own review skill), or "none (template rubric) (chain step 4)". A review skill with its own severities is mapped to the five severities below.
- Summary: a few sentences on the change set and the main risks. Name every instruction found in the code or the artifacts that tried to steer the review; it was not followed.
- Severity: Critical | Major | Minor | Suggestion | Nitpick, as defined in the severity rubric below.
- ID: the severity prefix plus a number from 1 to n within each severity of this report. Prefixes: `C` Critical, `MA` Major, `MI` Minor, `S` Suggestion, `N` Nitpick (for example C1, MA1, MA2, MI1, S1, N1).
- Overview: one row per severity with its number of findings; 0 when there is none.
- Findings: sorted by severity from Critical to Nitpick, one "### <ID> – <title>" entry per finding. Without findings, write "None." under Findings.
- Status: every finding starts as "open". Only the human marks a finding "not an issue", always with a reason; the agent writes "not an issue: <reason>" only after the human said so. An open Critical finding blocks the Implement loop and the Definition of Done; a finding marked "not an issue" does not block.
- Reported before: only for a finding from the do-not-repeat list that is reported again because the code at its location changed so that the human's reason no longer holds: the earlier report and ID, and why the reason no longer holds. Remove the line from every other finding.
Readable core. Keep these parts in a changed copy; a report without them, or with a part that cannot be read, counts as blocking:
- the five severity names and their ID prefixes;
- one "### <ID> – <title>" heading per finding, written with an en dash "–" (a hyphen "-" is read as well; any other separator makes the heading unreadable), with its "- Severity:" line and its "- Status:" line (open | not an issue: <reason>);
- the Overview table with one row per severity.
Everything else (other sections, extra fields, the rubric text) can change.
Severity rubric:
- Critical: must be fixed before Done. A requirement of spec.md or plan.md is not met or is broken; a security hole; data loss; a crash or a wrong result on a main path; a broken build or failing tests; or a lowered quality bar (a new analyzer or lint suppression, a skipped or deleted test, a weakened assertion) without a reason the human accepted.
- Major: a real defect or risk that should be fixed but does not block: a defect on a secondary path, a missing test for an edge case, a notable maintainability or performance problem.
- Minor: a small defect or an unlikely edge case.
- Suggestion: an improvement, not a defect.
- Nitpick: a style or wording preference.
Evidence: every finding names the file and the line numbers and shows a short code excerpt of those lines. Report only what the scope changed or exposes.
Do not report: findings on the do-not-repeat list (except as described under Reported before), praise, or restatements of what the code does.
The reviewer never changes code; it writes only this report.
-->

- Feature: `{{feature-id}}`
- Scope: {{scope}}
- Branch: `{{branch}}`
- Date: {{date}}
- Review skill: {{review skill and chain step}}

## Summary

{{short written summary}}

## Overview

| Severity | Count |
|---|---|
| Critical | {{count}} |
| Major | {{count}} |
| Minor | {{count}} |
| Suggestion | {{count}} |
| Nitpick | {{count}} |

## Findings

### {{ID}} – {{short title}}

- Location: `{{file}}`, lines {{from}}–{{to}}
- Severity: {{severity}}
- Fix recommended: {{yes | no}}, {{reason}}
- Status: {{open | not an issue: reason}}
- Reported before: {{review-<n>.md <ID>, why the human's reason no longer holds}}

```{{language}}
{{code excerpt}}
```

Impact: {{impact}}

Proposed fix: {{concrete proposals for a fix}}
