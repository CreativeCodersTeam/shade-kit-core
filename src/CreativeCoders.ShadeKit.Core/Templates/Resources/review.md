# Code review: {{feature-title}}

<!--
Skeleton template. The review helper owns it and writes its final structure and guidance; until then only the section headings are fixed. A team can adapt its copy in .shadekit/templates/review.md; the reviewer follows that copy.
How to fill this template:
- One report per review run, saved as reviews/review-<n>.md in the feature folder (n from 1, never reused).
- Replace every {{placeholder}} and remove every guidance comment like this one.
- Scope: branch | uncommitted | branch-and-uncommitted | manual; for manual, also what was named (files, folders, or a commit range).
- Severity: Critical | Major | Minor | Suggestion | Nitpick.
- ID: the severity prefix (C, MA, MI, S, N) plus a number from 1 to n within each severity of this report, for example C1, MA1, MA2, MI1, S1, N1.
- Findings: sorted by severity from Critical to Nitpick, one entry per finding.
- Status: open | not an issue. Only the human marks a finding "not an issue", always with a reason. An open Critical finding blocks the Implement loop and the Definition of Done.
-->

- Feature: `{{feature-id}}`
- Scope: {{scope}}
- Branch: `{{branch}}`
- Date: {{date}}
- Review skill: {{review skill}}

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

```{{language}}
{{code excerpt}}
```

Impact: {{impact}}

Proposed fix: {{concrete proposals for a fix}}
