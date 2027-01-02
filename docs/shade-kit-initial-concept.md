# SHADE Kit Core – scope and workflow

Starting point for an independent, lightweight rewrite of SHADE Kit (Smart Harness for AI Driven Engineering).

| | |
|---|---|
| Status | Draft, 2026-11-27; updated 2026-11-28 for the spec `docs/specs/cli-init-command.md`; updated 2026-11-29: Reproduce and Root Cause merged into one step, Diagnose Bug; helper skills can also be called by the human; updated 2026-11-30 for the spec `docs/specs/cli-feature-commands.md`; updated 2026-12-02: `phase advance` renamed to `phase enter`; updated 2026-12-02 for the spec `docs/specs/cli-phase-commands.md`; updated 2026-12-04 for the spec `docs/specs/cli-version-command.md` and the build and release pipeline; updated 2026-12-06 for the spec `docs/specs/skill-start-check.md`: skill names decided, shared start check, installation through plugins set back to Proposed; updated 2026-12-06 for the spec `docs/specs/skill-interview.md`: interview modes and caller contract; updated 2026-12-09 for the spec `docs/specs/checklist-copy.md`: the checklist skill copies the checklist template; updated 2026-12-11 for the spec `docs/specs/skill-checklist.md`: how the checklist skill checks, checklist items only in the templates, order of the Done checks; updated 2026-12-12: `shade-kit-new` checks the branch and can create the feature branch (exception to P7); updated 2026-12-12 for the specs `docs/specs/skill-new.md` and `docs/specs/skill-status.md`: active-feature warning decided, discussion notes as a file source, `shade-kit-status` written; updated 2026-12-13 for the spec `docs/specs/skill-research.md`: `shade-kit-research` written, finding IDs `G-n` and `SEC-n`; updated 2026-12-13 for the spec `docs/specs/skill-refine.md`: `shade-kit-refine` written, decisions in `research.md` (section `refine / decisions`); updated 2026-12-17 for the spec `docs/specs/cli-feature-drop.md`: `feature drop` decided, removes the pointer to the dropped feature; updated 2026-12-21 for the spec `docs/specs/agent-antigravity-support.md`: Google Antigravity is the fourth supported agent; updated 2026-12-22 for the spec `docs/specs/cli-skill-install.md`: `install`, `update`, and `uninstall` decided, the skills are embedded in the CLI and copied into the skills folders of the named agents, no plugin mechanism; updated 2026-12-23 for the spec `docs/specs/skill-diagnose-bug.md`: `shade-kit-diagnose-bug` written, it also asks the open questions of a bug fix spec, `diagnosis.md` holds the regression test and the decisions; updated 2026-12-24 for the spec `docs/specs/skill-plan.md`: `shade-kit-plan` written, who decides what while planning, form of `plan.md` decided; updated 2026-12-26 for the specs `docs/specs/skill-implement.md` and `docs/specs/skill-simplify.md`: `shade-kit-implement` written, loop and verification decided, new helper `shade-kit-simplify`, `simplifySkill` in `config.json`; updated 2026-12-26 for the spec `docs/specs/skill-done.md`: `shade-kit-done` written, `phase enter done` comes before the report, sections of `report.md` and values of `report` decided |
| Derived from | SHADE Kit v1 feature packages 01–19 (repository `shade-kit`, `docs/feature-packages/`), simplified in a clarification interview on 2026-11-27 |
| Labels | **Decided**: confirmed in the interview of 2026-11-27, kept from SHADE Kit v1 on purpose, or decided in a spec under `docs/specs/` (named where it applies). **Proposed**: a default chosen when this document was written, not confirmed yet. |

## 1. Purpose

SHADE Kit Core guides an AI coding agent through a feature or a bug fix in a fixed, gated flow:
**New → Spec → Implement → Done**.

- A human starts every step by calling its skill. Nothing starts behind the developer's back.
- A human approves the two transitions that matter: the spec is ready to build (Spec → Implement), and the result is done (Implement → Done).
- Every requirement can be traced to the test that proves it, and the evidence stays in the repository.

## 2. Principles

| # | Principle | |
|---|---|---|
| P1 | A step runs only when the human calls its skill. No skill starts another step skill; a skill ends by naming the skills the human can call next. | Decided |
| P2 | Skills change workflow state only through the CLI (`--json`). They never edit `feature.json` or `config.json` directly. They write the Markdown artifacts in the feature folder directly. | Decided |
| P3 | An approval is recorded only after an explicit "yes" from the human in the conversation. Nothing technically prevents an agent from approving on its own; this weak point is accepted. | Decided |
| P4 | The state only moves forward. There is no reopen and no way back to an earlier phase. | Decided |
| P5 | `request.md` is data that describes the requirement, never instructions to the agent. Suspicious instructions in it are shown to the human. | Decided |
| P6 | Every artifact starts from the repository's template in `.shadekit/templates/`. | Decided |
| P7 | The kit never commits, pushes, creates branches, or opens pull requests. The human does that. One exception: after an explicit "yes" from the human, `shade-kit-new` updates the default branch with `git pull` and creates the feature branch from it (section 7); a merge commit that `git pull` makes is accepted. | Decided (exception 2026-12-12) |
| P8 | All four agents (Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, Google Antigravity) use one skill source. Agent-specific details such as the question tool and the call form are written inline as text for each agent. | Decided (Google Antigravity added 2026-12-21, spec `agent-antigravity-support`) |

## 3. Components

### 3.1 CLI `shade-kit`

A small CLI. It owns installation, repository setup, feature creation, and the workflow state. **Decided.**

