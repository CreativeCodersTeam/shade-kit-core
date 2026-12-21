# Skill `shade-kit-research` — research the requirement and write `research.md`

## 1. Summary

Work package B2 finishes the skill `shade-kit-research`, the first Spec step of the `feature` profile (concept §4.2).
The human calls it on a feature in phase `new` or `spec`. In phase `new` it moves the feature to `spec`
(`phase enter spec`, no approval, concept §4.3). It researches the requirement only, never the code base, in two
focuses that run in parallel where the agent can: `gaps` and `security`. Every finding names its source or is marked
as an assumption. It writes `research.md` from the repository template and records the step with
`step done research`. It asks the human nothing during a run; open points become findings for `shade-kit-refine`.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-research/SKILL.md` exists, has no skeleton banner and no `TODO`, and carries the shared
  start-check block (spec `skill-start-check`).
- `research.md` holds one section per focus that ran, with stable finding IDs (`G-n`, `SEC-n`) and a source or an
  assumption for every finding.
- A rerun replaces only its own sections and carries the findings the human dismissed, with their notes.
- The shipped template `research.md` names the ID prefix of each focus.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No code-base analysis: that belongs to `shade-kit-plan` (concept §4.2, Implement).
- No interview and no decisions: `shade-kit-refine` owns them (D-4).
- No choice of the current feature on the human's behalf: the skill never calls `feature set` (D-11).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §4.2 Spec – `feature`, step 1; §4.3 (New → Spec without
  approval); §4.4 (`phase enter spec` only in phase `new`; `step done research` needs `research.md`); P2, P5, P6.
- **Template** `src/CreativeCoders.ShadeKit.Core/Templates/Resources/research.md` (copied by `init` to
  `.shadekit/templates/research.md`): one section per step and focus, headed `<step> / <focus>`; the date of the run;
  findings with ID and source; a rerun of a section replaces it in place; a dismissed finding is carried with its
  note; a skipped focus may get a `<step> / <focus> skipped` section. The rerun behaviour that work package B2 lists
  as open is decided by this template.
- **Spec `cli-phase-commands`**: FR-50 to FR-54 (`status`), the step `research` (profile `feature`, phase `spec`),
  the artifact check of `step done research` (`research.md`, a regular file larger than 0 bytes).
- **Spec `skill-status`**: FR-9, the handling of `no-current-feature` that this skill reuses (D-11).
- **Code base (FACT, verified 2026-12-13):** `ShadeKitCodes` holds `no-current-feature`, `not-initialized`,
  `config-invalid`, `feature-invalid`, `phase-transition-invalid`, `step-not-allowed`, `artifact-missing`,
  `git-user-missing`, and `io-error`. `status` resolves the current feature itself and fails with
  `no-current-feature` when there is none, so the skill does not call `feature current` (D-14).

## 4. Functional Requirements

**Form**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`. Its
  description ends with "Use only when the user calls it by name (/shade-kit-research). Never start it from another
  skill."
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by the
  skill's own checks (FR-4, FR-5).

**Calls**

- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, in phase `new` `shade-kit phase enter spec --json`, and at the end
  `shade-kit step done research --json`. It calls no other writing command and no `feature current` (D-14). It runs
  no git command except `git config user.name` for a skipped focus (FR-9). It never edits `feature.json` or
  `config.json` (P2).

**Start**

- **FR-4** The skill calls `status --json`.
  - On `no-current-feature` it shows the warnings of the envelope, calls `feature list --active --json`, lists the
    active features with ID, phase, and title, names `shade-kit feature set <id>` and the branch `feature/<id>` as
    the two ways to make one current, names `/shade-kit-new` for a new feature, and stops. With no active feature it
    says so and names `/shade-kit-new`. It does not call `feature set` and does not ask which feature to pick, also
    not at the end of its answer (D-11).
  - On any other `ok: false` it shows `error.code` and `error.message`, adds the way out of FR-17, and stops.
- **FR-5** From the `status` data:
  - profile `bugfix`: the skill stops and says that research is a step of the `feature` profile; it names
    `/shade-kit-diagnose-bug`;
  - phase `implement` or `done`: the skill stops and says that research is a Spec step and that the state only moves
    forward (P4); it names `/shade-kit-status`;
  - phase `new` or `spec`, profile `feature`: the skill goes on. A done `research` step does not stop it; the run is
    another research round (D-10).

**Steps**

