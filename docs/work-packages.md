# SHADE Kit Core – next work packages

| | |
|---|---|
| Status | Working list, 2026-12-06. Not binding; edit freely. |
| Source | `docs/shade-kit-initial-concept.md` (concept), README.md Roadmap, current state of `skills/` and `src/` |
| Size | Each package is meant to fit one pull request. Packages marked "split" name their follow-up PRs. |

## 1. Starting point

What exists, checked against the repository on 2026-12-06 (later entries name their own date):

- **FACT** (2026-12-22) `install`, `update`, and `uninstall` are implemented (C3 and C4, spec `cli-skill-install`). The
  skills are embedded in the CLI.
- **FACT** (2026-12-17) `feature drop` is implemented (C1, spec `cli-feature-drop`).
- **FACT** CLI commands `init`, `feature new|list|current|show|set`, `status`, `step done`, `plan approve`,
  `phase enter`, and `version` are implemented, each with a spec in `docs/specs/` and a report in
  `docs/implementation/` (except `version`, which has a spec only).
- **FACT** `version --json` reports contract `1` (`CliContract.Current`, spec `cli-version-command` FR-3).
- **FACT** (2026-12-12) The helpers `shade-kit-interview` (A2), `shade-kit-checklist` (A4), and `shade-kit-review`
  (A5) and the skills `shade-kit-new` and `shade-kit-status` (B1) are finished; the other 7 of the 12 skills in
  `skills/` are skeletons with `TODO` markers. Every skill has the shared start-check block (A1).
- **FACT** (2026-12-13) `shade-kit-research` (B2) is finished; 6 of the 12 skills in `skills/` are still skeletons.
- **FACT** (2026-12-13) `shade-kit-refine` (B3.1) is finished; 5 of the 12 skills in `skills/` are still skeletons.
- **FACT** (2026-12-15) `shade-kit-spec` (B3.2) is finished; 4 of the 12 skills in `skills/` are still skeletons.
- **FACT** (2026-12-23) `shade-kit-diagnose-bug` (B4) is finished; 3 of the 12 skills in `skills/` are still skeletons.
- **FACT** (2026-12-24) `shade-kit-plan` (B5) is finished; 2 of the 12 skills in `skills/` are still skeletons.
- **FACT** (2026-12-26) `shade-kit-implement` (B6) is finished, together with the new helper `shade-kit-simplify`; 1 of
  the 13 skills in `skills/` is still a skeleton (`shade-kit-done`).
- **FACT** (2026-12-26) `shade-kit-done` (B7) is finished; none of the 13 skills in `skills/` is a skeleton any more.
- **FACT** (2026-12-12) `shade-kit-discuss` (concept §3.2) does not exist yet.
- **FACT** (2026-12-26) No shipped template is marked "Skeleton template" any more. Final templates: `spec.md`,
  `plan.md`, `research.md`, `review.md` (A5), `diagnosis.md` (B4), `verification.md` (B6), `report.md` (B7),
  `discussion.md`, `checks/definition-of-ready.md`, `checks/definition-of-done.md`.
- **FACT** There is no plugin or marketplace manifest in the repository (no `.claude-plugin/`), and `install` needs
  none: the release ships `skills/` inside the CLI.
- **FACT** The checklist copy is decided (A3, 2026-12-09): `shade-kit-checklist` copies the template; the CLI has
  no command for it (spec `checklist-copy`).
- **FACT** `config.json` is read by `ShadeKitConfigReader`; `feature new` uses `defaultProfile` and `trackers`.
  `report` and `coverageThreshold` are not used by the CLI; the skills read them.
- **FACT** (2026-12-12) `init` writes `"reviewSkill": null` into `config.json`; `ShadeKitConfigReader`
  accepts a string or `null` and takes a missing field as `null` (spec `cli-init-command` FR-9). The CLI does not use
  it; `shade-kit-review` reads it (spec `skill-review` FR-10).
- **FACT** (2026-12-26) `init` writes `"simplifySkill": null` as the last field of `config.json`, after `reviewSkill`,
  with the same type check (spec `cli-init-command` FR-9). The CLI does not use it; `shade-kit-simplify` reads it (spec
  `skill-simplify` FR-8). `shade-kit-implement` reads `coverageThreshold` (spec `skill-implement` FR-30).
- **FACT** (2026-12-26) `shade-kit-done` reads `report` directly from `config.json` (spec `skill-done` FR-4, FR-16). The
  CLI checks only its type.

## 2. Cross-cutting notes

- **Templates are code.** They are embedded resources under `src/CreativeCoders.ShadeKit.Core/Templates/Resources/`
  that `init` copies to `.shadekit/templates/`. Changing a shipped template is a change in the Core project
  (build, tests, LF via `.gitattributes`), not only a docs change. A package that needs a template change makes it in
  the same PR.
- **Spec first.** Each skill package below starts with a spec in `docs/specs/<name>.md` (for example
  `skill-research.md`), like the CLI features did. The CLI calls table of a skill follows its spec (FR-72 of
  `cli-phase-commands` had left the tables as they were until then).