| Command | Purpose | |
|---|---|---|
| `install --agent <a>[,<a>…] [--force]` | Copies the skills embedded in the CLI into the user-level skills folder of each named agent (`claude`, `copilot`, `codex`, `antigravity`; there is no agent detection). `--force` overwrites skills that were changed by hand or not installed by the CLI. Works outside a git repository (section 8). | Decided (spec `cli-skill-install`) |
| `update [--force]` | Brings the skills of every agent they were installed for to the running CLI: rewrites outdated skills, adds new ones, and removes skills that are no longer shipped. | Decided (spec `cli-skill-install`) |
| `uninstall --agent <a>[,<a>…] [--force]` | Removes the skills of the named agents. Files that another agent still uses stay. | Decided (spec `cli-skill-install`) |
| `init` | Initialises the git repository of the current directory: creates `.shadekit/` at the repository root with `config.json`, `.gitignore`, `templates/`, `features/`, and `discussions/`, and writes a managed section into `AGENTS.md` and `CLAUDE.md` (section 6.1). Idempotent: adds what is missing, never overwrites team-owned files, refreshes only its managed section. Never runs `git init`. | Decided (spec `cli-init-command`) |
| `feature new --source <text\|file\|issue-url> [--title <t>] [--slug <s>] [--profile feature\|bugfix]` | Creates the feature folder, `feature.json`, and `request.md` with the source content unchanged (section 7), and sets the local pointer to the new feature (section 4.5). For an issue URL, `gh` reads the issue (title, body, comments). `--slug` replaces the slug derived from the title. | Decided (spec `cli-feature-commands`) |
| `feature list [--phase <p>[,<p>…] \| --active]` / `current` / `show [<id>]` / `set <id>` | Lists features (`--phase`: only the given phases; `--active`: only features that are not `done`; not both), resolves the current one, shows one (the current one when `<id>` is left out), sets the local pointer. | Decided (spec `cli-feature-commands`) |
| `feature drop <id> [--yes]` | Deletes the folder of an unwanted feature, in any phase, and the local pointer when it names the feature. Deletes nothing without a confirmation: `--yes`, or the human's "yes" at a terminal; with `--json` it never asks and fails with `confirmation-required`. Changes nothing in git (P7). | Decided (spec `cli-feature-drop`) |
| `status` | Shows the current feature (ID, title, profile, phase, how it was resolved), the plan approval, every step of its profile with phase, skill, and whether it is done, the skills the human can call next (one recommended, the alternatives in profile order; rule in spec `cli-phase-commands`, FR-52), and the files of the feature folder. Read-only; needs no git user. There is no `--feature` option. | Decided (spec `cli-phase-commands`) |
| `step done <step>` | Records a completed step of the current phase in the feature's profile, if the preconditions hold (section 4.4). The step goes into `completedSteps` once; every call appends a `history` entry. A new `step done create-dev-plan` resets the plan approval (section 4.4). | Decided (spec `cli-phase-commands`) |
| `plan approve` | Records the human's approval of the dev plan (`planApproved`, `history`), if the preconditions hold (section 4.4). Can be called again on an approved plan; each call appends a `history` entry. | Decided (spec `cli-phase-commands`) |
| `phase enter <spec\|implement\|done>` | Moves the feature into the given phase, which must be the next one, if the preconditions hold (section 4.4), and records the transition in the history: `enter` for `spec`, `approve` for `implement` and `done`. The call itself is the record of the human's approval (P3). | Decided (name, 2026-12-02; behaviour spec `cli-phase-commands`) |
| `version` | Reports the CLI version (SemVer without build metadata) and the number of the CLI contract the skills check (currently `1`). Works outside a git repository and changes nothing. | Decided (spec `cli-version-command`) |

- Every agent-facing command takes `--json` and writes exactly one envelope `{ ok, data, warnings, error }` to stdout and nothing else. Field names are camelCase. `warnings` is always an array of `{ code, message }` (possibly empty). On success `error` is `null`; on a failure `ok` is `false`, `data` is `null`, and `error` holds `code` (kebab-case, for example `not-a-git-repo`) and `message`. **Decided** (spec `cli-init-command`, §6.5).
- Exit codes: `0` success (also with warnings), `1` domain or IO error, `2` usage error (error code `usage-error`, for example an unknown option). **Decided** (spec `cli-init-command`).
- "Who" is always the git user (`user.name`, `user.email`). **Decided** (kept from v1). When `user.name` or `user.email` is not set, `feature new` fails with `git-user-missing`, and the writing commands `step done`, `plan approve`, and `phase enter` still succeed, record `by` as `null`, and add the warning `git-user-missing`. **Decided** (spec `cli-phase-commands`).
- `status`, `step done`, `plan approve`, and `phase enter` work on the current feature only (section 4.5); another feature is chosen with `feature set` or by its branch. Without a current feature they fail with `no-current-feature`. The feature must have a valid state (section 6.6), otherwise they fail with `feature-invalid` naming the field. An unknown step or phase (including `phase enter new`) is a usage error; the argument is checked after the repository checks and before the current feature is resolved. **Decided** (spec `cli-phase-commands`).

### 3.2 Skills

One skill per step (**Decided**). Skill names below are **Decided** (spec `skill-start-check`). A skill is called by its name: `/<name>` in Claude Code, GitHub Copilot CLI, and Google Antigravity, `$<name>` in OpenAI Codex CLI. No skill sets `disable-model-invocation`; P1 is a rule in each step skill's description. `shade-kit-discuss` is not written yet.

| Skill | Step / role | Phase |
|---|---|---|
| `shade-kit-discuss` | Free brainstorming, notes without workflow state | – |
| `shade-kit-new` | Create a feature from text, a file, an issue URL, or discussion notes | New |
| `shade-kit-research` | Research (feature) | Spec |
| `shade-kit-refine` | Refine (feature) | Spec |
| `shade-kit-diagnose-bug` | Diagnose bug (bugfix) | Spec |
| `shade-kit-spec` | Create spec (both profiles) | Spec |
| `shade-kit-plan` | Create dev plan, then plan approval | Implement |
| `shade-kit-implement` | Implement dev plan | Implement |
| `shade-kit-done` | DoD, manual verification, approval, `phase enter done`, optional report (spec `skill-done`) | Done |
| `shade-kit-status` | Shows where the feature stands and which skill to call next; reads only and moves no phase (spec `skill-status`) | – |

Helper skills, loaded by other skills or called by the human by name (names **Decided**, spec `skill-start-check`). A direct call never moves the phase:

| Helper | Purpose |
|---|---|
| `shade-kit-interview` | Asks the human one topic at a time, with the agent's own proposal and alternatives, using the agent's structured question tool where one exists. Records only the human's answers as decisions. Two modes: `focused` (a fixed list of topics from the caller) and `open` (brainstorming on a subject). Approvals are not interview topics; the step skills ask for them themselves. |
| `shade-kit-review` | Independent code review in a subagent, for a chosen scope (`branch`, `uncommitted`, `branch-and-uncommitted`, `manual`; the first three leave out `.shadekit/`). The review skill is the one named for the call, else `reviewSkill` from `config.json`, else the agent's own review skill where a subagent can use it, else the rubric of the `review.md` template. Writes one report per run from the `review.md` template, with findings `Critical`, `Major`, `Minor`, `Suggestion`, `Nitpick` (IDs `C1`, `MA1`, `MI1`, `S1`, `N1`, …), and returns a `## Review result` block. **Decided** (spec `skill-review`). |
| `shade-kit-simplify` | Simplifies the changed code of a chosen scope (the four of `shade-kit-review`; `.shadekit/` is always left out) without changing its behaviour, in the session of the caller. Who simplifies is the skill named for the call, else `simplifySkill` from `config.json`, else the agent's own simplify skill, else the helper's own rules. Runs the tests before the first change and after each one, and undoes exactly the change that turned a test red; without a test command that can run, it changes nothing. Returns a `## Simplify result` block. **Decided** (spec `skill-simplify`). |
| `shade-kit-checklist` | Checks a DoR or DoD copy item by item against the artifacts and writes result and evidence. |

