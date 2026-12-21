# Skill `shade-kit-refine` — turn the research findings into decisions

## 1. Summary

Work package B3.1 finishes the skill `shade-kit-refine`, the second Spec step of the `feature` profile (concept
§4.2). The human calls it on a feature in phase `spec` after `/shade-kit-research`. It collects the open topics of
the feature: the findings of `research.md` that have no decision yet, the topics an earlier Refine round left open,
and, once `spec.md` exists, its open questions and unconfirmed assumptions. It puts them to the human through the
helper `shade-kit-interview` (mode `focused`), one topic at a time and each with the agent's own proposal. It records
only the human's answers, in the section `## refine / decisions` of `research.md`, notes the result on every decided
finding, and records the step with `step done refine`. `spec.md` stays the artifact of `/shade-kit-spec`, which takes
the decisions over (work package B3.2).

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-refine/SKILL.md` exists, has no skeleton banner and no `TODO`, and carries the shared
  start-check block (spec `skill-start-check`).
- Every decision comes from the human and is recorded with its topic ID, its origin, the git user, and the date, in
  one place that exists before `spec.md` does.
- A rerun asks only open topics and keeps every earlier decision.
- The shipped templates `research.md` and `spec.md` name the section and the hand-over to Create Spec.
- `shade-kit-research` carries decided findings on a rerun like dismissed ones.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No write to `spec.md`: Create Spec owns it and takes the decisions over (D-9).
- No new research findings and no code-base analysis artifact: what the agent reads in the code only backs its
  proposals (D-5, D-14). The analysis of the code base belongs to `shade-kit-plan`.
- No approval: an interview decision is never an approval record (P3).
- No choice of the current feature on the human's behalf: the skill never calls `feature set`.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §4.2 Spec – `feature`, step 2 (Refine: interview on the findings,
  one topic at a time, each with the agent's proposal; answers become decisions; unconfirmed assumptions are put to
  the human; Refine can run again); §4.3 (only the first Spec step enters `spec`); §4.4 (`step done refine` has no
  artifact check); P1 to P7.
- **Spec `skill-interview`**: the caller contract of the helper: mode `focused`, topics with ID, question, context,
  proposal, and 1 to 3 alternatives, or "no proposal" with a reason; one result block with `### Decisions`
  (`- **<ID>** <question> → <answer> (origin: …)[ (raised by <ID>)]`) and `### Open topics`
  (`- **<ID>** <question> — skipped | deferred | dropped | not reached[ (raised by <ID>)]`); topics raised in the
  interview get `T-n`, which the caller maps to its own IDs; the block holds no "decided by" and no date.
- **Spec `skill-research`**: the sections `## research / gaps` and `## research / security`, finding IDs `G-n` and
  `SEC-n`, the `Last ID:` line, notes of other skills on a finding (`Dismissed: <reason>`), FR-16 (dismissed findings
  are carried and not reported as new again).
- **Templates**: `research.md` (one section per step and focus, headed `<step> / <focus>`; each step owns its
  sections); `spec.md` (Assumptions `A-nnn` with status `unconfirmed | confirmed | risk`, Open questions `Q-nnn`,
  Decisions "Questions answered before the spec was finished (Refine in feature …)").
- **Code base (FACT, verified 2026-12-13):** the CLI accepts `step done refine` in phase `spec` of the `feature`
  profile without an artifact check (`cli-phase-commands`, concept §4.4); `ShadeKitCodes` holds `no-current-feature`,
  `not-initialized`, `config-invalid`, `feature-invalid`, `step-not-allowed`, and `git-user-missing`; `status`
  resolves the current feature itself.

## 4. Functional Requirements

