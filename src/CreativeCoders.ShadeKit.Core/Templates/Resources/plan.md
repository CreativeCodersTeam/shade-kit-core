# Plan: {{feature-title}}

<!--
How to fill this template:
- Replace every {{placeholder}} and remove every guidance comment like this one.
- Describe HOW the spec is built and WHY this way. The order of work belongs in "Tasks", the requirement → test mapping in "Coverage matrix".
- Take facts from the code base, research.md (feature), and diagnosis.md (bugfix). Mark anything that could not be verified as "unverified" and list it under "Risks".
- Reference requirements by their REQ IDs from spec.md.
- Profile bugfix (short plan): fill only Summary (the chosen fix option and why, with a link to diagnosis.md), Test strategy, Tasks (T-001 is always the regression test), Coverage matrix, Risks, and Deviations. Every other section says "n/a in bugfix".
-->

Feature: `{{feature-id}}`

## Summary

<!-- Three to five sentences: what the feature does, in one line, and the chosen technical approach. -->

{{summary}}

## Technical context

<!--
The technical facts the plan relies on, taken from the code base. Write "n/a" where a line does not apply.
Example:
- Language and runtime: C# 14 on .NET 10
-->

- Language and runtime: {{language and version}}
- Frameworks and libraries: {{frameworks}}
- Storage: {{storage | n/a}}
- Test frameworks: {{test frameworks}}
- Target platforms: {{platforms}}
- Constraints: {{performance, compatibility, or platform constraints | n/a}}

## Approach

<!-- How the feature is built: the main idea, the data flow, and the key interfaces. Reference REQ IDs where a part of the approach serves a specific requirement. -->

{{approach}}

## Affected components

<!--
Every component, project, or path the change touches.
Change: new | changed | removed.
Example:
| `src/Auth/SsoClient.cs` | changed | REQ-001, REQ-002 |
-->

| Component or path | Change | Requirements |
|---|---|---|
| {{component or path}} | {{new \| changed \| removed}} | {{REQ-nnn}} |

## Design decisions

<!--
One subsection per decision that has a real alternative. ID D-nnn, stable.
List every rejected alternative with the reason it was rejected.
Example:
### D-001 – Refresh tokens in the client, not in middleware

- Context: Access tokens expire after 15 minutes; long requests must not fail.
- Decision: SsoClient refreshes the token before a call when it expires within 60 seconds.
- Rejected alternatives:
  - Retry in an HTTP middleware after a 401 – replays non-idempotent requests.
- Consequences: SsoClient needs a clock abstraction for tests.
-->

### D-001 – {{decision-title}}

- Context: {{context}}
- Decision: {{decision}}
- Rejected alternatives:
  - {{alternative}} – {{reason for rejection}}
- Consequences: {{consequences}}

## Test strategy

<!--
How the requirements are proven. The human approves the quality commands together with the plan; Implement Dev Plan runs them and records what actually ran in review.md and verification.md.
Coverage is always measured. If config.json sets coverageThreshold, the value must reach it.
Criteria marked "(manual)" in spec.md become manual check items in verification.md.
-->

| Level | Scope | Location |
|---|---|---|
| unit | {{what is tested at this level}} | {{test project or path}} |
| integration | {{what is tested at this level \| n/a}} | {{test project or path}} |
| manual | Criteria marked "(manual)" in spec.md | manual check items in `verification.md` |

Quality commands:

| Check | Command |
|---|---|
| Build | `{{build command}}` |
| Test | `{{test command}}` |
| Lint | `{{lint command}}` |
| Coverage | `{{coverage command}}` |

## Tasks

<!--
The order of work. One checkbox per task, ID T-nnn, stable and never renumbered.
- Requirements: the REQ IDs the task serves.
- Depends on: the T-IDs that must be done first, or "none".
- Proving tests: every test the task writes, with the AC IDs it proves.
Implement checks a task off when its code and proving tests are done and green. A task that is not done at the end keeps its open checkbox and gets "Not done: <reason>"; the human decides whether to accept the reason.
Profile bugfix: T-001 is always the regression test. It is written first and must be seen failing for the diagnosed reason.
Example:
- [ ] **T-001** Refresh the access token in SsoClient before it expires
  - Requirements: REQ-002
  - Depends on: none
  - Proving tests: `SsoClientTests.Call_TokenExpiresWithin60Seconds_RefreshesFirst` → AC-002.1
-->

- [ ] **T-001** {{task}}
  - Requirements: {{REQ-nnn}}
  - Depends on: {{T-nnn | none}}
  - Proving tests: {{test}} → {{AC-nnn.n}}

## Coverage matrix

<!--
Every acceptance criterion of spec.md that is not removed, with the tests that prove it and the tasks that write them.
A criterion marked "(manual)" in spec.md has no test; it says "yes" in Manual and becomes a manual check item in verification.md.
Example:
| AC-001.1 | `SsoLoginTests.SignIn_ValidAccount_ShowsDashboard` | T-002 | no |
| AC-001.2 | – | – | yes |
-->

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| {{AC-nnn.n}} | {{test names \| –}} | {{T-nnn \| –}} | {{no \| yes}} |

## Migration and rollout

<!--
Data or format migrations, breaking changes, feature flags, backwards compatibility, and how to roll back. Write "None." with the reason if the change needs none.
Example:
- `config.json` gains the field `sso`. Old files without it keep working; no migration needed.
-->

- {{migration or rollout step}}

## Risks

<!--
Technical risks, unverified assumptions, and dependencies on other teams or systems.
Example:
| The identity provider's token lifetime is unverified | Refresh logic may fire too late | Read the lifetime from the token, not from config |
-->

| Risk | Impact | Mitigation |
|---|---|---|
| {{risk}} | {{impact}} | {{mitigation}} |

## Deviations

<!--
Filled in by implement: one entry per deviation from this plan, with the date, what changed, and why. Keep "None." while planning.
Example:
- 2026-10-20 – D-001 changed: refresh window raised to 120 seconds, because the identity provider's clock skew is up to 90 seconds.
-->

- None.