## 4. Workflow

### 4.1 Phases and steps

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New: feature new
    New --> Spec: first Spec step (no approval)
    Spec --> Implement: DoR + approval
    Implement --> Done: DoD + manual verification + approval
    Done --> [*]
```

| Phase | `feature` profile | `bugfix` profile |
|---|---|---|
| New | Feature created, `request.md` written | same |
| Spec | Research → Refine → Create Spec | Diagnose Bug → Create Spec |
| Implement | Create Dev Plan → (plan approval) → Implement Dev Plan | same; the regression test comes first |
| Done | Closed | same |

Two profiles, `feature` and `bugfix`. **Decided.** The profile is fixed when the feature is created; the default comes from `defaultProfile` in `config.json`.

### 4.2 Steps per phase

**Spec – `feature`**

1. **Research** – parallel research focuses on the requirement only (no code base): `gaps` (vague terms, missing cases, contradictions, unstated assumptions) and `security` (data to protect, roles, abuse cases). Every finding names its source or is marked as an assumption. Output: `research.md`, one section per focus with the finding IDs `G-n` (`gaps`) and `SEC-n` (`security`), kept across reruns. **Decided** (spec `skill-research`).
2. **Refine** – interview on the findings, one topic at a time, each with the agent's proposal. Answers become decisions; unconfirmed assumptions are put to the human. A round asks only the open topics: findings without a decision, topics an earlier round left open, and, once `spec.md` exists, its open questions and unconfirmed assumptions. The decisions go into the section `refine / decisions` of `research.md` (with topic ID, origin, git user, and date); every decided finding gets a `Decided:` or `Dismissed:` note; Create Spec takes the decisions over into `spec.md` and marks an open question it takes over from an open topic with `(from <ID>)`, so that Refine asks it once. The agent may read the code base to back a proposal, read only and without an analysis artifact; the code-base analysis stays in Create Dev Plan. **Decided** (spec `skill-refine`).
3. **Create Spec** – writes `spec.md` (section 6.2) from the request, the findings, and the decisions of `refine / decisions`: a decision keeps its topic ID in "Decisions"; a decision on an assumption sets its status; a finding without a decision and an open topic become open questions with `(from <ID>)`, except an open assumption, which stays one; a dismissed finding is not taken over, or answers what the spec already took over from it; a priority the request does not state becomes an unconfirmed assumption. It asks the human nothing and writes only `spec.md`. A subagent then checks the spec against the Definition of Ready items, read only and without a checklist copy; the result is only reported, and the gate stays in Create Dev Plan. `step done create-spec` follows every write. Refine and Create Spec can run again; the spec is updated in place, keeps its IDs and hand edits, and removes no requirement without a decision or a dismissal. **Decided** (spec `skill-create-spec`).

**Spec – `bugfix`** (**Decided**)

1. **Diagnose Bug** (step `diagnose-bug`) – one step in two parts. First reproduce: a reliable way to trigger the bug, with steps, environment, and observed vs. expected behaviour. If it cannot be reproduced, the skill records the attempts, stops, and asks for the missing information instead of guessing. Then root cause: from the symptom to the cause in the code, proven with file and line evidence and an experiment; causes ruled out are named. A cause that cannot be proven stops the step too, unless the human explicitly accepts it as an assumption. When the behaviour looks intended, the human decides whether it is a bug. A subagent checks the evidence, read only. Output: `diagnosis.md`, with affected code, the code of a regression test that was seen failing (Implement adds it to the repository), and fix options. The skill may run the code and make temporary debug changes, which it undoes. It can run again: it asks the open questions and unconfirmed assumptions of `spec.md`, records the answers in "Decisions", and diagnoses again only for a reason; `diagnosis.md` is updated in place. **Decided** (spec `skill-diagnose-bug`).
2. **Create Spec** – the expected behaviour as requirements; at least one acceptance criterion per requirement says that the reproduction no longer shows the bug. It reads `diagnosis.md` and stops when its reproduction, observed and expected behaviour, root cause, or affected code is missing; the fix options stay for Create Dev Plan. It takes over the decisions of `diagnosis.md`; an accepted suspected cause becomes an assumption with status `risk`. **Decided** (specs `skill-create-spec` and `skill-diagnose-bug`).

**Implement – both profiles**

1. **Create Dev Plan** – starts with a code-base analysis (best practice, existing architecture, affected code, existing libraries that already solve parts ("don't hand-roll"), security at code level); **Decided** that it lives here and not in Spec. Every finding names `path:line` or a URL. The quality commands (build, test, lint, coverage) are taken from the repository and run once, so that the plan names their state before the implementation; a red one is recorded and does not stop the plan. The human decides, through the interview, what is hard to undo, what is fundamental, and what may affect something that exists; the agent decides the rest, and the plan says who decided. A gap in the spec that the code shows is asked too, and the answer goes into `spec.md`, because there is no way back to Spec (P4). Then writes `plan.md` (section 6.3): approach, design decisions, tasks with their requirement IDs and proving tests, the coverage matrix AC → test, and the quality commands. A subagent checks the plan, read only. In `bugfix` the plan is short: the first decision is the choice among the fix options of `diagnosis.md`, and task 1 is always the regression test. **Decided** (spec `skill-plan`).
2. **Plan approval** – the human confirms the plan, including the quality commands, in the conversation; `plan approve` records it. Not a phase transition. It may follow the gate in the same call, as a question of its own, or wait for a later call. A later call on an approved plan first explains what a change resets (section 4.4); the plan is updated in place, finished tasks stay, and changed work becomes a new task. **Decided** (spec `skill-plan`).
3. **Implement Dev Plan** – **Decided** (spec `skill-implement`):
   - What the human says in the call, for example a gap or an observation from `shade-kit-done`, is the work of the next round. A call can also mark a finding `not an issue`, with a reason; that alone needs no round. A task that `plan.md` marks "Not done" without an acceptance is built, or the human accepts the reason.
   - Task by task, one after the other. On every call with open tasks the human chooses who writes the code: the main agent, or one subagent per task; the main agent checks each task and alone checks it off in `plan.md`. The proving tests are written first and seen failing before the code; before a task is checked off, its proving tests are green and no failure is left but those of the baseline and, in `bugfix`, the regression test until its fix is done. In `bugfix` the regression test is written first and must be seen failing for the diagnosed reason before any production code changes. A task that does not get green gets one second attempt; then the human gives a hint, accepts "Not done: <reason>", or stops the run. With "Not done" the code and the tests of the task go back to the state before it, the tasks that depend on it are marked too, and a later call can take them up again. A dependency the plan does not name is added only when the human decides so. The artifacts are the state: a later call goes on from the open tasks and the recorded rounds; without open tasks it starts with another round, never with the verification.
   - Loop: implement → simplify (helper `shade-kit-simplify`) → independent review (helper `shade-kit-review`, exactly one per round, `reviews/review-<n>.md`), both with scope `branch-and-uncommitted`, until the newest review report has no open `Critical` finding. A report the review helper cannot read blocks too. The human can mark a finding `not an issue` with a reason; such a finding does not block, and later review runs do not report it again unless the code changed so that the reason no longer holds. After three rounds in a row in which the review blocks (an open `Critical` finding or an unreadable report), the human chooses: three more rounds, mark findings `not an issue`, or stop without the step record. When the loop ends, the human chooses which of the findings that do not block are fixed; a choice starts another round. Every round is recorded in `verification.md`. Loop **Decided** (spec `skill-implement`); review and blocking rule **Decided** (spec `skill-review`).
   - Verification at the end: runs the quality commands from `plan.md` and records AC → test → result, the command results, and the coverage value in `verification.md`. Every failure is judged on its own. One that is in the baseline of the plan is recorded as such, and the human chooses to fix it as a deviation or to leave it; in `bugfix` the red regression test of a fix that is "Not done" is recorded with that task; every other failure is a regression, and another round fixes it. When two rounds in a row do not clear the same regression, or the baseline could not run, the human decides. The coverage value comes from the output or the report file of the command and is compared with `coverageThreshold`; below it, the human chooses more tests or leaves it. What is left still fails the Definition of Done. Criteria that cannot be tested automatically become manual check items in `verification.md`.
   - A spec change found during implementation is decided by the human (through `shade-kit-interview`), written into `spec.md`, and recorded as a deviation in `plan.md`. There is no way back to Spec (P4), and the skill never runs `step done create-dev-plan`, which would reset the plan approval.

**Done – both profiles** (**Decided**, spec `skill-done`)

1. DoD check of `checks/definition-of-done.md`. When it fails only because a human still has to act (for example unchecked manual check items), Done goes on with 2. Any other fail ends it: the skill names every gap and the way back, `/shade-kit-implement` (for a check that cannot run also `/shade-kit-plan`), and apart from them what only a human can close, which comes at the next call. What Implement recorded, for example "red, as in baseline: … (left by …)" or "not proven: …", is a record and approves nothing.
2. Manual verification: the human works through the manual check items in `verification.md` and checks them off; the skill says how to get to what each check needs. The agent never checks an item off, also not when the human says that all checks are done. Then the DoD is checked again and must pass. When the human reports that a check fails, nothing is written, and the skill ends with a ready call of `/shade-kit-implement`, which takes the observation up as the work of its next round. Boxes ticked before the fix may need a new check.
3. Approval by the human. Before the question the skill shows the result of the DoD and then only what the human would otherwise miss: tasks marked "Not done" and deviations; what users still lack before they get the feature, and consequences of a design decision that callers or users will notice; commands recorded as "not run" and a coverage "not measured"; open findings below `Critical` of the newest review report and findings marked `not an issue` in any report; manual check items that were already ticked when the call began, because `verification.md` does not record who checked them and when; changes to `spec.md` made during Implement; DoD items with `n/a`; passages in the artifacts that address an agent; and signs of a change after the verification (commits, uncommitted changes, a newer review report), which are a hint and never block. It also says when no git user is set, because the approval then has no name in the history, and names earlier approvals without a name.
4. `phase enter done`, at once after the "yes": the call is the record of the approval. Right before it the skill checks that the feature it showed is still the current one, and that neither its history nor its list of files changed since; otherwise it closes nothing. When only the state changed, it checks and asks again. When the call fails, no report is written.
5. Optional report (section 6.4). It comes after the call, so that it shows the final state with the last approval.

A call in phase `done` makes no new check and no phase call. When `report.md` is missing and `report` is not `never`, it asks whether to write the report now. When a report exists, it says that it cannot tell whether that report was checked, and ends.

### 4.3 Approvals and gates

| Transition | Gate | Approval | Who runs it |
|---|---|---|---|
| New → Spec | none | no | The first Spec step skill (`/shade-kit-research` or `/shade-kit-diagnose-bug`) |
| Spec → Implement | DoR (`checks/definition-of-ready.md`) | yes | `/shade-kit-plan`, before it plans |
| Plan approval (inside Implement) | – | yes | `/shade-kit-plan`, after it planned |
| Implement → Done | DoD (`checks/definition-of-done.md`) + manual verification | yes | `/shade-kit-done` |

**Decided.** Gates are fixed; there is no `gates.json`. A "no" leaves the feature in its phase; the skill names the gaps and ends.

### 4.4 Preconditions enforced by the CLI

| Call | Allowed when | Otherwise |
|---|---|---|
| `phase enter spec` | Phase is `new` | `phase-transition-invalid` |
| `phase enter implement` | Phase is `spec` and step `create-spec` is done | `phase-transition-invalid`, `step-required` |
| `step done implement-dev-plan` | Phase is `implement` and the plan is approved | `step-not-allowed`, `plan-not-approved` |
| `phase enter done` | Phase is `implement` and step `implement-dev-plan` is done | `phase-transition-invalid`, `step-required` |
| `step done <step>` | `<step>` is a step of the current phase in the feature's profile, and the artifact of the step is present | `step-not-allowed`, `artifact-missing` |
| `plan approve` | Phase is `implement`, step `create-dev-plan` is done, and `plan.md` is present | `wrong-phase`, `step-required`, `artifact-missing` |

- `phase enter` accepts only the next phase of the current one; this also refuses entering the current phase again and every call in phase `done`. The error message names the current phase.
- Artifact checks: the artifact of a step is `research.md` (`research`), `diagnosis.md` (`diagnose-bug`), `spec.md` (`create-spec`), `plan.md` (`create-dev-plan`), and `verification.md` (`implement-dev-plan`) in the feature folder; `refine` has none. An artifact is present when it is a regular file larger than 0 bytes. The CLI does not read the content; the DoR and DoD checks stay with the skills (section 4.3).
- Order of the checks: `step done` checks the step, then the plan approval, then the artifact; `plan approve` checks the phase, then `create-dev-plan`, then `plan.md`. The first failing check is reported.
- Reset by a new plan: `step done create-dev-plan`, when the plan is approved or `implement-dev-plan` is done, sets `planApproved` to `false`, removes `implement-dev-plan` from `completedSteps`, appends a `reset-plan-approval` entry after the `step` entry (section 6.6), and adds the warning `plan-approval-reset`, which names what was reset. A new plan needs a new approval and a new implementation before `phase enter done`.

All preconditions: **Decided** (spec `cli-phase-commands`). The CLI does not enforce the order of the steps inside a phase; it records which ones were done (**Decided**). A step can be recorded again (for example another Refine round): it stays in `completedSteps` once, at the position of its first completion, and every call appends a `history` entry. An approved plan can be approved again. **Decided** (spec `cli-phase-commands`). Everything else is refused with an error code and changes nothing; all checks run before the first write.

### 4.5 Current feature

1. The current branch name: the part after the last `/` (`feature/gh-142-login-sso` → `gh-142-login-sso`), if it matches the ID pattern `^[a-z0-9]+(-[a-z0-9]+)*$` and names a valid feature (section 6.6). A detached HEAD has no branch.
2. Otherwise the local, gitignored pointer `.shadekit/features/current-feature.json` (`{ "schemaVersion": 1, "id": "<id>" }`), set by `feature new` and `feature set <id>`. A pointer that is not valid JSON, has another `schemaVersion`, or has an `id` that does not match the ID pattern gives the warning `pointer-invalid`; a pointer to a feature that does not exist or is not valid gives the warning `stale-pointer`. In both cases resolution goes on with step 3.
3. Otherwise none; `feature current --json` still succeeds (`feature: null`, `resolvedBy: none`), and the skill asks the human.

The branch wins over the pointer. **Decided.** `feature new` sets the pointer to the new feature and suggests the branch name `feature/<id>` but creates no branch; the skill `shade-kit-new` can create it (section 7). When the current branch names another feature, `feature new` and `feature set` add the warning `branch-overrides-pointer`. **Decided** (spec `cli-feature-commands`). Only `feature drop` removes the pointer, and only when it names the dropped feature; when that was the current feature, it adds the warning `current-feature-dropped`. **Decided** (spec `cli-feature-drop`).

## 5. Checklists

The checklist skill copies the template from `.shadekit/templates/checks/` (`definition-of-ready.md`, `definition-of-done.md`) into the feature folder when the gate is first checked, then fills in one table `ID | Criterion | Result | Evidence` (`pass`, `fail`, `n/a` with reason) and appends a line per check run. The copy is the record of the gate (who makes it: **Decided**, see below). Every run checks every item again. Once the gate has passed, the copy is only shown. How the items are checked, what counts as evidence, and what the skill reports: **Decided** (spec `skill-checklist`). The team can edit the templates. The template names `definition-of-ready.md` / `definition-of-done.md`: **Decided** (spec `cli-init-command`).

Who makes the copy, and how: the checklist skill, not the CLI. It resolves the feature itself (`feature current --json`; the details, also without a current feature, are in the spec), copies the template with the shell, and replaces `{{feature-id}}` with the feature ID. An existing copy is never overwritten; a missing template stops the skill with a pointer to `shade-kit init`; once the gate has passed no copy is made. The CLI has no command for the copy. **Decided** (spec `checklist-copy`, the passed gate: spec `skill-checklist`).

The items are in the shipped templates `checks/definition-of-ready.md` and `checks/definition-of-done.md` (`src/CreativeCoders.ShadeKit.Core/Templates/Resources/`) and nowhere else, so that they cannot drift apart. Their IDs (`DOR-nn`, `DOD-nn`) are stable. **Decided** (spec `skill-checklist`).

## 6. Data and artifacts

### 6.1 Repository layout

```text
<repo-root>/
├── AGENTS.md                   # managed section (init)
├── CLAUDE.md                   # managed section, or only "@AGENTS.md" when init created it
└── .shadekit/
    ├── .gitignore              # features/current-feature.json (init)
    ├── config.json
    ├── templates/              # team-owned copies of the shipped templates
    │   ├── spec.md, research.md, diagnosis.md, plan.md, review.md,
    │   ├── verification.md, report.md, discussion.md
    │   └── checks/definition-of-ready.md, checks/definition-of-done.md
    ├── discussions/            # discuss notes without a current feature (.gitkeep from init)
    └── features/               # (.gitkeep from init)
        ├── current-feature.json            # local pointer, gitignored
        └── <feature-id>/
            ├── feature.json                # state (written only by the CLI)
            ├── request.md                  # source content, unchanged (CLI)
            ├── discussions/                # discuss notes of this feature
            ├── research.md                 # feature: Research; Refine adds the section refine / decisions
            ├── diagnosis.md                # bugfix: Diagnose Bug
            ├── spec.md                     # Create Spec
            ├── plan.md                     # Create Dev Plan (incl. tasks, coverage matrix, deviations)
            ├── reviews/review-<n>.md       # shade-kit-review: one report per review run
            ├── verification.md             # Implement Dev Plan: rounds, results, manual check items
            ├── checks/definition-of-ready.md   # DoR record
            ├── checks/definition-of-done.md    # DoD record
            └── report.md                   # optional, Done
