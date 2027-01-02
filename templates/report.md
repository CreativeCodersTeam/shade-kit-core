# Report: {{feature-title}}

<!--
Report of a closed feature. The Done phase writes it after the feature was closed, when the team wants one (`report` in config.json: ask | always | never). It sums the feature up for someone who opens only this file; the artifacts it links stay the source.
How to fill this template:
- Replace every {{placeholder}} and remove every guidance comment like this one.
- Every statement comes from a source file or from the feature history (shade-kit feature show <id> --json). The comment of each section names its source. Never take a name, a number, or a result from an example in a comment: the examples only show the shape of an entry.
- The report judges nothing anew. Copy results, reasons, and records as the source has them, for example "red, as in baseline: <names> (left by <git user>, <yyyy-mm-dd>)" or "not run: <reason>"; a record is not an approval and never becomes "passed". When a source does not say something, write "not recorded in <file>".
- Keep every section, in this order, in every profile. A section without an entry says "None."; a section the profile does not have says so in one line.
- Links are relative to the feature folder. Remove diagnosis.md from "Sources" in the profile feature. In a table, write "|" as "\|".
- Teams may change their copy of this template in .shadekit/templates/, but should keep the sections and their order.
-->

- Feature: `{{feature-id}}`
- Profile: {{feature | bugfix}}
- Started: {{yyyy-mm-dd, createdAt}}
- Closed: {{yyyy-mm-dd, last entry of the history}}
- Sources: [spec.md](spec.md), [diagnosis.md](diagnosis.md), [plan.md](plan.md), [verification.md](verification.md), [review-{{n}}.md](reviews/review-{{n}}.md), [definition-of-done.md](checks/definition-of-done.md)

## Summary

<!--
Three to five sentences for a reader who does not know the feature: which problem it solves and for whom ("Goal" of spec.md), how it was built ("Summary" of plan.md), and whether something stays open ("Open points" below).
It says what was built. When a source says that the last piece for the users is missing (for example "nothing calls it yet" under "Risks" or "Migration and rollout" of plan.md), name that piece and do not say that users can do it.
-->

{{summary}}

## Requirements and tests

<!--
Source: "Requirements" of spec.md, "Acceptance criteria" and "Manual check items" of verification.md.
One row per acceptance criterion of every requirement whose status is not "removed", in the order of spec.md. Shorten a criterion to what it demands; the full text is in spec.md.
Proving tests: the test names of verification.md, or "manual".
Result: as in verification.md. For a manual criterion "checked off" or "not checked off", as its box says; the file does not record who checked it.
Example:
| REQ-001 Sign in with company SSO | AC-001.1 A valid account sees its dashboard | `SsoLoginTests.SignIn_ValidAccount_ShowsDashboard` | passed |
| REQ-001 Sign in with company SSO | AC-001.2 The sign-in page names the company | manual | checked off |
-->

| Requirement | Acceptance criterion | Proving tests | Result |
|---|---|---|---|
| {{REQ-nnn title}} | {{AC-nnn.n what it demands}} | {{test names \| manual}} | {{result}} |

## Regression test

<!--
Profile feature: replace the list with the line "n/a in feature".
Profile bugfix, source: "Root cause" of diagnosis.md and "Regression test" of verification.md. Name the cause with its file and line; an accepted suspected cause stays "suspected". When the plan made the reproduction a manual check, the two entries hold its two manual results.
Example:
- Root cause: The refresh compares local time with UTC (`src/Auth/SsoClient.cs:42`).
- Before the fix – 2026-10-18: `dotnet test --filter SsoClientTests` failed as diagnosed: the token was used 60 minutes after it expired.
- After the fix – 2026-10-18: passes.
-->

- Root cause: {{root cause with path:line}}
- Before the fix – {{yyyy-mm-dd}}: {{command and the failure that showed the root cause}}
- After the fix – {{yyyy-mm-dd: passes | not done: T-nnn, reason}}

## Checks

<!--
Source: "Run", "Commands", and "Coverage" of verification.md. One row per command, with the result word for word. The line on coverage names the value, where it was read, and the threshold.
Example:
| Lint | `n/a: no linter in the repository` | n/a (approved plan: no linter in the repository) |
Coverage: 94 % (read from: output). `coverageThreshold` 90: reaches.
-->

Last run: {{yyyy-mm-dd, "Run" of verification.md}}

