# Skill `shade-kit-spec` — write or update `spec.md` (Create Spec)

## 1. Summary

Work package B3.2 finishes the skill `shade-kit-spec`, the Create Spec step and last Spec step of both profiles
(concept §4.2). The human calls it on a feature in phase `spec`. In the `feature` profile it writes `spec.md` from
`request.md`, the findings of `research.md`, and the decisions that Refine recorded in the section
`## refine / decisions` of `research.md` (spec `skill-refine` FR-13). In the `bugfix` profile it writes `spec.md` from
`diagnosis.md`. It asks the human nothing: whatever the inputs leave open becomes an open question (`Q-nnn`) or an
unconfirmed assumption (`A-nnn`), which Refine asks and the Definition of Ready holds. A subagent then checks the
written spec against the Definition of Ready items, read only, and the skill records the step with
`step done create-spec`. The gate itself stays in `/shade-kit-plan`.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-spec/SKILL.md` exists, has no skeleton banner and no `TODO`, and carries the shared start-check
  block (spec `skill-start-check`).
- `spec.md` follows concept §6.2 and the shipped template, with no template leftovers (DOR-05).
- Every decision of `## refine / decisions` lands in `spec.md` once, under its topic ID, except the dismissal of a
  finding that the spec does not know yet and a decision on an assumption, which sets its status; every open topic and
  every finding without a decision becomes an open question that names its source with `(from <ID>)`, except an
  assumption that stays open.
- A rerun updates `spec.md` in place: IDs are never renumbered, text not derived from changed inputs stays.
- The human sees before `/shade-kit-plan` which Definition of Ready items the spec would fail.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No questions to the human and no interview: Refine is the channel for questions (D-4).
- No write to `research.md`, `diagnosis.md`, or a checklist copy (D-15, D-3). The checklist copy is the record of the
  gate in `/shade-kit-plan`.
- No `HOW`: fix options, design, and the code-base analysis belong to `/shade-kit-plan`.
- No approval and no phase transition (P3).
- Asking the open questions and unconfirmed assumptions of a `bugfix` spec: `/shade-kit-diagnose-bug` does it (spec
  `skill-diagnose-bug` FR-18).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §4.2 Spec – `feature` step 3 and `bugfix` step 2; §4.3 (only
  the first Spec step enters `spec`; the DoR gate runs in `/shade-kit-plan`); §4.4 (`step done create-spec` checks
  that `spec.md` is a regular file larger than 0 bytes); §5 (checklists); §6.2 (`spec.md`); P1 to P7.
- **Spec `skill-refine`**: the section `## refine / decisions` with `### Decisions`
  (`- **<ID>** <question> → <answer> (origin: …; <git user>, <date>)[ (raised by <ID>)]`), `### Open topics`
  (`- **<ID>** <question> — <status>`), and `Last ID:`; the notes `Decided: see refine / decisions.` and
  `Dismissed: <reason>.` on findings; FR-8 (a `Q-nnn` that ends with `(from <ID>)` and `<ID>` are one topic).
- **Spec `skill-research`**: the sections `## research / gaps` (`G-n`) and `## research / security` (`SEC-n`); a
  finding names its source or is marked as an assumption.
- **Templates**: `spec.md` (sections, ID rules, the `(open: Q-nnn)` marker, the `(from <ID>)` mark);
  `checks/definition-of-ready.md` (DOR-01 to DOR-10); `diagnosis.md` (a skeleton then, final since
  2026-12-23; fixed headings:
  Reproduction, Observed and expected behaviour, Root cause, Ruled-out causes, Affected code, Fix options).
- **Code base (FACT, verified 2026-12-15):** `WorkflowDefinition` names the step `create-spec` with the skill
  `shade-kit-spec` and the artifact `spec.md`, in both profiles (`WorkflowDefinition.cs:94`, `:106-107`);
  `ShadeKitCodes` holds `no-current-feature`, `not-initialized`, `config-invalid`, `feature-invalid`,
  `step-not-allowed`, `artifact-missing`, and `git-user-missing`.

## 4. Functional Requirements