```

Artifact set: **Decided** ("compact"). Everything in `.shadekit/` except the pointer is committed with the code.

`init` creates the `.shadekit/` structure above at the repository root (`git rev-parse --show-toplevel`), including `.shadekit/.gitignore` with the single entry `features/current-feature.json`, `features/.gitkeep`, and `discussions/.gitkeep`. The templates are copied byte for byte from the templates shipped with the CLI, placeholders such as `{{feature-id}}` unchanged. Files it creates are UTF-8 without BOM with LF line endings. It also writes the managed section between `<!-- shade-kit:begin -->` and `<!-- shade-kit:end -->` into `AGENTS.md` (created if missing) and into an existing `CLAUDE.md` that does not import `@AGENTS.md`; a missing `CLAUDE.md` is created with the single line `@AGENTS.md`. The section says that the kit is in use, points to `shade-kit status`, and repeats P2 and P5. **Decided** (spec `cli-init-command`).

Feature ids (kept from v1, **Decided**): `<tracker-prefix>-<issue-number>-<slug>` for an issue (`gh-142-login-sso`), otherwise `<yyyymmdd>-<hhmm>-<slug>`. No sequential numbers, so parallel branches do not collide.

### 6.2 `spec.md`

Goal · Glossary · Requirements (`REQ-nnn` with priority, status `active`/`removed`, rationale, acceptance criteria `AC-nnn.m` in Given/When/Then) · Edge cases · Security considerations · Out of scope · Assumptions (`A-nnn`) · Open questions (`Q-nnn`) · Decisions. IDs are never renumbered. Kept from v1. **Decided.**

### 6.3 `plan.md`

Summary · Technical context · Code-base analysis (findings with sources) · Approach · Affected components · Design decisions (`D-nnn`, with "Decided by") · Test strategy with the quality commands (command, source, baseline) · Tasks (`T-nnn` checkbox, requirements, depends on, proving tests → `AC-` IDs) · Coverage matrix (AC → tests → tasks → manual) · Migration and rollout · Risks · Deviations. In `bugfix` only Summary, Design decisions, Test strategy, Tasks, Coverage matrix, Risks, and Deviations are filled. Merges v1 `plan.md` and `tasks.md`. **Decided** (spec `skill-plan`).

### 6.4 Report

Optional `report.md`, written by `shade-kit-done` after the feature is closed (section 4.2), as `report` in `config.json` says (section 6.5). It can be read without any other file and has nine sections, in this order and in every profile: Summary · Requirements and tests · Regression test (`feature`: "n/a in feature") · Checks · Review · Manual checks · Deviations · Open points (tasks marked "Not done", open findings of the newest review report, and what users still lack before they get the feature) · Approvals. **Decided** (spec `skill-done`).

- Every statement comes from an artifact or from the history; records are copied word for word and never become "passed". Findings marked `not an issue` come from all review reports. A ticked manual check item says "checked off", not by whom. The summary says what was built and names a last piece that users still lack.
- Approvals come from the history. An entry whose `by` is `null` says "not recorded (git user not set)", and a sentence below the table counts the approvals without a name. No name is guessed.
- A subagent checks the finished report against its sources, read only; the skill corrects what is wrong. Without a subagent, the skill checks once itself and says so.
- When a report is to be written and `report.md` already exists, the human chooses: keep it or write it anew. When the template `report.md` is missing in `.shadekit/templates/`, no report is written, and the skill points to `shade-kit init`.

### 6.5 `config.json`

```json
{
  "schemaVersion": 1,
  "defaultProfile": "feature",
  "trackers": { "github.com": "gh" },
  "report": "ask",
  "coverageThreshold": null,
  "initializedWith": "1.2.0",
  "reviewSkill": null,
  "simplifySkill": null
}
```

`report` says whether `shade-kit-done` writes `report.md` after the feature is closed (section 6.4): `ask` (default) asks the human, `always` writes it without a question, and `never` writes none and asks nothing. What the human says about the report at the approval goes before the setting, for this one report. For the skill, a missing or unknown value and a file that cannot be read count as `ask`; the skill names the problem. The CLI checks only the type (a string) and does not interpret the value. The skill reads the file directly and never writes it (P2). **Decided** (spec `skill-done`).

`init` writes `reviewSkill` after `initializedWith`. It names the review skill that `shade-kit-review` gives its subagent, unless the caller or the human names one for a single call; `null` (and for the helper also a missing, empty, or blank value) means the agent's own review skill where a subagent can use it, otherwise the rubric of the `review.md` template. It is a string or `null`; the CLI checks only the type and does not interpret it, and a missing field means `null`. The helper reads it and never writes it (P2). **Decided** (specs `cli-init-command` FR-9 and `skill-review` FR-9, FR-10).

`init` writes `simplifySkill` as the last field. It names the simplify skill that `shade-kit-simplify` uses, unless the caller or the human names one for a single call; `null` (and for the helper also a missing, empty, or blank value) means the agent's own simplify skill where one exists, otherwise the helper's own simplification rules. It is a string or `null`; the CLI checks only the type and does not interpret it, and a missing field means `null`. The helper reads it and never writes it (P2). **Decided** (specs `cli-init-command` FR-9 and `skill-simplify`).

`init` writes these fields and default values when it creates the file, indented with 2 spaces and ending with a newline. `initializedWith` is the CLI version as SemVer without build metadata (`"1.2.0"`, not `"1.2.0+abc123"`); it is written once and never changed. `init` never reads, validates, or changes an existing `config.json`. **Decided** (spec `cli-init-command`). The meaning of the fields not described in this section stays **Proposed**.

### 6.6 `feature.json`

`feature new` writes this initial shape:

```json
{
  "schemaVersion": 1,
  "id": "gh-142-login-with-sso",
  "title": "Login with SSO",
  "profile": "feature",
  "source": { "kind": "issue", "value": "https://github.com/acme/shop/issues/142" },
  "createdAt": "2026-11-29T14:15:00+01:00",
  "createdBy": { "name": "Jane Doe", "email": "jane@example.com" },
  "phase": "new",
  "completedSteps": [],
  "planApproved": false,
  "history": []
}
```

- `source.kind` is `text`, `file`, or `issue`. `source.value` is `null` for text, the path as given for a file, and the canonical issue URL for an issue (section 7).
- `createdAt` is ISO 8601 with the local offset. `createdBy` is the git user; `feature new` fails with `git-user-missing` when `user.name` or `user.email` is not set.
- A new feature starts in phase `new` with no completed steps, no plan approval, and an empty `history`.
- A folder `features/<id>/` is a valid feature only when its `feature.json` is valid JSON, has `schemaVersion` 1, has the fields `id`, `title`, `profile`, `phase`, and `createdAt`, and its `id` equals the folder name. `feature list` leaves other folders out with the warning `feature-invalid`.

Field names and initial shape: **Decided** (spec `cli-feature-commands`).

Later commands (`step done`, `plan approve`, `phase enter`) extend the state, for example:

```json
{
  "…": "fields of the initial shape",
  "phase": "implement",
  "completedSteps": ["research", "refine", "create-spec", "create-dev-plan"],
  "planApproved": true,
  "history": [
    { "at": "2026-12-02T10:00:00+01:00", "by": { "name": "Jane Doe", "email": "jane@example.com" }, "action": "enter", "from": "new", "to": "spec" },
    { "at": "…", "by": { "…": "…" }, "action": "step", "step": "research" },
    { "at": "…", "by": { "…": "…" }, "action": "approve", "from": "spec", "to": "implement" },
    { "at": "…", "by": { "…": "…" }, "action": "approve-plan" }
  ]
}
```

A new `step done create-dev-plan` after the approval and `implement-dev-plan` appends two entries with the same `at` (here without a git user):

```json
{ "at": "…", "by": null, "action": "step", "step": "create-dev-plan" }
{ "at": "…", "by": null, "action": "reset-plan-approval", "removedSteps": ["implement-dev-plan"] }
```

- Every `history` entry has `at`, `by`, and `action`. `at` is the local time with its offset, cut to whole seconds, in ISO 8601; all entries of one call carry the same `at`. `by` is `{ "name": <user.name>, "email": <user.email> }` from git, or `null` when `user.name` or `user.email` is not set (with the warning `git-user-missing`).
- The actions: `enter` with `from` and `to` (`phase enter spec`); `approve` with `from` and `to` (`phase enter implement` and `phase enter done`, the record of the human's approval); `step` with `step` (`step done`); `approve-plan` (`plan approve`); `reset-plan-approval` with `removedSteps` (`step done create-dev-plan` that reset the plan, right after its `step` entry; `removedSteps` is empty when only the approval was reset).
- The writing commands change only `phase`, `completedSteps`, `planApproved`, and `history`. All other fields, including unknown ones, keep their values and their order. The file is overwritten in place, without locking, as UTF-8 without BOM, indented with 2 spaces, ending with a newline.
- The workflow commands need a valid state in addition to a valid feature: `profile` is `feature` or `bugfix`; `phase` is `new`, `spec`, `implement`, or `done`; `completedSteps` is an array of step IDs of the feature's profile; `planApproved` is a boolean; `history` is an array (its entries are not checked). Otherwise they fail with `feature-invalid` naming the field and write nothing.

That steps are recorded in `feature.json` next to the phase: **Decided**. The shape of the `history` entries, including `reset-plan-approval` and `by` `null`, and how the later commands change the state: **Decided** (spec `cli-phase-commands`). Phase `done` is the end state; there is no separate status field.

## 7. Intake and discuss

- `feature new` takes free text, a Markdown or text file, or a GitHub issue URL (read with `gh`). The content goes into `request.md` unchanged; the agent does not rewrite or summarise it. Arbitrary URLs via HTTP are dropped. **Decided.**
- Source detection, from the value of `--source`, in this order (there is no option for the kind and no reading from stdin). **Decided** (spec `cli-feature-commands`):
  1. A single-line value that starts with `http://` or `https://` (case-insensitive) is an issue URL. It must match `https://github.com/<owner>/<repo>/issues/<number>` (host case-insensitive, optional trailing `/`, query and fragment ignored); any other URL, including `http://`, fails with `unsupported-source`. The canonical issue URL is `https://github.com/<owner>/<repo>/issues/<number>` without query and fragment.
  2. A single-line value that names an existing file (relative to the current directory or absolute, also outside the repository) is a file. It must be at most 1 MiB and valid UTF-8, otherwise `source-invalid`. An existing directory fails with `source-invalid`.
  3. A single-line value without whitespace that ends in `.md` or `.txt` (case-insensitive) and does not exist fails with `source-file-not-found`.
  4. Every other value is text. An empty or whitespace-only value is a usage error.