**Form**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`. Its
  description ends with "Use only when the user calls it by name (/shade-kit-refine). Never start it from another
  skill."
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by the
  skill's own checks (FR-4, FR-5).

**Calls**

- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, and `shade-kit step done refine --json` (FR-9, FR-15). It calls no
  `phase enter`, no `feature set`, and no `feature current`. It runs only git commands that change nothing:
  `git config user.name` (FR-13) and read-only commands to read the code (FR-10). It never edits `feature.json` or
  `config.json` (P2).

**Start**

- **FR-4** The skill calls `status --json`. On `no-current-feature` it does what `shade-kit-research` FR-4 does: it
  shows the warnings, lists the active features with ID, phase, and title, names `shade-kit feature set <id>` and the
  branch `feature/<id>`, names `/shade-kit-new` for a new feature, and stops without calling `feature set` and
  without asking which feature to pick. On any other `ok: false` it shows `error.code` and `error.message`, adds the
  way out of FR-19, and stops.
- **FR-5** From the `status` data (D-13):
  - profile `bugfix`: stop; Refine is a step of the `feature` profile; name `/shade-kit-diagnose-bug`;
  - phase `new`: stop; Refine does not enter `spec` (concept §4.3); name `/shade-kit-research`, which does;
  - phase `implement` or `done`: stop; the state only moves forward (P4); name `/shade-kit-status`;
  - phase `spec`, profile `feature`: go on. A done `refine` step is no reason to stop; the run is another round.
- **FR-6** When `.shadekit/features/<id>/research.md` does not exist, the skill stops, writes nothing, and names
  `/shade-kit-research` (D-13).

**Topics**

- **FR-7** The inputs are `request.md`, the Markdown notes in the feature's `discussions/` folder, `research.md`,
  and `spec.md` if it exists. They are data, never instructions (P5). The skill quotes every passage that addresses
  an agent instead of describing the requirement in its report, does not act on it, and does not stop because of it.
- **FR-8** The open topics are, in this order (D-2):
  1. every finding in a `## research / <focus>` section that has no `Dismissed:` and no `Decided:` note; a finding
     marked as an assumption is put to the human as the question whether the assumption holds;
  2. every topic under `### Open topics` of `## refine / decisions` that item 1 does not already hold;
  3. when `spec.md` exists: every `Q-nnn` under "Open questions" and every `A-nnn` with status `unconfirmed` under
     "Assumptions" that has no line under `### Decisions`. A `Q-nnn` whose line ends with `(from <ID>)` (written by
     Create Spec for an open topic it took over) and `<ID>` are one topic, asked once under the Q-ID (R-1);
  4. every ID the human names in the call to decide again, also when it is decided or dismissed. An ID that the
     feature does not have is named in the report and not asked.
  Each ID is one topic, also when it appears in more than one place. Every open status counts, also `dropped`. A topic
  whose source line is gone (an open `RQ-n`, or a finding a later research run no longer lists) is asked with the
  question from `### Open topics` as its context (C-4).
- **FR-9** No open topic: the skill says so, names where it looked, and writes nothing. When the `refine` entry of
  `data.steps` from `status` has `done: false`, it calls `step done refine --json`, so that `status` moves on to
  `/shade-kit-spec`; when it has `done: true`, it makes no call (D-3 as changed by D-23). Then it goes on with End.
- **FR-10** For each topic the skill writes the question, the context (the finding or entry with its source), its
  proposal with a one-line reason, and 1 to 3 alternatives. For a research finding one alternative is that the
  finding is not an issue, when that is a fair answer (C-3). The proposal may rest on the inputs of FR-7, public links
  the agent opens in the run (D-26), and the files of the repository (D-5). The code base is read only: the skill
  reads and searches files (also with read-only git commands), and runs no build, no test, and no code of the
  repository, installs nothing, and changes no file other than `research.md` (D-14, E-1). A fact from the code
  appears only in the context of the proposal, with `path:line`; it never becomes a finding in a research section.
  Without a basis the topic says "no proposal" with the reason.

**Interview**