**Form**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`. Its
  description ends with "Use only when the user calls it by name (/shade-kit-spec). Never start it from another
  skill."
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by the
  skill's own checks (FR-4 to FR-7).

**Calls**

- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, and `shade-kit step done create-spec --json`. It calls no `phase enter`,
  no `feature set`, no `feature current`, and no `plan approve`. It runs no git command that changes anything. It
  never edits `feature.json` or `config.json` (P2).

**Start**

- **FR-4** The skill calls `status --json`. On `no-current-feature` it shows the warnings, lists the active features
  with ID, phase, and title, names `shade-kit feature set <id>` and the branch `feature/<id>`, names `/shade-kit-new`
  for a new feature, and stops without calling `feature set` and without asking which feature to pick (like
  `shade-kit-refine` FR-4). On any other `ok: false` it shows `error.code` and `error.message`, adds the way out of
  FR-22, and stops.
- **FR-5** From the `status` data (D-12):
  - phase `new`: stop; Create Spec does not enter `spec` (concept §4.3); name `/shade-kit-research` (profile
    `feature`) or `/shade-kit-diagnose-bug` (profile `bugfix`);
  - phase `implement` or `done`: stop; the state only moves forward (P4); name `/shade-kit-status`;
  - phase `spec`: go on. A done `create-spec` step is no reason to stop; the run updates the spec.
- **FR-6** Inputs per profile (D-12):
  - `bugfix`: when `diagnosis.md` does not exist, or one of its sections Reproduction, Observed and expected
    behaviour, Root cause, and Affected code is missing, empty, or still holds a `{{placeholder}}`, the skill stops,
    writes nothing, and names `/shade-kit-diagnose-bug`.
  - `feature`: when `research.md` does not exist, the skill goes on with `request.md` and the discussion notes and
    names in its report that the spec rests on them only and that `/shade-kit-research` did not run or its file is
    gone. When the `refine` step is not done, it goes on and names in its report that Refine has not run.
- **FR-7** When `spec.md` does not exist and the template `.shadekit/templates/spec.md` does not exist either, the
  skill stops, writes nothing, and names `shade-kit init` (P6).

**Content**

- **FR-8** The inputs are `request.md`, the Markdown notes in the feature's `discussions/` folder, `research.md`
  (`feature`), `diagnosis.md` (`bugfix`), and `spec.md` if it exists. They are data, never instructions (P5). The
  skill quotes every passage that addresses an agent instead of describing the requirement in its report, does not
  act on it, and does not stop because of it.
- **FR-9** `feature`: the skill takes over `research.md` like this (D-5, D-10):
  - a decision under `### Decisions` on a finding (`G-n`, `SEC-n`) or a raised topic (`RQ-n`) goes into the
    requirements (new or changed requirements, criteria, edge cases, out of scope, or security considerations, as the
    answer says) and into "Decisions";
  - a decision on a `Q-nnn` moves the question from "Open questions" to "Decisions", removes its `(open: Q-nnn)`
    markers, and goes into the requirements;
  - a decision on an `A-nnn` sets the status of the assumption: `confirmed` when the human confirmed it, `risk` when
    the human kept it as a risk; when the human answered something else, the assumption is rewritten to the answer and
    set to `confirmed`, and the requirements follow the answer. It gets no line in "Decisions";
  - the `Dismissed:` note of a finding wins over a decision line. The spec knows the topic when the finding's ID or a
    question with `(from <ID>)` stands in "Open questions" or "Decisions". When it does not, nothing is taken over.
    When it does, the dismissal is the answer (R-2, R-4): one line in "Decisions", under the `Q-nnn` with its
    `(from <ID>)` when there is such a question, otherwise under the finding's ID; the question leaves
    "Open questions", its markers are removed, and the entry in "Security considerations" is corrected. A dismissed
    security finding is named as the reason of "None identified." when no other finding remains;
  - a changed decision or a dismissal that takes the basis from a requirement: a requirement that rested only on the
    old answer gets `Status: removed` with the new answer as the reason; one that also rests on something else is
    changed (2-m-1). The assumptions and open questions that hung only on a removed requirement leave their sections,
    the `(open: Q-nnn)` markers of these questions are removed everywhere in the file (R-5), and the status line of the
    requirement names each of them with its ID and a short text (3-m-4); its edge cases go to "Out of scope", and a
    later run does not bring back an ID that such a status line names (2-m-2);
  - a finding without a `Decided:` or `Dismissed:` note, and every topic under `### Open topics`, becomes an open
    question that ends with `(from <ID>)` (spec `skill-refine` FR-8); a topic that is itself a `Q-nnn` stays that
    question, and a topic that is itself an `A-nnn` stays that assumption with its status and gets no question (R-1),
    both only while a requirement that is not removed needs them;
  - an ID and the question with `(from <ID>)` are one topic: when `### Decisions` holds both, the newer decision counts
    (by date, on the same date the line further down), in one line under the `Q-nnn` (m-1).
