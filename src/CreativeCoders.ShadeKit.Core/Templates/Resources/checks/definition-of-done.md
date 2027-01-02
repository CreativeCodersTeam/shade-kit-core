# Definition of Done: {{feature-id}}

<!--
Entry gate of Done. The agent copies this template into the feature folder as checks/definition-of-done.md when the gate is first checked, and replaces the feature-id placeholder with the feature ID. An existing copy is never overwritten. The agent checks every item against the feature artifacts and the code base and fills in Result and Evidence; then the human decides on the transition.
- Result: pending | pass | fail | n/a.
- "n/a" only when an item refers to a phase or artifact that the feature's profile does not have (for example a section that only one profile writes). The reason goes into Evidence. "n/a" does not fail the gate.
- Evidence: what was checked, with IDs, paths, or command results. For "fail": what is missing.
- The agent never checks off the manual check items in verification.md itself. DOD-09 only confirms that a human did.
- On every run, recheck every item, overwrite Result and Evidence, and add a line to "Check runs", so earlier results stay visible. Once the feature has entered Done, the agent no longer changes this file.
- Teams may add, change, or remove items in .shadekit/templates/checks/. Keep the IDs of existing items stable.
-->

Feature: `{{feature-id}}`

| ID | Criterion | Result | Evidence |
|---|---|---|---|
| DOD-01 | Build, test, and lint pass with the quality commands approved in `plan.md`, as recorded in `verification.md`. A check that the approved `plan.md` marks `n/a` with a reason counts as passed. | pending | |
| DOD-02 | Coverage was measured and recorded in `verification.md`. If a coverage threshold is set (`coverageThreshold` in `config.json`), the value reaches it. Without a threshold, it also passes when the approved `plan.md` says `n/a` with a reason for the coverage command. | pending | |
| DOD-03 | Every acceptance criterion is covered by a passing test, or is marked manual and has an item in `verification.md`. | pending | |
| DOD-04 | Every task in `plan.md` is done, or has a "Not done" reason that the human accepted. | pending | |
| DOD-05 | The newest review report (`reviews/review-<n>.md` with the highest `n`) has no open `Critical` finding; a finding the human marked `not an issue` does not count. | pending | |
| DOD-06 | The quality bar was not lowered: no new analyzer or lint suppressions, skipped or deleted tests, or weakened assertions without a reason the human accepted (finding marked `not an issue` in any review report, unless a later report raises it again as open). | pending | |
| DOD-07 | Every deviation from the plan is recorded in `plan.md` with a reason, and every migration or rollout step is done or handed over. | pending | |
| DOD-08 | The documentation matches the change (for example README, changelog, API docs), or Evidence states why no update is needed. | pending | |
| DOD-09 | Every manual check item in `verification.md` is checked off by a human. | pending | |
| DOD-10 | `bugfix`: the regression test exists, was seen failing for the diagnosed reason before the fix (recorded in `verification.md`), and passes now. When the approved `plan.md` says why no automated test is possible, a manual check of the reproduction takes its place: it showed the bug before the fix and no longer shows it now, both recorded in `verification.md`. | pending | |

## Check runs

<!--
One line per run: date, time with its UTC offset, result (pass | fail), and the IDs of the failed items.
Example:
- 2026-10-24 09:30 +02:00 – fail (DOD-05, DOD-09)
-->