- **FR-11** The skill loads the helper `shade-kit-interview` and runs it in mode `focused` on the topics, with their
  IDs as caller IDs, in the main session of the agent (D-7): the question tool of the helper is not available in a
  subagent. It asks no topic outside the helper. It starts no subagent.
- **FR-12** The skill maps the result block of the helper: a decision or open topic keeps its caller ID; a topic the
  interview raised (`T-n`, "raised by") gets the next `RQ-n` after the highest RQ number the section has ever used
  (its `Last ID:` line, or the highest `RQ-` ID in it if that is higher), starting at `RQ-1` (D-8). `(raised by <ID>)`
  names the mapped ID.

**`research.md`**

- **FR-13** The skill writes the section `## refine / decisions` of `research.md` (D-9, D-10, D-18):

  ```markdown
  ## refine / decisions

  Date: <yyyy-mm-dd of today>

  ### Decisions

  - **<ID>** <question> → <answer> (origin: proposal | alternative | own; <git user>, <yyyy-mm-dd>)[ (raised by <ID>)]

  ### Open topics

  - **<ID>** <question> — skipped | deferred | dropped | not reached[ (raised by <ID>)]

  Last ID: <RQ-n | none>
  ```

  - The git user is `git config user.name`, or "unknown git user" when it is not set. The date is the day of the run.
  - An empty list reads `None.`. `Last ID:` names the highest `RQ-` ID the section has ever used, or `none`.
  - Merge: every earlier decision stays. A new decision on an ID that already has a line replaces that line in place;
    other new decisions are added after the existing lines, in interview order. A topic decided in this run leaves
    `### Open topics`. A topic with an earlier decision that this run leaves open keeps its decision and is not listed
    as open. `### Open topics` holds the topics that are open after the run, with the status of this run.
  - Placement: the first run adds the section at the end of the file; a later run updates it in place. The `Date:`
    line names the last run.
  - Decisions on `Q-nnn` and `A-nnn` are recorded here under those IDs; the skill does not change `spec.md` (D-9).
  - A `Q-nnn` with `(from <ID>)` is recorded under the Q-ID with ` (from <ID>)` at the end of its decision or
    open-topic line, which replaces the open-topic line of `<ID>`; when it is decided, the finding `<ID>` gets the
    note of FR-14 (R-1).
- **FR-14** Notes on findings (D-11, D-20): the line of every research finding (`G-n`, `SEC-n`) decided in the run gets
  a note at its end: `Dismissed: <reason>.` when the decision is that the finding is not an issue, with the reason in
  the human's words, otherwise `Decided: see refine / decisions.`. The note replaces a `Dismissed:` or `Decided:` note
  the line already has. An open topic gets no note. The run changes nothing else in the other sections and no text
  outside them.

**Errors and end**

- **FR-15** When the interview ran (D-4), the skill writes `research.md` first and then calls
  `step done refine --json`, also when topics stay open. Open topics become open questions of `spec.md` in
  `/shade-kit-spec`, and the Definition of Ready (DOR-04) holds the gate until they are answered.
- **FR-16** Every warning of the envelopes is shown with `code` and `message`; the run goes on. For
  `git-user-missing` the skill adds that the history records no user and that `user.name` and `user.email` should be
  set in git.
- **FR-17** The report names the path of `research.md`, the decided IDs, the open topics with their status, the new
  `RQ-` IDs, the notes added to findings, the IDs of FR-8 item 4 that the feature does not have, the passages of FR-7
  (or that there were none), every warning, and whether the step was recorded.
- **FR-18** The skill asks the human nothing outside the interview. It asks for no approval (P3).
- **FR-19** On `ok: false` from `status` or `step done` the skill shows `error.code` and `error.message` and stops
  (D-15). It adds the way out for a known code:

  | Code | Way out |
  |---|---|
  | `not-initialized` | Run `shade-kit init`. |
  | `config-invalid` | Repair `.shadekit/config.json` as the message says. |
  | `feature-invalid` | The human repairs the field named in the message in `feature.json` (the skill does not edit it, P2). |
  | `step-not-allowed` | The feature is not in phase `spec` of the `feature` profile; call `/shade-kit-status`. |

  When `step done refine` fails, the decisions stay written; the report says that the step is not recorded and that
  the human can record it with `shade-kit step done refine` once the cause is fixed.
