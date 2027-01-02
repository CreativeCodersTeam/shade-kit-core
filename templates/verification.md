# Verification: {{feature-title}}

<!--
Verification of the implementation. Implement Dev Plan writes this file and updates it in place; the Definition of Done reads it (DOD-01 to DOD-03, DOD-09, DOD-10).
How to fill this template:
- Replace every {{placeholder}} and remove every guidance comment like this one. At the end of Implement Dev Plan none is left.
- Keep the sections in their order. A later run updates the file in place: rounds are appended and their numbering goes on, the "before" entry of "Regression test" stays word for word, and Run, Commands, Coverage, and Acceptance criteria show the last run.
- Run: the date of the last run.
- Review rounds: one entry per round of implement → simplify → review: "Round <n> – <yyyy-mm-dd> – <main agent | subagent per task>: <what changed: tasks, fixes, or new tests>; simplify: <simplify result>; review `reviews/review-<n>.md`, Blocking: <no | yes (<open Critical IDs>)>". The mode says who wrote the code in that round. The report has its own number, which can differ from the number of the round (a review outside the loop uses up a number too), so take the path of the report as it is.
- Regression test (bugfix profile only; remove the section in the feature profile): "Before the first production change – <yyyy-mm-dd>: <command> failed as diagnosed: <the failure that shows the diagnosed reason>." and "After the fix – <yyyy-mm-dd>: passes.", or "After the fix – not done: <T-nnn>, <reason>." when the task of the fix is marked "Not done". When T-001 is a manual check in the approved plan, record both manual results: the reproduction showed the bug before the fix and no longer shows it after the fix; it is repeated in every verification, and the "after" entry shows the last run.
- Commands: one row per quality command of plan.md. Baseline is copied from plan.md. Result is "passed", "n/a (approved plan: <reason>)" for a check the approved plan marks n/a, "not run: <reason>" for a command that may not run here, or red. Every failure is judged on its own: "red, as in baseline: <names>" for a failure that is in the baseline, "red, task not done: <T-nnn> (<names>)" for the regression test of a bugfix whose fix <T-nnn> is marked "Not done"; both in one row are joined with "; ". Any other failure is a regression ("red: <names>" while it is open) and is fixed before the end. When a human leaves a baseline failure, add who and when: "red, as in baseline: <names> (left by <git user>, <yyyy-mm-dd>)". This is a record, not an approval: DOD-01 still fails.
- Coverage: the value and where it was read (output | report file <path>). If config.json sets coverageThreshold, the threshold and "reaches" or "does not reach"; otherwise say that coverageThreshold is not set. When a human leaves a coverage below the threshold, add who and when: "does not reach (left by <git user>, <yyyy-mm-dd>)"; DOD-02 still fails. Without a value: "not measured: <reason>".
- Acceptance criteria: one row per acceptance criterion of spec.md whose requirement is not removed, with its proving tests from the coverage matrix of plan.md and the result of the last run. A criterion that no finished task covers because its task is marked "Not done" says "not proven: <T-nnn> not done". Any other manual criterion says "manual" and gets an item under "Manual check items".
- Manual check items: one unchecked checkbox per manual criterion whose task is not marked "Not done", with its AC ID and what the human checks, or "None.". The agent never checks a manual check item; the human checks them off at Done, and a box a human checked stays as it is.
-->

Feature: `{{feature-id}}`

## Run

{{yyyy-mm-dd of the last run}}

## Review rounds

<!--
Example:
- Round 1 – 2026-12-26 – subagent per task: T-001, T-002; simplify: 1 file changed, nothing reverted; review `reviews/review-1.md`, Blocking: yes (C1).
- Round 2 – 2026-12-26 – main agent: fixed C1; simplify: no change; review `reviews/review-2.md`, Blocking: no.
-->

- Round {{n}} – {{yyyy-mm-dd}} – {{main agent | subagent per task}}: {{what changed}}; simplify: {{simplify result}}; review `reviews/review-{{number of the report}}.md`, Blocking: {{no | yes (open Critical IDs)}}

## Regression test

<!--
Example:
- Before the first production change – 2026-12-26: `python3 -m unittest tests.test_order_export` failed as diagnosed: `test_export_keeps_last_order` – the line `2,250` was missing.
- After the fix – 2026-12-26: passes.
-->

- Before the first production change – {{yyyy-mm-dd}}: {{command}} failed as diagnosed: {{failure that shows the diagnosed reason}}
- After the fix – {{yyyy-mm-dd: passes | not done: T-nnn, reason}}.

## Commands

<!--
Example:
| Test | `python3 -m unittest discover tests` | 2026-12-24: 1 of 3 failed: test_legacy_total | red, as in baseline: test_legacy_total (left by Jane Doe, 2026-12-26) |
| Lint | `n/a: no linter in the repository` | – | n/a (approved plan: no linter in the repository) |
-->

| Check | Command | Baseline | Result |
|---|---|---|---|
| Build | `{{build command}}` | {{baseline from plan.md}} | {{result}} |
| Test | `{{test command}}` | {{baseline from plan.md}} | {{result}} |
| Lint | `{{lint command}}` | {{baseline from plan.md}} | {{result}} |
| Coverage | `{{coverage command}}` | {{baseline from plan.md}} | {{result}} |

## Coverage

<!--
Example:
94 % (read from: report file `coverage.xml`). `coverageThreshold` 90: reaches.
-->

{{value}} (read from: {{output | report file <path>}}). {{`coverageThreshold` <n>: reaches | does not reach (left by <git user>, <yyyy-mm-dd>) | `coverageThreshold` is not set}}

## Acceptance criteria

| Acceptance criterion | Proving tests | Result |
|---|---|---|
| {{AC-nnn.n}} | {{test names \| manual}} | {{result \| not proven: T-nnn not done \| see manual check items}} |

## Manual check items

- [ ] {{AC-nnn.n}} {{what the human checks}}