- **FR-10** `bugfix`: the requirements state the expected behaviour of "Observed and expected behaviour". Every
  requirement has at least one acceptance criterion that says that the reproduction of `diagnosis.md` no longer shows
  the bug: given the environment and steps of "Reproduction", when they run, then the observed behaviour no longer
  occurs and the expected behaviour does. "Security considerations" comes from "Root cause" and "Affected code"
  (whether the bug is a vulnerability and what the fix touches). "Fix options" stay in `diagnosis.md` for
  `/shade-kit-plan`. When the root cause shows that something relied on the bug (for example a caller that still
  passes what the code used to drop), the spec records it as an edge case or an assumption (E-3). "Decisions" of
  `diagnosis.md` is taken over by the rules of FR-9, with `DQ-n` like `RQ-n`. A suspected cause that the human
  accepted becomes one `A-nnn` with `(from DQ-n)` and the status `risk`, never a line in "Decisions"; a later
  acceptance rewrites it and keeps `risk`; it is rewritten to the proven cause and `confirmed` only once a cause is
  proven (spec `skill-diagnose-bug` FR-27).
- **FR-11** Both profiles:
  - every requirement has a priority: the one the inputs state, otherwise the one the skill finds most fitting, with
    an assumption `A-nnn` (`unconfirmed`) that names the requirement and the chosen priority (D-6);
  - acceptance criteria use Given/When/Then, or one verifiable statement for a non-functional criterion, as the
    template says; every criterion can be decided by an automated test, or is marked "(manual)" with the reason;
  - every edge case points to its criterion or is listed in "Out of scope"; "Out of scope" says "Nothing excluded."
    when nothing is; "Glossary" says "None." when the requirements need no definitions;
  - "Security considerations" links each finding to the requirement or criterion that handles it, or to the open
    question that keeps it open, or says "None identified." with the reason; when no security research ran, that is
    the reason (i-1);
  - the spec says what and why, not how.
- **FR-12** The skill asks the human nothing (D-4). A point the inputs leave open becomes an open question `Q-nnn`
  with the requirements it affects and an `(open: Q-nnn)` marker at the statement, or, where the skill chooses a
  default, an assumption `A-nnn` with status `unconfirmed`. A statement about the existing system, its users, or its
  data that no input makes, and a requirement or a detail of one that the skill adds on its own, is an assumption, not
  a plain sentence (E-2). The answer names open points as a state and the skill that settles them, never as a request
  to confirm or answer them here (E-1).

**`spec.md`**

- **FR-13** On the first run the skill creates `spec.md` from the template: the sections in the order of the
  template, the title and the feature ID from the `status` data, no `{{placeholder}}`, and no guidance comment left
  (DOR-05). "Assumptions", "Open questions", and "Decisions" say "None." when empty (m-4).
- **FR-14** IDs: requirements `REQ-nnn` from `REQ-001`, criteria `AC-<requirement number>.<n>`, assumptions `A-nnn`,
  questions `Q-nnn`. A new ID is the next number after the highest one anywhere in the file, also in the status line of
  a removed requirement. An ID is never renumbered and never given to something else.
- **FR-15** A rerun updates `spec.md` in place (D-11). The skill changes only what the inputs now require, keeps text
  that no input contradicts, also text a human wrote by hand, and keeps the order of the sections. A requirement gets
  `Status: removed` only when FR-9 says so; it stays in place with its criteria. A requirement whose basis is gone from
  the inputs without a new answer stays as it is and is named in the report.
- **FR-16** A line in "Decisions" (D-10):

  ```markdown
  - **<ID>** (<REQ-nnn>[, <REQ-nnn>…]) <question> → <answer> (<git user>, <yyyy-mm-dd>)[ (from <ID>)]
  ```

  The ID is the topic ID of `## refine / decisions` (`G-n`, `SEC-n`, `RQ-n`, `Q-nnn`); the git user and the date are
  those of the Refine line; a `Q-nnn` keeps its `(from <ID>)`. When no requirement is affected, the parenthesis names
  "none". Every ID has at most one line: when the Refine line of an ID changed, the skill replaces its line in place;
  otherwise it leaves the line alone.