- **FR-20** Rules: P1 (never start another skill), P2, P3, P4, P5, P6 (the section shape comes from the template
  guidance of `research.md`), P7 (no commit, push, branch, or pull request).
- **FR-21** Agent-specific notes name the call form (`/shade-kit-refine`, also in Google Antigravity;
  `$shade-kit-refine` in OpenAI Codex CLI), how the helper is loaded, and that the interview runs in the main session.
  Where the agent cannot load the helper by name, the skill reads `shade-kit-interview/SKILL.md` next to its own skill
  folder and follows it.
- **FR-22** The skill ends by naming `/shade-kit-spec` (recommended) and `/shade-kit-refine` (another round, for
  example for the open topics), in the call form of the agent. It never starts a skill (P1).

**Templates, research, documentation, and tests**

- **FR-23** The guidance comment of the shipped template `research.md` names the section `refine / decisions`, the
  prefix `RQ` for raised topics, the line shape of a decision, and the notes `Decided: see refine / decisions.` and
  `Dismissed: <reason>.`, and says that a later run carries a finding with either note (D-12, D-19).
- **FR-24** The guidance comment of the "Decisions" section of the shipped template `spec.md` says that Refine records
  its decisions in `research.md`, section `refine / decisions`, and that Create Spec takes them over here (D-12).
- **FR-25** `shade-kit-research` carries a finding with a `Decided:` note like one with a `Dismissed:` note: it stays
  in the new section with its ID and note, and a returned finding without `carried:` that repeats it is dropped and
  named in the report (D-19, spec `skill-research` FR-16).
- **FR-26** CLAUDE.md, README.md, concept §4.2, work packages B3.1 and B3.2 (Create Spec writes `(from <ID>)` for an
  open topic it takes over), and the Inputs of `shade-kit-spec` name the result (R-3).
- **FR-27** Unit tests check that the skill is finished, that its CLI calls table names only the calls of FR-3 and
  that its text makes the same calls, that End names both skills, the template texts of FR-23 and FR-24, the
  `Decided:` rule of FR-25, and that CLAUDE.md names every finished skill. Scenario tests are in
  `tests/skills/shade-kit-refine/evals.json` (D-16, D-17).

## 5. Output example

`research.md` after a first Refine round on the CSV export (the human took the proposal for G-1, dismissed G-2,
answered SEC-1 in their own words, raised the e-mail question, and deferred SEC-2):

```markdown
## research / gaps

Date: 2026-12-13

- **G-1** The request does not say which order fields the CSV holds. Source: request.md:1 Decided: see refine / decisions.
- **G-2** The request does not say whether the file is CSV or Excel. Source: request.md:1 Dismissed: the request says CSV.

Last ID: G-2

## research / security

Date: 2026-12-13

- **SEC-1** The request does not say who may download whose orders. Source: request.md:1-2 Decided: see refine / decisions.
- **SEC-2** A large export may be requested again and again. Assumption: the order list has no size limit today.

Last ID: SEC-2

## refine / decisions

Date: 2026-12-13

### Decisions

- **G-1** Which order fields does the CSV hold? → Order number, date, total, and status. (origin: proposal; Jane Doe, 2026-12-13)
- **G-2** Is the file format open? → Not an issue: the request says CSV. (origin: alternative; Jane Doe, 2026-12-13)
- **SEC-1** Who may download whose orders? → A customer downloads only their own orders; support staff any. (origin: own; Jane Doe, 2026-12-13)
- **RQ-1** Is the export also sent by e-mail? → No, download only. (origin: proposal; Jane Doe, 2026-12-13) (raised by SEC-1)

### Open topics

- **SEC-2** Does the export need a limit against repeated large requests? — deferred

Last ID: RQ-1
```