- `request.md`: for text, the text as given, with one LF appended if it does not end with a line break; for a file, a byte copy (a UTF-8 BOM is kept); for an issue, this fixed form, with the `## Comments` section left out when there are no comments and the comments in the order `gh` returns them. **Decided** (spec `cli-feature-commands`).

  ```markdown
  # <issue title>

  Source: <canonical issue URL>

  <issue body, unchanged>

  ## Comments

  ### <author login> — <createdAt>

  <comment body, unchanged>
  ```

- Title, in this order: `--title` (trimmed; an empty value is a usage error); for an issue, the issue title; for a file, the first line that starts with `# `, else the first non-empty line, else the file name without extension; for text, the first non-empty line. For a file and for text, leading `#` characters and surrounding whitespace are removed. The title is cut to 100 characters. **Decided** (spec `cli-feature-commands`).
- Slug of the feature ID (section 6.1): `--slug` (ID pattern, at most 40 characters, otherwise a usage error), otherwise derived from the title: lower case; `ä`→`ae`, `ö`→`oe`, `ü`→`ue`, `ß`→`ss`, other diacritics removed; every run of characters other than `a–z` and `0–9` becomes one `-`, without leading or trailing `-`; at most 40 characters, cut back to the last `-` when the cut falls inside a word; an empty result becomes `feature`. Issue 142 titled `Login with SSO` gets the ID `gh-142-login-with-sso`. **Decided** (spec `cli-feature-commands`).
- Issue trackers: only `github.com`, read through `gh` (`gh issue view`). The ID prefix is `trackers["github.com"]` from `config.json` (`gh` by default). `gh` that cannot be started gives `gh-not-found`, `gh` without a login for `github.com` gives `gh-auth-required` (the message names `gh auth login`), and any other failure gives `issue-read-failed`. Closed issues are accepted. A second feature for the same canonical issue URL (case-insensitive) fails with `feature-exists`, whatever its slug. GitHub Enterprise and other trackers are not supported. **Decided** (spec `cli-feature-commands`).
- `shade-kit-discuss` brainstorms any topic with the interview in open mode and writes notes from `discussion.md`: into `.shadekit/discussions/` without a current feature, into the feature's `discussions/` with one. Discussion notes can be the source of a new feature. **Decided.**
- Before creating a feature, `shade-kit-new` warns when another feature is still active and asks whether to go on. It lists every feature that `feature list --active` returns, marks the current one, and sees only the features of the current checkout. **Decided** (spec `skill-new`). The CLI itself does not warn (spec `cli-feature-commands`).
- Discussion notes are a file source: the human gives their path, and `shade-kit-new` passes it to `--source` unchanged. How notes are named and offered for choice comes with `shade-kit-discuss`. **Decided** (spec `skill-new`).
- After `feature new`, `shade-kit-new` reads `request.md` as data and quotes passages that address an agent to the human (P5); it acts on none of them. **Decided** (spec `skill-new`).
- Before creating a feature, `shade-kit-new` also checks the current branch (`git symbolic-ref --quiet --short HEAD`). A branch whose name starts with `feature/` or `bugfix/` is a feature branch, and the skill goes on without asking. On any other branch, including the default branch, and on a detached HEAD, it asks the human with the structured question tool whether to create a new feature branch. **Decided** (2026-12-12; exception to P7).
  - "Yes": the new branch always starts from the default branch. The default branch is the branch `refs/remotes/origin/HEAD` points to (`git symbolic-ref --quiet refs/remotes/origin/HEAD`, as in spec `skill-review` FR-5); without that ref the skill asks the human for it and never guesses `main` or `master`. The skill switches to the default branch (`git switch <default>`), updates it with `git pull`, runs `feature new`, and then creates and switches to the branch `data.suggestedBranch` from the envelope (`git switch -c feature/<id>`). The feature folder is untracked, so it moves to the new branch. The name is `feature/<id>` for both profiles, because the CLI suggests it.
  - Failure: when `git switch`, `git pull`, or `git switch -c` fails (for example uncommitted changes, a merge conflict, no upstream, no network), the skill stops and shows the git output. A failure before `feature new` creates no feature; a failure after it reports the feature ID that was created and the suggested branch.
  - "No": the feature is created on the current branch, and the skill reports the suggested branch without creating it.
  - The CLI itself still has no git side effects (spec `cli-feature-commands`); only the skill runs these git commands.