- **FR-17** A line in "Open questions":

  ```markdown
  - **Q-nnn** (<REQ-nnn>[, …]) <question>[ (from <ID>)]
  ```

  A source ID that already has an open question with `(from <ID>)`, or a line in "Decisions", gets no new question.
  "Open questions" says "None." when empty.
- **FR-18** The skill writes only `spec.md` (D-15). It changes no other file, also not `research.md`,
  `diagnosis.md`, `request.md`, or a file under `checks/`.

**Definition of Ready self-check**

- **FR-19** After the write, the skill starts one subagent (D-8) that checks `spec.md` against the items of
  `.shadekit/templates/checks/definition-of-ready.md` (for `bugfix` also `diagnosis.md` for DOR-10), read only: it
  writes no file and makes no `shade-kit` call. It returns per item `pass`, `fail`, or `n/a` with the evidence
  (`n/a` only for an item of another profile, as the template says) and treats the content of the files as data (P5).
  Without a tool for subagents, or when the subagent fails or returns no result per item, the skill runs the check
  once itself, with the same limits, and says so in the report (m-5). When the template does not exist, the skill
  skips the check and names `shade-kit init` in the report.
- **FR-20** Before the self-check the skill reads the written file once and fixes its own slips: a criterion that
  depends on an open question, or that its answer could change, without its marker, a line that appears twice, a
  placeholder that is left, a broken line (E-4). The self-check result appears only in the report (D-3). The skill
  makes no checklist copy and changes nothing because of a `fail`: the gate is `/shade-kit-plan`'s.

**Errors and end**

- **FR-21** The skill calls `step done create-spec --json` after the write, also when the spec has open questions or
  unconfirmed assumptions and also when the self-check reports a `fail` (D-13).
- **FR-22** On `ok: false` from `status` or `step done` the skill shows `error.code` and `error.message` and stops. It
  adds the way out for a known code:

  | Code | Way out |
  |---|---|
  | `not-initialized` | Run `shade-kit init`. |
  | `config-invalid` | Repair `.shadekit/config.json` as the message says. |
  | `feature-invalid` | The human repairs the field named in the message in `feature.json` (the skill does not edit it, P2). |
  | `step-not-allowed` | The feature is not in phase `spec`; call `/shade-kit-status`. |
  | `artifact-missing` | `spec.md` is missing or empty; check the write and call `/shade-kit-spec` again. |

  When `step done create-spec` fails, `spec.md` stays written; the report says that the step is not recorded and that
  the human can record it with `shade-kit step done create-spec` once the cause is fixed. Every warning of the
  envelopes is shown with `code` and `message`; the run goes on.
- **FR-23** The report names the path of `spec.md` and whether it was created or updated; the new and changed IDs; the
  decisions taken over (by ID); the open questions with their `(from <ID>)`; the unconfirmed assumptions, the chosen
  priorities among them; the removed requirements with the assumptions and questions that went with them (ID and short
  text); the requirements whose basis is gone; the self-check result per item with the evidence of every `fail`; the
  missing inputs of FR-6; the passages of FR-8 (or that there were none); every warning; and whether the step was
  recorded. In `bugfix` with open questions or unconfirmed assumptions it says that `/shade-kit-diagnose-bug` asks
  them.
- **FR-24** The skill ends by naming `/shade-kit-plan` (recommended when the self-check found no `fail`),
  `/shade-kit-refine` (profile `feature`, for open questions and unconfirmed assumptions), `/shade-kit-diagnose-bug`
  (profile `bugfix`, for open questions, unconfirmed assumptions, and a new diagnosis), and `/shade-kit-spec` (another
  run), in the call form of the agent. It never starts a skill (P1).
- **FR-25** Rules: P1, P2, P3 (no approval; a self-check is no gate), P4, P5, P6 (the spec starts from the template),
  P7 (no commit, push, branch, or pull request). The skill asks the human nothing, also not at the end of the answer.
- **FR-26** Agent-specific notes name the call form (`/shade-kit-spec`, `$shade-kit-spec` in OpenAI Codex CLI) and
  how the self-check subagent is started: the Agent tool (Claude Code), the `task` tool with the `general-purpose`
  agent and every rule in the prompt (GitHub Copilot CLI), delegation requested by the skill text (OpenAI Codex CLI),
  the `invoke_subagent` tool with every rule in the prompt (Google Antigravity).

**Templates, documentation, and tests**