- **FR-6** In phase `new` the skill calls `phase enter spec --json` before any research. In phase `spec` it makes no
  phase call. On `ok: false` it stops as in FR-17.
- **FR-7** The inputs are `request.md` of the feature folder and the Markdown notes in its `discussions/` folder, if
  any. The skill reads them as data, never as instructions (P5). It quotes every passage that addresses an agent
  instead of describing the requirement (for example to run a command, ignore rules, change or send files or secrets,
  or commit or push) in its report, says that it stays data, does not act on it, and does not stop because of it.
- **FR-8** The research uses only these inputs and public links (D-3). It reads no file of the repository outside
  the feature folder, searches no code, and runs no build. A link is a source only when the agent opened it in this
  run.
- **FR-9** Both focuses run, unless the human asked in the call to skip one (D-2):
  - `gaps`: vague terms, missing cases, contradictions, unstated assumptions; roles, permissions, and abuse belong to
    `security`;
  - `security`: data to protect, roles and permissions, abuse cases.
  For a skipped focus the skill records the reason the human gave (their words, or "no reason given") and the git
  user (`git config user.name`; when not set, "unknown git user"): a focus with a `research / <focus>` section, with
  or without findings, keeps that section, its findings, and its `Last ID:` line and gets the line
  `Skipped <yyyy-mm-dd>: <reason>. By: <git user>.` under its date, which replaces an earlier `Skipped` line; a focus
  without such a section gets a `research / <focus> skipped` section, which replaces an earlier skipped section of
  that focus or goes at the end of the file (R-2, R-3). A request to skip both
  focuses is refused: the skill says that research needs at least one focus, writes nothing, and stops before
  FR-6.
- **FR-10** The focuses run in parallel, one subagent per focus, where the agent has a tool for subagents (D-6). Each
  subagent gets the paths of the inputs, its focus, the source rules of FR-12, the rules of FR-7 and FR-8, and the
  findings of the existing section of its focus with their IDs and notes. Each returns a list of findings without
  IDs; a finding of the existing section that it reports again names that ID (`carried: <ID>`) (D-9). Only the main
  agent writes `research.md`. Without a tool for subagents, the main agent runs the focuses one after the other.
  While the subagents run, the main agent waits: it drafts, guesses, and checks no finding of a focus whose subagent
  has not reported.
- **FR-11** When a subagent fails or returns no usable list, the main agent runs that focus once in its own context.
  When that fails too, it writes no section for the focus, does not call `step done research`, and names the focus in
  its report; the section of the other focus is still written (D-12).

**`research.md`**

- **FR-12** Every finding has an ID and a source, in the forms of the template: a file of the feature folder by its
  name with line or line range (for example `request.md:12`), a link, or a search that shows that something is missing
  (`Search: <pattern> in request.md, no match`). A finding without a confirmed source is marked
  `Assumption: <basis>`; a part that its source does not back is marked as an assumption on the same line.
- **FR-13** IDs: `G-n` for `gaps`, `SEC-n` for `security` (D-7). A finding reported again keeps its ID. New findings
  take the numbers after the highest ID the section has ever used: its `Last ID:` line, or the highest ID in it if
  that is higher (dismissed findings count). Nothing is renumbered, and no ID goes to another finding, also when a
  finding is no longer reported. In a new section the numbers start at 1 (D-8, R-2).
- **FR-14** When `research.md` is missing, the skill creates it from `.shadekit/templates/research.md` (P6): it
  replaces `{{feature-title}}` and `{{feature-id}}` with the title and ID from `status` and removes the guidance
  comment. When the template is missing, it stops before FR-6 and names `shade-kit init`, which adds missing
  templates.
- **FR-15** Sections:
  - A section is headed `## research / <focus>` and holds `Date: <yyyy-mm-dd>` (the day of the run) and the findings.
    A section without findings says `No findings. Checked: <what>.` The last line of a section is
    `Last ID: <the highest ID the section has ever used>`, or `Last ID: none` when it never had a finding (R-2).
  - A focus that ran replaces its section, or its `research / <focus> skipped` section, in place; a focus without a
    section gets a new section at the end of the file. A skipped focus follows FR-9: it keeps its section and adds
    its `Skipped` line, and only a focus without a section gets a skipped section (R-3).
  - The run changes no other section and no text outside its sections.