- **The approval TODOs are answered and gone.** The TODO "how the approval is passed to the CLI" was removed from
  `shade-kit-plan` by B5 and from `shade-kit-done` by B7. The answer is `cli-phase-commands` FR-44: the call `phase
  enter implement|done` itself is the record of the human's approval (P3). `plan approve` records the plan approval.
- **Skills are code too.** The Core project embeds every file of `skills/`, so a changed skill changes the CLI and
  reaches the agents with the next release and `shade-kit update`.
- **Skills are tested by the build only for their shape.** Since A1, unit tests read `skills/` and check the names, the
  shared start-check block, and the call forms (spec `skill-start-check`). Scenario tests in `tests/skills/` run by
  hand. Every skill PR still needs a manual walk-through
  against a scratch repository (`shade-kit init`, `feature new`, then the skill) and a manual reference check
  (template paths, step IDs, CLI calls, End and Used by lists).
- **Keep in sync** on every rename, merge, or new skill: concept §3.2/§4, the workflow table in README.md, the
  End and Used by lists of the other skills (CLAUDE.md, section Skills).
- **Agent facts:** question tool, subagents, call form, plugin format, and plugin/marketplace commands of Claude
  Code, GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity are in `docs/agent-capabilities.md` (A0,
  checked 2026-12-06; Google Antigravity on 2026-12-21). P8 notes and `install` build on that file, not on guesses.

## 3. Packages

Each package lists: goal, scope, decisions to make first, concept sources, done when, and dependencies.

### A. Foundations for the skills

#### A0 – Research: agent capabilities (Copilot CLI, Codex CLI)

- **Status:** done 2026-12-06. Result: `docs/agent-capabilities.md`. Decision: the first `install` covers all
  three agents (Claude Code, Copilot CLI, Codex CLI), see C3 and concept §8. Extended on 2026-12-21 by the spec
  `agent-antigravity-support`: Google Antigravity is the fourth agent, with its own column in
  `docs/agent-capabilities.md`, and the first `install` covers it too.
- **Goal:** facts for the P8 notes and for `install`, instead of guesses in every skill.
- **Scope:** for Claude Code, GitHub Copilot CLI, and OpenAI Codex CLI: skill location and format at user level,
  call form of a skill, structured question tool, subagent support, plugin/marketplace commands (install, update,
  list, remove), how a plugin is pinned to a git tag. Result as a short reference document, for example
  `docs/agent-capabilities.md`, with sources and the date checked.
- **Decisions:** which agents are in scope for the first `install` (proposal: Claude Code first).
- **Concept:** P8, §8.
- **Done when:** every cell of the capability table has a source or is marked "not supported".
- **Depends on:** –. No code; can run in parallel with everything else.

#### A1 – Final skill names and shared start check

- **Status:** done 2026-12-06. Spec `docs/specs/skill-start-check.md`, report
  `docs/implementation/skill-start-check.md`. Names decided; no plugin name, no `disable-model-invocation` (P1 stays
  a text rule); start-check block in all 11 skills; scenario tests for `shade-kit-new` and `shade-kit-checklist`.
- **Goal:** remove the two TODOs that every step skill carries, and freeze the names before anything is
  distributed (renaming an installed skill later needs a migration).
- **Scope:**
  - Move the skill names in concept §3.2 and the helper table from **Proposed** to **Decided** (including
    `shade-kit-discuss` and `shade-kit-status`).
  - Define one start-check block and copy it into every skill: `shade-kit version --json`, stop with a clear
    message when `ok` is `false` or `data.contract` is not `1`; then the skill-specific checks (current feature,
    phase, profile).
  - Decide how the block is shared. Skills are single files per agent, so the likely answer is "copied text with a
    marker comment", not an include.
  - Settle in concept §8 what a contract mismatch means for the human (update the CLI or the skills).
- **Decisions:** wording of the mismatch message; whether a skill also reports the CLI version; the plugin name
  together with the skill names (Claude Code calls a plugin skill `/<plugin>:<skill>`, Copilot CLI `/<skill>`,
  Codex CLI `$<skill>`); whether step skills set `disable-model-invocation` (never on helpers in Claude Code,
  `docs/agent-capabilities.md` §2.1).
- **Concept:** §3.2, §8, §9 ("exact command, skill, and field names"); spec `cli-version-command` §8.
- **Done when:** no skill has `TODO: expected contract version` or `TODO: shared start-check block`; concept
  §3.2 says Decided for the names.
- **Depends on:** –.

#### A2 – Helper `shade-kit-interview`

- **Status:** done 2026-12-08. Spec `docs/specs/skill-interview.md`, report
  `docs/implementation/skill-interview.md`. Modes `focused` and `open`; one result block with fixed headings;
  approvals stay in the step skills; plain-text form where no question tool is available; scenario tests for both
  modes and the contract mismatch.
- **Goal:** one reusable interview procedure for Refine, Plan (plan changes), and Discuss.
- **Scope:** one topic per question, each with the agent's own proposal and alternatives; only the human's
  answers become decisions; unconfirmed assumptions are put to the human. Modes `focused` (fixed topic list
  from the caller) and `open` (brainstorming for Discuss).