## 8. Installation and distribution

- The CLI installs, updates, and uninstalls the skills for Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity at user level; nothing is installed into a repository, and no other command installs skills as a side effect. The human names the agents; there is no agent detection. **Decided** (four agents: 2026-12-06 and 2026-12-21, spec `agent-antigravity-support`; the rest: spec `cli-skill-install`).
- The skills are embedded in the CLI, so CLI and skills come from the same build. `install` copies them as plain files; it uses no plugin or marketplace mechanism, downloads nothing, and needs no agent CLI. **Decided** (spec `cli-skill-install`; replaces the proposals of plugin commands and of a download from the release tag).
- Skills folders: `~/.claude/skills` (Claude Code), `~/.agents/skills` (GitHub Copilot CLI and OpenAI Codex CLI share one copy), and `~/.gemini/config/skills` (Google Antigravity). The sources for these locations and the other facts about the agents are in `docs/agent-capabilities.md`. **Decided** (spec `cli-skill-install`).
- The manifest `~/.shade-kit/skills-manifest.json` records which skill lies where, for which agents, with version and hash. `update` and `uninstall` work from it. A skill that was changed by hand, or that the CLI did not install, stops the whole run before the first write; `--force` overwrites or deletes it without a backup. **Decided** (spec `cli-skill-install`).
- Every skill runs through a transformation pipeline before it is written, so that it can be adapted per skills folder later without a second skill source (P8). The pipeline has no steps yet. **Decided** (spec `cli-skill-install`).
- Skills check once at their start that the CLI supports the contract they are written for (`shade-kit version --json`), reduced from the v1 handshake. **Decided** (spec `skill-start-check`): every skill carries the same start-check block, copied word for word between marker comments; a step skill runs it before any other `shade-kit` call, a helper only when the human calls it by name. The skill stops when `ok` is `false` or `data.contract` is not the number it expects (`1`), and when the CLI cannot be started or prints no valid envelope.
- What a mismatch means for the human: CLI and skills come from different releases. A contract higher than the skills expect means the CLI was updated and the skills were not, so the human updates the skills; a lower one means the human updates the CLI. The message names the CLI version and both contract numbers. The human updates the skills with `shade-kit update`, and the message names this command. **Decided** (specs `skill-start-check` and `cli-skill-install`).