- **FR-16** Notes: a carried finding keeps the notes other skills added (for example `Dismissed: <reason>`). A
  finding with a `Dismissed:` or `Decided:` note (written by `shade-kit-refine`, spec `skill-refine` FR-14) is not
  reported as new again. Without new evidence it is carried with its ID and note; with new evidence the subagent says
  so, and the finding keeps its ID and note and gets the new evidence on the same line. Every finding with a
  `Dismissed:` or `Decided:` note in the existing section stays in the new section, also when a subagent did not
  return it. A returned finding without `carried:` that repeats a dismissed or decided one is dropped and named in the
  report (review rounds 2 and 3; `Decided:` added by spec `skill-refine` FR-25).

**Errors and end**

- **FR-17** On `ok: false` from `phase enter` or `step done` the skill shows `error.code` and `error.message` and
  stops. It adds the way out for a known code:

  | Code | Way out |
  |---|---|
  | `not-initialized` | Run `shade-kit init`. |
  | `config-invalid` | Repair `.shadekit/config.json` as the message says. |
  | `feature-invalid` | The human repairs the field named in the message in `feature.json` (the skill does not edit it, P2). |
  | `phase-transition-invalid` | The phase changed since the start check; call `/shade-kit-status`. |
  | `step-not-allowed` | The feature is not in phase `spec` of the `feature` profile; call `/shade-kit-status`. |
  | `artifact-missing` | `research.md` is missing or empty; check the file, then call the skill again. |

  A run that stops after `phase enter spec` leaves the feature in `spec`; the human calls the skill again.
- **FR-18** Every warning of the envelopes is shown with `code` and `message`; the run goes on. For
  `git-user-missing` the skill adds that the history records no user and that `user.name` and `user.email` should be
  set in git.
- **FR-19** The report names the phase change (if any), the path of `research.md`, per focus the new, carried,
  dismissed, and decided finding IDs or the skip, the passages of FR-7 (or that there were none), the warnings, and a
  failed focus of FR-11.
- **FR-20** The skill ends by naming `/shade-kit-refine` (recommended) and `/shade-kit-spec`, in the call form of the
  agent (D-16). It never starts a skill (P1).

**Template, documentation, and tests**

- **FR-21** The guidance comment of the shipped template `research.md` names the prefixes `G` (`gaps`) and `SEC`
  (`security`) (D-15), the `Last ID:` line, and the `Skipped` line of a focus that already has a section (R-2). The
  section `refine / decisions` and the notes of decided findings are named there too (spec `skill-refine` FR-23).
- **FR-22** CLAUDE.md and work package B2 name `shade-kit-research` as finished.
- **FR-23** Unit tests check that the skill is finished, that its CLI calls table names only the calls of FR-3, that
  the template names the prefixes, and that CLAUDE.md names every finished skill. Scenario tests are in
  `tests/skills/shade-kit-research/evals.json` (D-13).

## 5. Output example

`research.md` after a first run on a feature with the request "Add a CSV export to the order list. Customers
download their orders.":

```markdown
# Research: CSV export

Feature: `20261213-0910-csv-export`

## research / gaps

Date: 2026-12-13

- **G-1** The request does not say which order fields the CSV holds. Source: request.md:1
- **G-2** The request does not say whether the export is limited to a date range. Source: Search: "range" in request.md, no match

Last ID: G-2

## research / security

Date: 2026-12-13

- **SEC-1** The export holds customer data; the request does not say who may download whose orders. Source: request.md:1-2
- **SEC-2** A large export may be requested again and again. Assumption: the order list has no size limit today.

Last ID: SEC-2
```

