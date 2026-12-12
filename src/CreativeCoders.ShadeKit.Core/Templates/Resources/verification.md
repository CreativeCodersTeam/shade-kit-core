# Verification: {{feature-title}}

<!--
Skeleton template. The verification at the end of Implement Dev Plan owns it and writes its final structure and guidance; until then only the section headings are fixed.
How to fill this template:
- Replace every {{placeholder}} and remove every guidance comment like this one.
- Review rounds: one entry per implement → simplify → review round, with the date, what changed, the review report (reviews/review-<n>.md), and its open Critical findings.
- Regression test (bugfix profile only): the failing run of the regression test before the first production code change, with the failure that shows the diagnosed reason. Remove the section in the feature profile.
- Commands: every command that was run, with its result: the quality commands (build, test, lint, coverage) from plan.md.
- Coverage: the measured value. If config.json sets coverageThreshold, also the threshold and whether the value reaches it.
- Acceptance criteria: every acceptance criterion of spec.md with its proving tests from the coverage matrix in plan.md and the result in this run, or "manual" for criteria that become manual check items in this file.
- Manual check items: one unchecked checkbox per manual criterion, with its AC ID and what the human checks. The human checks them off at Done; the agent never does.
-->

Feature: `{{feature-id}}`

## Run

{{date of the run}}

## Review rounds

{{one entry per round}}

## Regression test

{{failing run before the fix}}

## Commands

{{commands with their results}}

## Coverage

{{coverage value}}

## Acceptance criteria

{{acceptance criterion → proving tests → result}}

## Manual check items

- [ ] {{AC-nnn.n}} {{what the human checks}}