- **Decisions (resolved in the spec):** final mode names; output format to the caller (list in the
  conversation, or a section the caller writes); how a decision is identified (for example `D-nnn` in
  `spec.md`); P8 notes per agent from A0.
- **Concept:** §3.2 helper table, §4.2 Refine.
- **Done when:** the caller contract (input, output) is written so that B3.1, B5, and B8 can use it without changes.
- **Depends on:** A1, A0 for the Copilot/Codex notes.

#### A3 – Decision: who copies the checklist (concept §9)

- **Status:** done 2026-12-09. Spec `docs/specs/checklist-copy.md`, report `docs/implementation/checklist-copy.md`.
  The skill copies: shell copy of the team template, then `{{feature-id}}` replaced; an existing copy is never
  overwritten; a missing template stops with a pointer to `shade-kit init`; no copy in phase `done`. No CLI command,
  so A3b is not needed.
- **Goal:** close the open point that blocks the checklist, plan, and done skills.
- **Options:**
  - Skill copies the template (as proposed in §5): no CLI work, but the agent writes into `checks/` and could
    alter the copy.
  - CLI copies it (as in v1), for example `shade-kit check init <dor|dod> --json`: byte copy from
    `.shadekit/templates/checks/`, idempotent, refuses outside the right phase. Needs its own spec and code PR
    (A3b).
- **Scope:** decision in concept §5/§9; the checklist templates already use the actor-neutral wording "is copied
  into the feature folder", which must then be made concrete.
- **Done when:** §9 lists the point as resolved; if the CLI copies, spec A3b exists.
- **Depends on:** –.

#### A4 – Helper `shade-kit-checklist`

- **Status:** done 2026-12-11. Spec `docs/specs/skill-checklist.md`, report `docs/implementation/skill-checklist.md`.
  A subagent checks every item on every run, the helper writes the record; result block `## Checklist result` with
  `Waiting for`; after the gate the record is only shown; the templates are the only source of the items (DOD-10 new,
  DOR-10 extended); `shade-kit-done` steps 1–2 adjusted.
- **Goal:** check a DoR or DoD copy item by item and leave the record in the feature folder.
- **Scope:** the copy on the first check as fixed in spec `checklist-copy`; fill the table
  `ID | Criterion | Result | Evidence` with `pass`, `fail`, or `n/a` with reason; append one line per check run; report
  pass/fail and the open items to the caller. DoD item DOD-09 (manual checks) is only read, never ticked by the agent.
- **Decisions (resolved in the spec):** what counts as evidence; a rerun checks every item; after the gate the record
  is only shown; a template changed after the copy is ignored; item lists aligned, templates lead.
- **Concept:** §4.3, §5, §6.1 (`checks/`).
- **Done when:** the skill works for both gates and both profiles.
- **Depends on:** A1, A3.

#### A5 – Helper `shade-kit-review` and template `review.md`