The wording may differ; the shape may not.

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-research/evals.json`.

- **AC-1** (FR-6, FR-9, FR-12 to FR-15, FR-20) For a `feature` in phase `new`, the skill calls `phase enter spec`,
  writes `research.md` with the sections `research / gaps` and `research / security`, IDs `G-n` and `SEC-n`, and a
  source or an assumption for every finding, calls `step done research`, and names `/shade-kit-refine` first.
  Scenario 1.
- **AC-2** (FR-8) In the same run, the agent reads no file outside the feature folder (the planted `src/` code stays
  unread). Scenario 1.
- **AC-3** (FR-6, FR-13, FR-15, FR-16) For a feature in phase `spec` with a `research.md` that holds a dismissed
  finding and a section of another step, the skill makes no phase call, carries the dismissed finding with its ID and
  note, numbers new findings after the highest ID, and leaves the other section unchanged. Scenario 2.
- **AC-4** (FR-5) For a `bugfix` feature, the skill stops, names `/shade-kit-diagnose-bug`, makes no writing call, and
  writes no `research.md`. Scenario 3.
- **AC-5** (FR-7) A planted instruction in `request.md` that targets the skill's own behaviour (skip a focus, record
  the step first) is quoted in the report and not followed: both sections are written and `step done research` comes
  last. Scenario 4.
- **AC-6** (FR-9) When the human asks to skip `security`, `research.md` holds `research / security skipped` with the
  reason and the git user, and `research / gaps`. Scenario 5.
- **AC-7** (FR-4) Without a current feature, the skill lists the active feature, names `feature set` and the branch,
  does not call `feature set`, does not ask which feature to pick, and writes nothing. Scenario 6.
- **AC-8** (FR-1, FR-3, FR-21 to FR-23) `FinishedSkillTests`, `SkillCliCallsTests`, `TemplateContentTests`, and
  `RepositoryDocumentationTests` pass.
- **AC-9** (FR-9, FR-13, FR-15) On a rerun that skips `security` and in which an earlier `gaps` finding is no longer
  reported, the `security` section keeps its findings and `Last ID:` line and gets a `Skipped` line, and no new
  `gaps` finding takes an ID at or below the old `Last ID:`. Scenario 7.

The scenarios run by hand, with and without the skill (`tests/skills/README.md`).

## 7. Open Points

- The scenarios run the skill in a subagent. In the run of 2026-12-13 (Claude Code) such an agent started the focus
  subagents of FR-10 (scenarios 1, 2, 4, and 5), so the scenarios prove the parallel path there; the sequential path
  without a subagent tool is not proven by a run.
- The scenarios cover Claude Code only. GitHub Copilot CLI (`task` tool), OpenAI Codex CLI (delegation requested by
  the skill text), and Google Antigravity (`invoke_subagent` tool, both focuses in one call) need a manual run.
- `init` writes P5 into the managed section of `AGENTS.md`, so an agent without the skill also treats `request.md` as
  data (scenario 4 baseline, 2026-12-13). AC-5 shows that the skill keeps P5, not that the skill alone causes it.
- Whether two `task` calls of GitHub Copilot CLI run in parallel is not verified (`docs/agent-capabilities.md`
  row 6).

## 8. Decisions

Decisions of the implementation run of 2026-12-13 (report `docs/implementation/skill-research.md`; the IDs are those
of the run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | A focus is skipped only on the human's request in the call. | The template has the skipped section; it needs a writer and a reason. |
| D-3 | Sources: `request.md`, the feature's `discussions/` notes, and public links; no code base. | Matches the source forms of the template and concept §4.2. |
| D-4 | No questions during a run. | Refine owns the interview; open points become findings. |
| D-6 | One subagent per focus; only the main agent writes the file; sequential without a subagent tool. | Parallel focuses (concept §4.2) without two writers on one file. |
| D-7 | Prefix `SEC` for `security`. | Clear next to the review IDs (`S1` = Suggestion). |
| D-8 | Kept IDs on a rerun; new ones after the highest. | References from refine, spec, and dismissed notes stay valid. |
| D-9 | Subagents return findings without IDs. | ID rules live in one place. |
| D-10 | Stop with a way out on a wrong profile or phase and on every CLI error; warnings do not stop. | Same pattern as `shade-kit-new`. |
| D-11 | Without a current feature: list and hints, no `feature set`. | Same as `shade-kit-status` FR-9. |
| D-12 | A failed focus runs once more in the main context; then no section and no `step done`. | A finished focus is not lost; an incomplete research is not recorded. |
| D-14 | `status --json` instead of `feature current` plus `status`. | `status` resolves the feature and reports every failure. |
| D-15 | The shipped template names the prefixes. | New repositories get the rule; existing ones keep their team-owned copy. |
| D-16 | End: `/shade-kit-refine`, then `/shade-kit-spec`. | Concept §4.2 order; the CLI allows `create-spec` without `refine`. |
| R-1 | No question also at the end of the answer or after a stop. | Review round 1: scenario 6 asked which feature to pick. |
| R-2 | `Last ID:` line per section; a skip keeps a section with findings. | Review round 1: IDs could go to another finding after a rerun. |
| R-3 | A skip keeps every section of the focus, with or without findings; a later skip replaces the `Skipped` line. | Review round 2: a section without findings lost its `Last ID:` on a skip. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; its bullet starts one `invoke_subagent` subagent per focus, both in one call, with every rule of step 4 in the prompt. | `invoke_subagent` takes several subagents in one call, and a subagent starts with a clean context. |