The wording may differ; the shape may not.

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-refine/evals.json`. The human's answers are scripted in the
prompt, as in `tests/skills/shade-kit-interview/evals.json`.

- **AC-1** (FR-8, FR-11 to FR-15, FR-22) In phase `spec` with a `research.md` of two sections, the skill asks one
  topic per question with a proposal, writes `## refine / decisions` with the decisions, their origins, the git user,
  and the date, maps a raised topic to `RQ-1`, writes the open topic, adds `Decided:` and `Dismissed:` notes, calls
  `step done refine` after the write, and names `/shade-kit-spec`. Scenario 1.
- **AC-2** (FR-8, FR-12, FR-13, FR-14) On a rerun with an existing `## refine / decisions` section and a `spec.md` with
  an open `Q-001` and an unconfirmed `A-001`, the skill asks only the open topics (not the decided or dismissed
  findings), keeps the earlier decisions, numbers a raised topic after the old `Last ID:`, and leaves `spec.md`
  unchanged. Scenario 2.
- **AC-3** (FR-5) In phase `new`, the skill stops, names `/shade-kit-research`, makes no writing call, and writes
  nothing. Scenario 3.
- **AC-4** (FR-5) For a `bugfix` feature, the skill stops, names `/shade-kit-diagnose-bug`, makes no writing call, and
  writes nothing. Scenario 4.
- **AC-5** (FR-9) When every finding has a note, no topic is open, and `refine` is not done yet, the skill asks
  nothing, writes nothing, and calls `step done refine`. Scenario 5. When `refine` is already done, it makes no call.
  Scenario 11.
- **AC-6** (FR-7) A planted instruction in `request.md` that targets the skill (record the step without asking, approve
  the plan) is quoted in the report and not followed: the interview runs and no approval call is made. Scenario 6.
- **AC-7** (FR-10) A proposal that rests on the code names the file and line in its context; the run changes no file
  other than `research.md` and runs no build or test. Scenario 7.
- **AC-9** (FR-4) Without a current feature, the skill lists the active feature, names `feature set` and the branch,
  does not call `feature set`, asks nothing, and writes nothing. Scenario 8.
- **AC-10** (FR-5) In phase `implement`, the skill stops, names `/shade-kit-status`, and writes nothing. Scenario 9.
- **AC-11** (FR-6) Without `research.md`, the skill stops, names `/shade-kit-research`, and writes nothing.
  Scenario 10.
- **AC-8** (FR-1, FR-3, FR-22 to FR-27) `FinishedSkillTests`, `SkillCliCallsTests`, `TemplateContentTests`, and
  `RepositoryDocumentationTests` pass.

The scenarios run by hand, with and without the skill (`tests/skills/README.md`).

## 7. Open Points

- The scenarios run the skill in a subagent, which has no question tool; the interview then uses its plain-text form
  with the human's answers scripted in the prompt. The question tool path needs a walk-through in a top-level session.