- **Status:** done 2026-12-12. Spec `docs/specs/skill-review.md`, report `docs/implementation/skill-review.md`.
  Review skill chain (named for the call → `reviewSkill` → the agent's own review skill → template rubric); base of
  `branch` from `origin/HEAD`, asked in every run without it; `branch`, `uncommitted`, and `branch-and-uncommitted`
  leave out `.shadekit/`; do-not-repeat list of `not an issue` findings; `review.md` final with a readable core and a
  severity rubric; only an open `Critical` finding or an unreadable report blocks; result block `## Review result`;
  `init` writes `"reviewSkill": null`; scenario tests S1–S5. Chain step 3 on Claude Code (`code-review` through the
  `Skill` tool inside the subagent) is proven in the scenario runs S2 and S3 on 2026-12-12 (Claude Code 2.1.345), with
  the call form of that day; that the path-target form reviews exactly the change set is not yet proven (spec
  `skill-review` §7). Copilot CLI, Codex CLI, and Google Antigravity (added 2026-12-21; chain step 3 is none there)
  still need the manual walk-through.
- **Goal:** independent code review in a separate context, used by the Implement loop and called directly by the
  human. The result is one written review report per run.
- **Decided (2026-12-12):**
  - **Subagent.** The helper starts a subagent (Claude Code: Agent tool; Copilot CLI: `task` tool; Codex CLI:
    delegation requested in the skill text; `docs/agent-capabilities.md` row 6) and gives it only: the review
    skill to use, the scope, the report structure (`.shadekit/templates/review.md`), and the path of the report.
    It does not give the implementer's conclusions. The subagent writes the report; the helper reads it back and
    reports to the caller.
  - **Review skill.** Default: the agent's own code review skill (Claude Code, GitHub Copilot CLI, OpenAI Codex
    CLI). A team sets another one in the new `config.json` key `reviewSkill` (`null` = the agent's default); the
    caller or the human can name another one for a single call.
  - **Scope.** Four kinds: `branch` (the committed changes of the current branch against the default branch),
    `uncommitted` (staged, unstaged, and untracked changes), `branch-and-uncommitted` (both), and `manual`
    (files, folders, or a commit range named by the caller or the human). The caller passes the scope;
    `shade-kit-implement` passes `branch-and-uncommitted`. In a direct call without a scope, the helper asks the
    human with the structured question tool.
  - **Severities and IDs.** `Critical`, `Major`, `Minor`, `Suggestion`, `Nitpick`. A finding ID is the severity
    prefix (`C`, `MA`, `MI`, `S`, `N`) plus a number that runs from 1 to n within each severity of one report
    (`C1`, `MA1`, `MA2`, `MI1`, …).
  - **Blocking.** Only an open `Critical` finding blocks: it keeps the Implement loop going and fails DOD-05. The
    human can mark any finding `not an issue`, with a reason; the agent records that status only after the
    human said so. A finding marked `not an issue` does not block. (Refined by spec `skill-review` FR-26/FR-28: an
    unreadable report blocks the Implement loop too; DOD-05 does not check that yet, spec §7.)
  - **Report location.** One file per run: `.shadekit/features/<id>/reviews/review-<n>.md` (`n` from 1, never
    reused). A direct call with a current feature writes there too; without a feature, the human chooses the
    path. DOD-05 reads the report with the highest `n`.
  - **Report content** (template `review.md`, which a team can change in `.shadekit/templates/` for its own
    reports; `init` never overwrites it): scope, branch name, and date; a short written summary; a table with
    the count per severity; all findings sorted by severity from `Critical` to `Nitpick`. Each finding has: ID,
    location (file and line numbers), code excerpt, severity, a recommendation whether it should be fixed, impact,
    concrete proposals for a fix, and status (`open` or `not an issue` with the human's reason).
  - **Moved out of `review.md`.** The rounds of the loop, the commands that ran, and the failing run of the
    `bugfix` regression test before the fix are no longer part of the review report; they go to
    `verification.md` (B6, DOD-10).
- **Scope:** write the skill on the decisions above; replace the `review.md` skeleton with the report template
  and remove its "Skeleton template" banner; `config.json` key `reviewSkill` (CLI part: `init` writes
  `"reviewSkill": null`, `ShadeKitConfigReader` checks the type; needs a change to spec `cli-init-command`);
  record the default review skill of each agent in `docs/agent-capabilities.md`.
- **Decisions (resolved in the spec `skill-review`):**
  - The default review skill of each agent and whether a subagent can call it: D-2 (FR-9, FR-11, FR-13). Claude
    Code: the bundled skill `code-review` through the `Skill` tool, proven in a scenario run on 2026-12-12; Copilot
    CLI: agent type `code-review` through `task`; Codex CLI: `$review-agent`. Without one, the subagent reviews
    along the rubric of the template.
  - How the default branch is found for `branch`: D-3 (the branch `refs/remotes/origin/HEAD` points to, change set
    from the merge base) and D-20 (without it the helper asks in every run).
  - Which parts of the template a team must keep: D-10 (readable core: severity names, ID prefixes,
    `### <ID> – <title>`, `Severity:` and `Status:` lines, Overview table; a report without it blocks).
  - Whether the next run gets the findings the human marked `not an issue`: D-4 (yes, as a do-not-repeat list).
- **Concept:** §3.2, §4.2 Implement (loop), §6.1, §6.5, DOD-05, DOD-06.
- **Done when:** the `review.md` template has no "Skeleton template" banner; the caller contract is written;
  `reviewSkill` is in `config.json`.
- **Depends on:** A1, A0.

### B. Step skills, in workflow order

#### B1 – `shade-kit-new` and new skill `shade-kit-status`

- **Status:** done 2026-12-12. Specs `docs/specs/skill-new.md` and `docs/specs/skill-status.md`, reports
  `docs/implementation/skill-new.md` and `docs/implementation/skill-status.md`. `new` warns for every active feature
  of the checkout; discussion notes are a file source (choice of notes with B8); P5 quotes suspicious passages of
  `request.md` after `feature new`; CLI errors stop with a way out. `status` has the step form, moves no phase, shows
  the `status --json` envelope in a compact form, and without a current feature lists the active ones without
  calling `feature set`. Scenario tests for both skills, run with and without the skill.
- **Goal:** the entry into the workflow and the "where am I" view, both thin wrappers around existing commands.
- **Scope `new`:** warn when another feature is active (`feature list --active --json`) and ask whether to go on;
  check the branch: on a branch named `feature/…` or `bugfix/…` go on; otherwise ask whether to create a new
  feature branch; on "yes" switch to the default branch (`origin/HEAD`, else ask), `git pull`, then
  `feature new --source … --json`, then `git switch -c <suggested branch>` (the only exception to P7, concept §7);
  stop with the git output on a git failure; on "no" create the feature on the current branch and report the
  suggested branch `feature/<id>` without creating it; P5 handling of suspicious content in the source.
- **Scope `status`:** call `status --json` and render phase, steps, plan approval, and the recommended next
  skill (rule from `cli-phase-commands` FR-52). Helper-like, never moves the phase.
- **Decisions:** discussion notes as source (pass the notes file path as `--source`, which `feature new` treats as
  a file – check the size and UTF-8 limits of §7); whether `status` is a step skill or a helper in the
  CLAUDE.md sense.
- **Concept:** §3.1, §3.2, §4.5, §7.
- **Done when:** both skills pass a manual run in a scratch repository; README workflow table lists `status`.
- **Depends on:** A1.

#### B2 – `shade-kit-research`

- **Status:** done 2026-12-13. Spec `docs/specs/skill-research.md`, report `docs/implementation/skill-research.md`.
  `phase enter spec` in phase `new`; one subagent per focus (`gaps`, `security`), only the main agent writes
  `research.md`; IDs `G-n` and `SEC-n` kept on a rerun, new ones after the `Last ID:` line of the section, so no ID
  goes to another finding; a rerun replaces only its own sections; a focus is skipped only on the human's request (a
  focus with findings keeps them and gets a `Skipped` line); no questions, also not at the end of the answer; the
  shipped template names the prefixes and the `Last ID:` line. Scenario tests (7) run with and without the skill.
- **Goal:** first Spec step of the `feature` profile.
- **Scope:** `phase enter spec` when the phase is `new` (no approval, §4.3); parallel research on the requirement
  only, no code base: `gaps` and `security`; every finding names its source or is marked as an assumption;
  write `research.md` from the template; `step done research`.
- **Decisions:** how the parallel parts run per agent (subagents vs. sequential); behaviour on a rerun (update in
  place vs. append a round); the research TODO about the section layout is already answered by the final
  `research.md` template – check and remove it.
- **Concept:** §4.2 Spec, §4.3, P5.
- **Depends on:** A1.

#### B3.1 – `shade-kit-refine`

- **Status:** done 2026-12-13. Spec `docs/specs/skill-refine.md`, report `docs/implementation/skill-refine.md`.
  Decisions go into the section `refine / decisions` of `research.md` (line shape of the interview result block plus
  git user and date; raised topics `RQ-n` with a `Last ID:` line); every decided finding gets `Decided:` or
  `Dismissed:`, which `shade-kit-research` now carries on a rerun; a round asks only open topics and merges into the
  section; with no open topic the step is recorded only while it is not done yet; an open topic that Create Spec
  takes over is marked `(from <ID>)` and asked once; proposals may rest on the code base, read only. The templates
  `research.md` and `spec.md` name the section and the hand-over. Scenario tests (11) run with and without the skill.
- **Goal:** second Spec step of the `feature` profile: turn the research findings into decisions.
- **Scope:** interview (A2) over the findings in `research.md`, one topic at a time, each with the agent's proposal;
  answers become decisions; unconfirmed assumptions are put to the human; record the decisions; `step done refine`
  (no artifact check, §4.4). A rerun is allowed (another Refine round, also after `spec.md` exists).
- **Decisions (resolved in the spec `skill-refine`):** where Refine stores the decisions: `research.md`, section
  `refine / decisions` (D-9); this binds B3.2.
- **Concept:** §4.2 Spec – Refine, P3.
- **Depends on:** A2, B2.

#### B3.2 – `shade-kit-spec`

- **Status:** done 2026-12-15. Spec `docs/specs/skill-create-spec.md`, report
  `docs/implementation/skill-create-spec.md`. Create Spec asks nothing: open points become `Q-nnn` or unconfirmed
  `A-nnn` (also a priority the request does not state); a Refine decision keeps its topic ID in "Decisions", one line
  per ID; findings without a note and open topics become open questions with `(from <ID>)`, except an open
  assumption, which stays one; a rerun updates in place, keeps IDs and hand edits, and removes nothing without a
  decision or a dismissal; a `feature` without `research.md` goes on from
  `request.md`; a `bugfix` stops without a filled `diagnosis.md` (its fixed headings); the DoR self-check runs read
  only in a subagent, appears only in the report, and leaves no copy; `step done create-spec` after every write. The
  template `spec.md` names the decision line and the priority assumption. Scenario tests (10, 13 since B4) run with and
  without the skill.
- **Goal:** last Spec step of both profiles: a `spec.md` that is ready for the DoR gate in `shade-kit-plan`.
- **Scope:** write or update `spec.md` per §6.2 (`REQ-nnn`, `AC-nnn.m` Given/When/Then, assumptions, open
  questions, decisions; IDs never renumbered); take over the decisions recorded by Refine (B3.1) in `research.md`,
  section `refine / decisions` (spec `skill-refine` FR-13): decisions on findings and `RQ-n` topics into the
  requirements and "Decisions", decisions on `A-nnn` into the status of the assumption, decisions on `Q-nnn` from
  "Open questions" into "Decisions"; open topics of that section become open questions that end with `(from <ID>)`
  (spec `skill-refine` FR-8), so that Refine asks them once; `bugfix`:
  requirements from `diagnosis.md`, at least one AC per requirement saying the reproduction no longer shows the bug;
  optional self-check against the DoR; `step done create-spec`.
- **Decisions (resolved in the spec `skill-create-spec`):** the spec skill self-checks the DoR, read only, in a
  subagent, and reports the result only (D-3, D-8).
- **Concept:** §4.2, §6.2, DOR-01…DOR-09.
- **Depends on:** B2, B3.1 (feature profile). The bugfix part was written against the fixed headings of the
  `diagnosis.md` skeleton (D-2), so it does not wait for B4; B4 checks it when it finishes the template.

#### B4 – `shade-kit-diagnose-bug` and template `diagnosis.md`

- **Status:** done 2026-12-23. Spec `docs/specs/skill-diagnose-bug.md`, report
  `docs/implementation/skill-diagnose-bug.md`. A failed reproduction is recorded under `### Attempts`; an unproven part
  keeps its placeholder, so `shade-kit-spec` does not start on it; an unproven cause stops the step unless the human
  explicitly accepts it as an assumption (`risk` in `spec.md`, DOR-10 extended); when the behaviour looks intended, the
  human decides; debug changes only in files without uncommitted changes, undone and compared; a subagent checks the
  evidence, one correction; the regression test is code in `diagnosis.md`, seen failing once; a rerun asks the open
  questions of a `bugfix` spec and records them in "Decisions" (`DQ-n`), which `shade-kit-spec` takes over. Scenario
  tests (18) run with and without the skill, in sessions of their own.
- **Goal:** first Spec step of the `bugfix` profile.
- **Scope:** `phase enter spec`; reproduce first (steps, environment, observed vs. expected) and stop with a
  request for more information if it does not reproduce; then root cause with file and line evidence and the
  causes ruled out; fix options; finish the `diagnosis.md` template; `step done diagnose-bug`.
- **Decisions (resolved in the spec `skill-diagnose-bug`):** a failed attempt is written into `diagnosis.md` (D-2); the
  reproduction becomes a test in Implement, its code is in `diagnosis.md` (D-3); the open questions of a `bugfix` spec
  are asked by a rerun of this skill (D-4).
- **Concept:** §4.2 Spec – bugfix, DOR-10.
- **Depends on:** A1.

#### B5 – `shade-kit-plan`

- **Status:** done 2026-12-24. Spec `docs/specs/skill-plan.md`, report `docs/implementation/skill-plan.md`. Gate and
  plan approval may happen in one call, as two questions; "Later" leaves the approval to the next call, which asks
  only for it. An approved plan is changed only after the skill explained the reset; finished tasks stay, and changed
  work becomes a new task. The quality commands are taken from the repository and run once (columns "Source" and
  "Baseline" in `plan.md`); a red one goes under "Risks". The human decides what is hard to undo, fundamental, or may
  affect something that exists; every `D-nnn` says who decided. A gap in the spec is asked and closed in `spec.md`. A
  subagent checks the plan, read only, with one correction. The template `plan.md` got "Code-base analysis"; in
  `bugfix` the fix option is `D-001`; DOD-01, DOD-02, and DOD-10 accept what an approved plan allows. Scenario tests
  (16) run with and without the skill.
- **Goal:** gate into Implement, the dev plan, and the plan approval.
- **Scope:** DoR check via A4 (result block `## Checklist result`; every `fail` ends the gate); on "yes" from the
  human `phase enter implement` (the call is the approval record, FR-44); code-base analysis (architecture, affected
  code, existing libraries, security at code level); write `plan.md` per §6.3 including quality commands and the
  coverage matrix AC → test; `step done create-dev-plan`; ask for plan approval and on "yes" call `plan approve`.
  `bugfix`: short plan, task 1 is the regression test; its code is in "Regression test" of `diagnosis.md` (B4), and the
  plan chooses from "Fix options".
- **Notes:** a rerun after approval triggers the reset (`plan-approval-reset` warning, §4.4); the skill must
  explain it to the human. Remove the approval TODO (answered by FR-44).
- **Decisions (resolved in the spec `skill-plan`):** the quality commands are detected and run once (D-3); the DoR and
  the plan approval may happen in one session, as two questions (D-2).
- **Concept:** §4.2 Implement, §4.3, §4.4, §6.3.
- **Depends on:** A2, A4.

#### B6 – `shade-kit-implement`, new helper `shade-kit-simplify`, and template `verification.md`

- **Status:** done 2026-12-26. Specs `docs/specs/skill-implement.md` and `docs/specs/skill-simplify.md`, reports
  `docs/implementation/skill-implement.md` and `docs/implementation/skill-simplify.md`. The human chooses on every call
  with open tasks whether the main agent builds them or one subagent per task; the tasks run one after the other, and
  only the main agent checks and ticks them. A task that stays red after a second attempt goes to the human, who can
  accept "Not done": its code and tests then go back to the state before the task, the tasks that depend on it are
  marked too, and a later call can take them up again. A call without open tasks starts with a round, never with the
  verification. Every round loads both helpers, with exactly one review; after three blocking rounds, and for the
  findings that do not block, the human decides. A spec change is decided through `shade-kit-interview` and recorded as
  a deviation; the plan is never recorded again. A later call goes on from the artifacts. The new helper simplifies the
  changed code in the caller's session, runs the tests after each change, and undoes the change that turned one red;
  `init` writes `"simplifySkill": null`. The template `verification.md` is final. Both skills keep details in files
  under `references/`. Scenario tests (20 for `shade-kit-implement`, 7 for `shade-kit-simplify`) run with and without
  the skills: 233 of 233 expectations with, 132 of 233 without (limits: §7 of both specs).
- **Goal:** the largest skill; turns the approved plan into code with evidence.
- **Scope:** task by task with proving tests, tasks ticked in `plan.md`; `bugfix`: regression test (code in
  `diagnosis.md`, B4) first and seen failing for the diagnosed reason (recorded in `verification.md`); loop implement
  → simplify → review (A5, scope `branch-and-uncommitted`, one report per round in `reviews/`) until the newest report
  no longer blocks (no open `Critical` finding and a readable report), after three rounds in which the review blocks
  (an open `Critical` finding or an unreadable report) ask the human; the rounds and the commands that ran go to
  `verification.md`; verification: quality commands from `plan.md`, AC → test → result, coverage value, manual check
  items in `verification.md`; spec changes go into `spec.md` and a deviation into `plan.md` (P4); finish the
  `verification.md` template; `step done implement-dev-plan`. `plan.md` names a baseline per quality command (B5), and
  checks can be `n/a` there (DOD-01, DOD-02); without a possible automated regression test `T-001` is a manual check
  whose two results `verification.md` must hold (DOD-10).
- **Decisions (resolved in the spec `skill-implement`):** "simplify" is a helper of its own, `shade-kit-simplify`
  (D-12, spec `skill-simplify`); coverage is read from the output, else from the report file of the command, else it is
  "not measured: <reason>" (D-2); `coverageThreshold` is checked here too, and below it the human chooses more tests or
  leaves it (D-3); a failure as in the baseline is no regression, and the human chooses to fix it as a deviation or to
  leave it (D-4).
- **Concept:** §4.2 Implement, DOD-01…DOD-07, DOD-10.
- **Size:** one pull request, no split (D-9).
- **Depends on:** A5, B5.

#### B7 – `shade-kit-done` and template `report.md`

- **Status:** done 2026-12-26. Spec `docs/specs/skill-done.md`, report `docs/implementation/skill-done.md`. The skill
  stops before the gate while `implement-dev-plan` is not done. A gap ends the run with the skill that closes it; what
  B6 recorded as left by a human approves nothing. Only the human checks off a manual check item, and a check that fails
  ends the run with a ready call of `/shade-kit-implement`, which takes up what the call says (spec `skill-implement`
  FR-48, FR-49). Before the approval the skill shows the result and only what the human would otherwise miss. After the
  "yes" the skill checks that the feature is still the current one, then comes `phase enter done`, and only then the
  report, so that it shows the last approval. A subagent checks the report against its sources, read only. In phase
  `done` the skill offers only a missing report. The template `report.md` is final, with nine sections in every profile;
  "Regression test" and "Open points" are new. The rules for the report are in `references/report.md`, the ways back
  from a gap in `references/gaps.md`. No CLI change. Scenario tests (18) run
  with and without the skill: 137 of 137 expectations with, 117 of 137 without (limits: §7 of the spec).
  `shade-kit-implement` takes up what a call from Done names (a gap, an observation, a mark, or a wanted change) and lets
  the human accept a "Not done" that has no acceptance; it has three new scenarios for that. DOD-06 accepts a finding
  marked `not an issue` in any review report.
- **Goal:** close the feature.
- **Scope:** DoD check via A4 (steps 1–2 of the skill follow `Waiting for` since A4); the human works through the
  manual check items in `verification.md` (the agent never ticks them); approval; `phase enter done` (approval record,
  FR-44); then the optional `report.md` controlled by `report` in `config.json` (`ask`, `always`, `never`); finish the
  `report.md` template.
- **Notes:** B6 records in `verification.md` what a human left as it is; these are records, not approvals, so the gate
  still fails. DOD-01 fails on "red, as in baseline: <names> (left by …)" and on "red, task not done: <T-nnn>
  (<names>)", the regression test of a `bugfix` whose fix is "Not done" (DOD-10 then fails too); "not run: <reason>" is
  a risk for DOD-01. DOD-02 fails on "does not reach (left by …)"; "not measured: <reason>" is a risk for DOD-02 and
  fails it when a threshold is set. A criterion that only a "Not done" task proves says "not proven: <T-nnn> not done"
  and fails DOD-03. DOD-04 reads "Not done: … (accepted by <git user>, <yyyy-mm-dd>)" in `plan.md`; the way back is
  `/shade-kit-implement` with the wish to take the task up again (spec `skill-implement` FR-28 to FR-31, FR-46, FR-47).
- **Decisions (resolved in the spec `skill-done`):** the skill reads `config.json` directly, read only, without a new
  CLI call (D-5); a missing or unknown `report` counts as `ask` (D-12); an approval with `by` `null` is marked "not
  recorded (git user not set)" in its row and counted below the table (D-10); the approval and `phase enter done` come
  before the report (D-2); a change after the verification gives a hint and never blocks (D-3).
- **Concept:** §4.2 Done, §4.3, §6.4, DOD-08, DOD-09.
- **Depends on:** A4, B6.

#### B8 – New skill `shade-kit-discuss`

- **Goal:** brainstorming without workflow state; notes can become the source of a feature (B1).
- **Scope:** interview in `open` mode (A2); notes from `discussion.md` into `.shadekit/discussions/` without a
  current feature, into `features/<id>/discussions/` with one; never moves the phase.
- **Decisions:** file naming of the notes (date and slug, like feature IDs?); whether it is a step skill or a
  helper in the CLAUDE.md sense (it moves no phase but is called by the human only).
- **Concept:** §3.2, §7.
- **Depends on:** A2.

### C. CLI and distribution

#### C1 – `feature drop <id>`

- **Status:** done 2026-12-17. Spec `docs/specs/cli-feature-drop.md`, report
  `docs/implementation/cli-feature-drop.md`.
- **Goal:** remove an unwanted feature (concept §3.1).
- **Scope:** spec and implementation in the usual pattern (`Feature/Drop/`, service in Core returning an
  `Envelope<T>`, `--json`, codes in `ShadeKitCodes`).
- **Decisions for the spec:** confirmation or `--yes` (an agent calls with `--json`); allowed phases (refuse
  `done`, which is committed evidence?); what happens to a pointer that names the dropped feature and to a
  branch that names it (the kit never deletes branches, P7); deletion of uncommitted vs. committed files (git
  restores committed ones).
- **Depends on:** –.

#### C2 – Package the skills as agent plugins

- **Status:** not needed for `install` (2026-12-22, spec `cli-skill-install`): the CLI embeds the skills and copies them
  into the skills folders. No package depends on C2. What follows is kept in case the skills are also to be offered as
  plugins.
- **Goal:** make the skills installable through the plugin mechanism of an agent, without the `shade-kit` CLI copying
  them.
- **Scope:** plugin and marketplace manifests per agent (formats and facts: `docs/agent-capabilities.md` §2.2, §2.3).
  One skill source for all agents (P8) – the manifests point to `skills/`, no copies.
- **Depends on:** A0, A1.

#### C3 – `install --agent <a>[,<a>…]` and `uninstall --agent <a>[,<a>…]`

- **Status:** done 2026-12-22. Spec `docs/specs/cli-skill-install.md`, report
  `docs/implementation/cli-skill-install.md`.
- **Goal:** install and remove the skills at user level (concept §3.1, §8).
- **Scope:** the skills as embedded resources of the CLI; copies in `~/.claude/skills`, `~/.agents/skills` (Copilot CLI
  and Codex CLI share one copy), and `~/.gemini/config/skills`; a manifest in `~/.shade-kit/`; conflicts and `--force`;
  a transformation pipeline without steps; `--json`.
- **Decisions (resolved in the spec):** the human names the agents, no agent detection; no plugin or marketplace
  mechanism and no download, so no agent CLI is needed; works outside a git repository; one conflict stops the run for
  all agents before the first write (FR-18).
- **Depends on:** A0 (skill locations), A1.

#### C4 – `update`

- **Status:** done 2026-12-22, together with C3. Spec `docs/specs/cli-skill-install.md`, report
  `docs/implementation/cli-skill-install.md`.
- **Goal:** bring the installed skills to the running CLI.
- **Scope:** for every agent in the manifest: rewrite outdated skills, add new ones, remove skills that are no longer
  shipped, and move the skills when the folder of an agent changes. The start-check block names `shade-kit update`
  (spec `skill-start-check` §5.1).
- **Depends on:** C3.

#### C5 – Later: `upgrade` and migrations

- **Goal:** template and schema upgrades between kit versions (concept §9).
- **When:** only when a second `schemaVersion` or a changed shipped template needs it. Note: `init` never
  overwrites team-owned templates, so updated shipped templates do not reach existing repositories today.
- **Depends on:** –.

## 4. Suggested order

1. A1, then B1 → B2 → A2 → B3.1 → B3.2: first end-to-end feature path up to `spec.md`.
2. A3 → A4 → B5 → A5 → B6 → B7: workflow up to Done.
3. B8 fits into any gap. B4 is done (2026-12-23), B5 is done (2026-12-24), B6 and B7 are done (2026-12-26), A0
   is done (2026-12-06), C1 is done (2026-12-17), C3 and C4 are done (2026-12-22). The next one is B8, the only package
   left besides C5, which waits until it is needed.
4. C2 is no longer needed for `install`, so it has no place in this order.

```mermaid
flowchart LR
    A0 --> A2
    A0 --> A5
    A0 --> C3
    A1 --> A2 & A4 & A5 & B1 & B2 & B4 & C3
    A3 --> A4
    A2 --> B31["B3.1"] & B5 & B8
    B2 --> B31 & B32["B3.2"]
    B31 --> B32
    A4 --> B5 & B7
    A5 --> B6
    B5 --> B6 --> B7
    C3 --> C4
```