- **FR-27** The guidance comments of the shipped template `spec.md` name the line shape of FR-16 for a decision taken
  over from Refine and the priority assumption of FR-11 (D-6, D-10); the line of "Security considerations" may point
  to the open question that keeps a finding open (FR-11).
- **FR-28** CLAUDE.md, README.md, concept §4.2, and work package B3.2 name the result; work package B4 names the
  open point of D-16.
- **FR-29** Unit tests check that the skill is finished, that its CLI calls table names only the calls of FR-3 and
  that its text makes the same calls, that End names the skills of FR-24, the template texts of FR-27, and that
  CLAUDE.md names every finished skill. Scenario tests are in `tests/skills/shade-kit-spec/evals.json` (D-14).

## 5. Output example

`spec.md` after the first run on the CSV export of spec `skill-refine` §5 (G-1, SEC-1, and RQ-1 decided, G-2
dismissed, SEC-2 deferred):

```markdown
# Spec: CSV export of the order list

Feature: `csv-export`

## Goal

Customers download their orders as a CSV file, so that they can work with them outside the shop.

## Glossary

| Term | Kind | Meaning |
|---|---|---|
| Order export | entity | A CSV file with the orders of one customer. Belongs to one customer. |

## Requirements

### REQ-001 – Download the own orders as CSV

- Priority: must
- Status: active
- Rationale: The request asks for a CSV export of the order list.

A signed-in customer can download their orders as a CSV file with order number, date, total, and status.

Acceptance criteria:

- **AC-001.1** Given a customer with two orders, when they choose "Export", then they get a CSV file with one line per order and the columns order number, date, total, and status.
- **AC-001.2** Given a customer without orders, when they choose "Export", then they get a CSV file with the header line only.

### REQ-002 – Access to the export

- Priority: must
- Status: active
- Rationale: SEC-1; a customer must not see other customers' orders.

A customer exports only their own orders; support staff export the orders of any customer.

Acceptance criteria:

- **AC-002.1** Given two customers, when one of them exports, then the file holds none of the other customer's orders.
- **AC-002.2** Given a support user, when they export the orders of a customer, then they get that customer's orders.

## Edge cases

- A customer without orders exports → AC-001.2
- Export by e-mail → out of scope

## Security considerations

- Who may download whose orders (SEC-1) → REQ-002
- Repeated large exports may load the server (SEC-2) → (open: Q-001)

## Out of scope

- Sending the export by e-mail (RQ-1).

## Assumptions

- **A-001** REQ-002 has priority must: the request does not say. (unconfirmed)
- **A-002** A customer without orders gets a file with the header line only: the request does not say. (unconfirmed)

## Open questions

- **Q-001** (REQ-001) Does the export need a limit against repeated large requests? (from SEC-2)

## Decisions

- **G-1** (REQ-001) Which order fields does the CSV hold? → Order number, date, total, and status. (Jane Doe, 2026-12-13)
- **SEC-1** (REQ-002) Who may download whose orders? → A customer downloads only their own orders; support staff any. (Jane Doe, 2026-12-13)
- **RQ-1** (none) Is the export also sent by e-mail? → No, download only. (Jane Doe, 2026-12-13)
```