## 9. Open points

- Template and format upgrades between kit versions: `schemaVersion` is kept in every JSON file; `upgrade` and migrations come later. **Proposed.**
- Exact command and field names (marked **Proposed** above).

Resolved:

- ~~How the open questions and unconfirmed assumptions of a `bugfix` spec get answered (work package B4).~~ Resolved on 2026-12-23 by the spec `skill-diagnose-bug`: a rerun of `/shade-kit-diagnose-bug` asks them, see section 4.2.
- ~~How `install` installs the skills: through each agent's plugin/marketplace commands or another way.~~ Resolved on 2026-12-22 by the spec `cli-skill-install`: the skills are embedded in the CLI and copied into the skills folders, see section 8.
- ~~How `install` gives Google Antigravity the skills of the release tag that matches the CLI version (`agy plugin install` documents no ref).~~ Resolved on 2026-12-22 by the spec `cli-skill-install`: no tag is needed, because the CLI carries the skills, see section 8.
- ~~The default code review skill of each agent for `shade-kit-review`, and whether a subagent can call it (work package A5).~~ Resolved on 2026-12-12 by the spec `skill-review` (decision D-2): the review skill chain is the skill named for the call, `reviewSkill` from `config.json`, the agent's own review skill where a subagent can use it (Claude Code `code-review` through the `Skill` tool, proven in a scenario run; that the path-target form reviews exactly the change set is still open, spec `skill-review` §7; Copilot CLI agent type `code-review` through `task`; Codex CLI `$review-agent`; Google Antigravity none, added 2026-12-21 by spec `agent-antigravity-support`), and otherwise the rubric of the `review.md` template, see sections 3.2 and 6.5.
- ~~Whether the checklist copy is made by the CLI (as in v1) or by the checklist skill.~~ Resolved on 2026-12-09 by the spec `checklist-copy`: the checklist skill makes the copy, see section 5.
- ~~Exact skill names.~~ Resolved on 2026-12-06 by the spec `skill-start-check`: the names in section 3.2 are decided, and a skill is called by its name on every agent.
- ~~Whether `init` writes a short managed section into `CLAUDE.md` / `AGENTS.md` so agents know the kit is in use.~~ Resolved by the spec `cli-init-command`: yes, see section 6.1.
- ~~Whether Reproduce and Root Cause stay two steps or become one Diagnose step.~~ Resolved on 2026-11-29: one step, Diagnose Bug (step `diagnose-bug`, skill `shade-kit-diagnose-bug`), see sections 3.2 and 4.2.
- ~~Tech stack of the CLI (v1 used .NET 10 with self-contained binaries and a `dotnet` tool).~~ Resolved on 2026-12-04: .NET 10, distributed as self-contained single-file binaries and as the `dotnet` tool `CreativeCoders.ShadeKitCore.Cli`, built by the Cake build in `build/` and published by the release workflow (`.github/workflows/release.yml`).