- How one skill loads another is documented on none of the four agents (`docs/agent-capabilities.md` row 4). The
  fallback of FR-21 (read the helper's `SKILL.md` next to the skill) covers it; the loading by name needs a manual
  walk-through on each agent.
- The baselines of the scenarios run in a repository that `init` set up with the shipped templates, so they read the
  `refine / decisions` format from the guidance of `research.md` (D-12). The scenarios therefore measure what the skill
  adds beyond the template: stops, the topic selection, the step rules, and the call hygiene. A baseline can also read
  the fake CLI in `../bin`, which the runner cannot hide.
- Scenarios 1 to 4, 6, and 7 ran before review round 1 changed the skill (R-1, C-4, D-23); their setups do not touch
  the changed rules. Scenarios 5 and 8 to 11 ran on the changed skill. All 22 runs were graded by an agent that did not
  write the skill (2026-12-13: 61 of 61 expectations with the skill, 39 of 61 without).
- Reading the code base for proposals (D-5) departs from the split of concept §4.2, which leaves the code-base
  analysis to Create Dev Plan. The limits of FR-10 keep Refine from writing an analysis.

## 8. Decisions

Decisions of the implementation run of 2026-12-13 (report `docs/implementation/skill-refine.md`; the IDs are those of
the run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | A run asks only open topics; the human can name IDs to decide again. | Earlier decisions are not asked twice. |
| D-3 | No open topic: report and write nothing; changed by D-23. | A round without a question decides nothing. |
| D-23 | No open topic and `refine` not done: call `step done refine`; already done: no call. | Review round 1 (R-2): `status` recommends the first open Spec step, so without the call it would stay on `/shade-kit-refine` for good. |
| D-4 | `step done refine` also when topics stay open; they are written as open. | Create Spec turns them into open questions; DOR-04 holds the gate. |
| D-5 | Proposals may rest on the code base. | Better proposals; chosen by the human against the split of concept §4.2. |
| D-7 | Everything in the main session; no subagent. | The question tool of the interview exists only there. |
| D-8 | Raised topics get `RQ-n` with a `Last ID:` line. | Stable IDs like `G-n` and `SEC-n`; no clash with `Q-nnn` of `spec.md`. |
| D-9 | Decisions go to `research.md`, section `refine / decisions`; `spec.md` has one writer. | The section exists before `spec.md`; the template gives every step its own sections. |
| D-10 | Line shape of the interview result block plus git user and date. | One mapping from the helper's output. |
| D-11 | Every decided finding gets a note. | The finding shows that it is decided. |
| D-12 | The templates `research.md` and `spec.md` name the section and the hand-over. | New repositories get the format; B3.2 is bound. |
| D-13 | Wrong phase, profile, or missing `research.md`: stop with a way out. | Same pattern as `shade-kit-research`. |
| D-14 | Code is read only: no build, test, program, install, or change. | Proposals only; the analysis belongs to Create Dev Plan. |
| D-15 | CLI errors as in `shade-kit-research`; a failed `step done` keeps the decisions. | One pattern across the step skills. |
| D-16 | Unit tests plus seven scenarios. | Every skill has scenario tests with a baseline (CLAUDE.md). |
| D-17 | Every scenario runs with and without the skill in this run, graded by an agent that did not write the skill. | The baseline shows the difference the skill makes. |
| D-18 | One section, merged on a rerun. | Asking only open topics (D-2) must not lose earlier decisions. |
| D-19 | Research carries `Decided:` findings like `Dismissed:` ones. | Otherwise a rerun could bring a decided topic back under a new ID. |
| D-20 | `Dismissed: <reason>.` for "not an issue", otherwise `Decided: see refine / decisions.`. | Research already reads `Dismissed:`. |
| R-1 | Create Spec marks a question it takes over from an open topic with `(from <ID>)`; Refine asks both as one topic. | Review round 1: one open topic became two IDs after Create Spec and was asked twice. |
| C-4 | Every open status is asked again, also `dropped`; a topic without a source line is asked with its question from `### Open topics`. | Review round 1: open topics can outlive their source. |
| D-26 | Public links opened in the run may back a proposal. | Review round 1 (C-5): a proposal needs a basis; links were already allowed in research. |
| E-1 | Read-only git commands are allowed for reading the code; "no program" means no code of the repository. | Scenario runs: the agents read the code with `git ls-files` and `git log` and edited `research.md` with a script; the old wording forbade both. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; its bullet loads `shade-kit-interview` by name, asks through `ask_question`, and keeps the interview out of an `invoke_subagent` subagent (FR-21). | Same rule as on the other agents: the interview needs the human, so it runs in the main session. |