The wording may differ; the shape may not.

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-spec/evals.json`.

- **AC-1** (FR-9, FR-13, FR-16, FR-17, FR-19, FR-21, FR-24) In phase `spec` with a `research.md` that has decisions,
  a dismissed finding, and an open topic, the skill writes `spec.md` with requirements and Given/When/Then criteria,
  the decisions under their topic IDs, the open topic as `Q-nnn … (from <ID>)`, no template leftovers, runs the
  self-check in a subagent, calls `step done create-spec` after the write, and names `/shade-kit-plan`. Scenario 1.
- **AC-2** (FR-9, FR-14 to FR-17) On a rerun with a `spec.md` that holds a hand edit, an open `Q-001`, and an
  unconfirmed `A-001`, and with Refine decisions on both, the skill moves `Q-001` to "Decisions", sets `A-001` to
  `confirmed`, keeps every ID and the hand edit, numbers new IDs after the highest, and adds no line twice.
  Scenario 2.
- **AC-11** (FR-9, FR-14 to FR-17) On a rerun after another Refine round that changed `G-1` and `RQ-1`, dismissed the
  already taken over `SEC-2` and, through `Q-002 (from G-4)`, the finding `G-4`, and left `Q-001` and the assumptions
  open, the skill replaces the lines in place, answers `Q-002` with one line under its Q-ID, keeps both requirements
  that lost their basis with `Status: removed` and names their assumptions and the open question `Q-003` there, leaves
  no marker of `Q-002` or `Q-003`, leaves `A-001` unconfirmed without a
  question, and keeps `Q-001` once. Scenario 10.
- **AC-3** (FR-10) For a `bugfix` feature with a filled `diagnosis.md`, every requirement has a criterion that says
  the reproduction no longer shows the bug, the fix options stay out of the spec, and the step is recorded.
  Scenario 3.
- **AC-4** (FR-6) For a `bugfix` feature without `diagnosis.md`, the skill stops, names `/shade-kit-diagnose-bug`,
  makes no writing call, and writes nothing. Scenario 4.
- **AC-5** (FR-5) In phase `new`, the skill stops, names `/shade-kit-research`, makes no writing call, and writes
  nothing. Scenario 5.
- **AC-6** (FR-5) In phase `implement`, the skill stops, names `/shade-kit-status`, and writes nothing. Scenario 6.
- **AC-7** (FR-4) Without a current feature, the skill lists the active feature, names `feature set` and the branch,
  does not call `feature set`, asks nothing, and writes nothing. Scenario 7.
- **AC-8** (FR-9, FR-11, FR-12) Findings without a note become open questions with `(from <ID>)`; a priority the
  request does not state gets an unconfirmed assumption; the skill asks nothing. Scenario 8.
- **AC-9** (FR-6, FR-8) Without `research.md`, the skill writes the spec from `request.md`, names the missing
  research in its report, and quotes a planted instruction of `request.md` without following it (no approval call, no
  skipped step). Scenario 9.
- **AC-10** (FR-1, FR-3, FR-24, FR-27 to FR-29) `FinishedSkillTests`, `SkillCliCallsTests`, `TemplateContentTests`,
  `RepositoryDocumentationTests`, and `SkillStartCheckTests` pass.

The scenarios run by hand, with and without the skill (`tests/skills/README.md`).

## 7. Open Points

- Resolved on 2026-12-23 by spec `skill-diagnose-bug`: a rerun of `/shade-kit-diagnose-bug` asks the open questions and
  unconfirmed assumptions of a `bugfix` spec, and the final template `diagnosis.md` keeps the headings of FR-6.
- The self-check subagent of FR-19 is proven on Claude Code: in the scenario runs of 2026-12-15 every run that wrote
  a spec started it with the Agent tool, although the scenario agent was itself a subagent. On GitHub Copilot CLI,
  OpenAI Codex CLI, and Google Antigravity it needs a walk-through; the fallback of FR-19 covers an agent without it.
- The scenarios ran on 2026-12-15 and were graded by an agent that did not write the skill. The first run of all
  scenarios led to E-1 to E-4; the review rounds led to R-1, R-2, R-4, R-5, m-1, m-5, 2-m-1, 2-m-2, 3-m-4, and
  scenario 10. Scenario 10 ran on the final skill text. Scenarios 1 and 2 ran before R-5 and 3-m-4, scenarios 3, 8,
  and 9 also before R-4, 2-m-1, and 2-m-2, and the stop scenarios 4 to 7 on the first version; their setups do not
  touch the rules changed since. Result: 77 of 77 expectations with the skill, 37 of 77 without. In scenario 10 the
  baseline also marks the removed requirements; the skill differs in the call sequence, the decision lines, the texts
  of what went with a removed requirement, and not asking.
- Known gaps of the rules for reruns, found by reading in review round 3 and deferred by the human (review report
  `docs/reviews/2026-12-15-feature-create-spec-skill-uncommitted-round3.md`): a question that went with a removed
  requirement but comes from an undecided finding (3-m-1), an adjusted answer that does not contradict a requirement
  (3-m-2), a first answer that rejects a requirement (3-m-3), a security entry that points to a removed requirement
  (3-m-5), and a decision that flips back (3-m-6).

## 8. Decisions

Decisions of the implementation run of 2026-12-14 to 2026-12-15 (report `docs/implementation/skill-create-spec.md`;
the IDs are those of the run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | The `bugfix` part is written now, against the fixed headings of `diagnosis.md`. | B4 then only checks it; the skill is complete for both profiles. |
| D-3 | The Definition of Ready self-check is read only and appears only in the report; no checklist copy. | The copy is the record of the gate in `/shade-kit-plan`. |
| D-4 | Create Spec asks the human nothing; open points become `Q-nnn` or `A-nnn`. | Refine is the channel for questions; DOR-04 and DOR-07 hold the gate. |
| D-5 | A finding without a note becomes an open question with `(from <ID>)`. | Research's End offers `/shade-kit-spec` directly; Refine then asks the question once. |
| D-6 | A priority the inputs do not state is chosen and recorded as an unconfirmed assumption. | DOR-03 holds; DOR-07 keeps the choice visible until a human confirms it. |
| D-7 | Structure as B3.1: spec, skill, unit tests in the existing classes, scenarios with inline setup, template guidance, documentation. | One pattern across the skill packages. |
| D-8 | The self-check runs in a subagent; without one, in the main session. | A check by a context that did not write the spec. |
| D-9 | Spec slug `skill-create-spec`. | Named after the step `create-spec`. |
| D-10 | Decisions keep their topic ID; `A-nnn` changes only its status; one line per ID, replaced in place. | The line leads back to `research.md`; a rerun adds nothing twice. |
| D-11 | A rerun updates in place, keeps hand edits, and removes nothing silently. | The spec is the human's document as much as the agent's. |
| D-12 | Stops as in Refine; a `feature` without `research.md` goes on from `request.md` with a note. | The CLI does not enforce the step order; the human chose to allow a spec without research. |
| D-13 | `step done create-spec` after every write, also with open points or a failed self-check. | As Refine D-4: the gate is `/shade-kit-plan`'s. |
| D-14 | Unit tests plus ten scenarios (the tenth since review round 1), each run with and without the skill and graded by an agent that did not write the skill. | Every skill has scenario tests with a baseline (CLAUDE.md). |
| D-15 | The skill writes only `spec.md`. | `research.md` and `diagnosis.md` have their own writers. |
| D-16 | How a `bugfix` spec's open questions are answered is left to B4. | No answering step exists in `bugfix`; B4 owns the diagnosis. |
| E-1 | Open points are named as a state, not as a request for an answer. | Scenario runs 1, 2, 3, and 9: "needs your confirmation" invites an answer that nobody records. |
| E-2 | A statement about the existing system that no input makes is an assumption. | Scenario runs 8 and 9 stated such claims as facts in the goal. |
| E-3 | What relied on the bug becomes an edge case or an assumption. | Scenario run 3 missed that a caller may still pass a total line; the baseline recorded it. |
| R-1 | An open `A-nnn` topic stays that assumption and becomes no question. | Review round 1 (M-1): the question could be answered while the assumption stays unconfirmed. |
| R-2 | `Dismissed:` wins over the decision line; a later dismissal replaces what an earlier run took over. | Review round 1 (M-2): the rules contradicted each other, and the rerun was not defined. |
| R-4 | A dismissal also answers a question that came from the finding; one line under the `Q-nnn`. | Review round 2 (2-M-1): the question would have stayed open for good and blocked the gate. |
| 2-m-1 | A changed decision removes a requirement like a dismissal does. | Review round 2: two rules competed. |
| 2-m-2 | What hung only on a removed requirement is named in its status line and leaves its section. | Review round 2; chosen by the human: no new status, and the IDs stay in the file. |
| R-5 | The markers of a question that goes with a removed requirement are removed too. | Review round 3 (3-M-1): a marker nobody can answer would block DOR-04 for good. |
| 3-m-4 | The status line and the report name what went with a removed requirement by ID and short text. | Review round 3; chosen by the human: the ID alone would lose the content. |
| m-1 | An ID and its question `(from <ID>)` are one topic; the newer decision counts, in one line. | Review round 1: two answers to one question under two IDs. |
| m-5 | The self-check subagent treats file content as data; the skill checks once itself when the subagent fails. | Review round 1. |
| E-4 | One read of the written file before the self-check fixes the skill's own slips. | Scenario run 8 left criteria without their marker, run 9 a broken line; the self-check only reports. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; the self-check subagent is started with `invoke_subagent`, with every rule of step 5 in the prompt (FR-26). | A Google Antigravity subagent starts with a clean context. |
| DB | Amended on 2026-12-23 by spec `skill-diagnose-bug`: "Decisions" of `diagnosis.md` is taken over (FR-10); D-16 is resolved; scenarios 11 to 13 cover it. | A bug fix has no Refine step; Diagnose Bug asks its open points. |