| Check | Command | Result |
|---|---|---|
| Build | `{{build command}}` | {{result}} |
| Test | `{{test command}}` | {{result}} |
| Lint | `{{lint command}}` | {{result}} |
| Coverage | `{{coverage command}}` | {{result}} |

Coverage: {{value and source, threshold and whether it is reached | not measured: reason}}

## Review

<!--
Source: every review report (reviews/review-<n>.md; the newest has the highest n) and "Review rounds" of verification.md.
Count: the findings of the newest report per severity, as in its "Overview". Its open findings go under "Open points".
Marked as "not an issue": every finding with this status in any review report, with the report and the reason the human gave; otherwise "None.". A later report does not repeat such a finding. One that a later report raises again ("Reported before") counts with its status there.
Example:
- **MA1** Token is kept in memory (`reviews/review-1.md`) – not an issue: the process lives only for one request.
-->

Newest report: [review-{{n}}.md](reviews/review-{{n}}.md), after {{number}} review rounds.

| Severity | Count |
|---|---|
| Critical | {{count}} |
| Major | {{count}} |
| Minor | {{count}} |
| Suggestion | {{count}} |
| Nitpick | {{count}} |

Marked as "not an issue" by a human:

- **{{ID}}** {{title}} (`reviews/review-{{n}}.md`) – not an issue: {{reason}}

## Manual checks

<!--
Source: "Manual check items" of verification.md. Every item with its box exactly as it stands there; never check a box here. "None." when there is no item.
Example:
- [x] AC-001.2 Open the sign-in page: it names the company.
-->

- [{{x or a space, as in verification.md}}] {{AC-nnn.n}} {{what the human checks}}

## Deviations

<!--
Source: "Deviations" of plan.md. Every entry, word for word, or "None.".
Example:
- 2026-10-20 – D-001 changed: refresh window raised to 120 seconds, because the clock of the identity provider is up to 90 seconds off.
-->

- {{yyyy-mm-dd}} – {{what changed}}, because {{why}}.

## Open points

<!--
What a reader must know although the feature is closed. "None." only when none of the three kinds exists.
- Every task of plan.md that is marked "Not done": its reason, who accepted it, and the acceptance criteria it leaves open ("not proven" in verification.md), or "none".
- Every open finding of the newest review report: ID, title, severity, and report.
- What users still lack before they get the feature: every entry under "Migration and rollout" and "Risks" of plan.md that says so, for example "nothing calls it yet" or a migration step that was handed over, with its source. Not every risk belongs here.
Example:
- **T-003** Sign out on every device – Not done: the identity provider has no call for it (accepted by Jane Doe, 2026-10-20). Leaves open: none.
- **MI2** Error text names no contact – Minor, open (`reviews/review-2.md`).
- No page links to the sign-in yet – missing for the users (`plan.md`, "Risks").
-->

- **{{T-nnn}}** {{task}} – Not done: {{reason}} (accepted by {{git user}}, {{yyyy-mm-dd}}). Leaves open: {{AC-nnn.n | none}}.
- **{{ID}}** {{title}} – {{severity}}, open (`reviews/review-{{n}}.md`).
- {{what users still lack}} – missing for the users (`plan.md`, "{{Migration and rollout | Risks}}").

## Approvals

<!--
Source: the history of the feature. One row per entry, in its order, for these actions; "step" entries are no approvals and get no row:
- enter → "New → Spec (entered, needs no approval)"
- approve → "<from> → <to> approved"
- approve-plan → "Plan approved"
- reset-plan-approval → "Plan approval reset", with the removed steps when there are any
Who: the name in "by". When "by" is null, write "not recorded (git user not set)". Never guess a name, also not from another row or from git.
When: "at" with its UTC offset.
The sentence below the table counts the rows of approve and approve-plan: n of them have no name, m is their number. Remove the sentence when every one has a name.
Example:
| New → Spec (entered, needs no approval) | Jane Doe | 2026-10-17 09:12 +02:00 |
| Spec → Implement approved | not recorded (git user not set) | 2026-10-17 11:40 +02:00 |
| Plan approved | Jane Doe | 2026-10-17 13:05 +02:00 |
| Implement → Done approved | Jane Doe | 2026-10-20 16:30 +02:00 |
1 of 3 approvals have no name: the git user was not set when they were recorded.
-->

| What | Who | When |
|---|---|---|
| {{transition or plan approval}} | {{git user \| not recorded (git user not set)}} | {{yyyy-mm-dd hh:mm ±hh:mm}} |

{{n}} of {{m}} approvals have no name: the git user was not set when they were recorded.
