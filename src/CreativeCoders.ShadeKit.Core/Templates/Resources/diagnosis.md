# Diagnosis: {{feature-title}}

<!--
Diagnosis of a bug. Diagnose Bug writes this file and updates it in place; Create Spec, Create Dev Plan, and Implement read it.
How to fill this template:
- Replace every {{placeholder}} whose content is proven and remove every guidance comment like this one. What is not proven keeps its placeholder: Create Spec does not start while one is left in Reproduction, Observed and expected behaviour, Root cause, or Affected code.
- This file is committed: describe secrets and personal data instead of copying them.
- Reproduction: a reliable way to trigger the bug. For a bug that does not occur every time, say how often it occurred (for example 3 of 20 runs). If the bug cannot be reproduced, add "### Attempts" with the environment, the steps, and the result of every attempt, and ask the human for the missing information instead of guessing.
- Observed and expected behaviour: what was seen in the reproduction, and what should happen instead, with its source (request, documentation, test, or a decision DQ-n).
- Root cause: the chain from the cause to the symptom, every link with path:line, and the experiment that proved it. A cause that is not proven goes into "### Suspected cause" below the placeholder, with what speaks for it and what is missing. Only when a human explicitly accepts it, it replaces the placeholder as "Suspected cause, accepted as an assumption (DQ-n): <cause>. Basis: <path:line>. Not proven: <what is missing>."
- Ruled-out causes: every cause that was checked and excluded, with the observation that excludes it.
- Affected code: the files, types or functions, callers, and tests the fix touches, with paths. Together with the reproduction and the root cause, this section is the evidence for the Definition of Ready item DOR-10.
- Regression test: the code of one test that fails because of the bug, its target path, the command, and the message it failed with. It is added to the repository in Implement, not here. If no automated test is possible, say why.
- Fix options: every option with its trade-offs, and the recommended one. Create Dev Plan chooses.
- Decisions: the answers of the human, also to the open questions (Q-nnn) and unconfirmed assumptions (A-nnn) of spec.md; a topic that came up here gets the prefix `DQ`. Each ID has one line. "Last ID" names the highest DQ ID ever used, so that no ID is given twice.
Example of a filled Decisions section:
- **Q-001** Does the export keep the order of the list? → Yes. (origin: proposal; Jane Doe, 2026-12-23)
- **DQ-1** Is an empty list an error? → No, header only. (origin: own; Jane Doe, 2026-12-23) (raised by Q-001)
### Open topics
- **A-002** Do callers still pass a total line? — deferred
Last ID: DQ-1
-->

Feature: `{{feature-id}}`

## Reproduction

### Environment

{{versions, platform, configuration, and data}}

### Steps

{{numbered steps or command}}

## Observed and expected behaviour

Observed: {{observed behaviour}}

Expected: {{expected behaviour with its source}}

## Root cause

{{root cause with file and line evidence}}

## Ruled-out causes

{{causes checked and ruled out}}

## Affected code

{{affected files, types or functions, callers, and tests}}

## Regression test

{{target path, command, failure message, and test code}}

## Fix options

{{fix options with a recommendation}}

## Decisions

None.

### Open topics

None.

Last ID: none
