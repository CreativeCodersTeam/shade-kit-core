# Skill `shade-kit-plan` — pass the gate into Implement, write `plan.md`, and record the plan approval

## 1. Summary

Work package B5 finishes the skill `shade-kit-plan`, the first step of phase Implement for both profiles (concept
§4.2, §4.3). In phase `spec` it runs the gate: the Definition of Ready through `shade-kit-checklist`, then the human's
approval, then `phase enter implement`. In phase `implement` it analyses the code base, runs the quality commands
once, puts the decisions that need a human to the human, writes `plan.md`, lets a subagent check it, and records the
step with `step done create-dev-plan`. Then it asks for the plan approval and records it with `plan approve`. A later
call picks up where the feature stands: it only fetches a missing approval, or changes an approved plan after it has
explained what the
change resets.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-plan/SKILL.md` has no skeleton banner and no `TODO`, and carries the shared start-check block (spec
  `skill-start-check`).
- No approval is recorded without the human's answer to the question that asks for it (P3).
- The human decides what is hard to undo, what is fundamental, and what may affect something that exists; the plan shows
  who made each decision.
- Every acceptance criterion of the spec has a proving test and a task in the plan, or is marked manual.
- The templates `plan.md` and `checks/definition-of-done.md` fit what the skill writes.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No code, no test, and no installed dependency: `shade-kit-implement` does the work.
- No way back to phase `spec` (P4). A gap in the spec found while planning is closed in `spec.md` (FR-17).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §4.2 Implement, §4.3 (two approvals: Spec → Implement and the
  plan), §4.4 (preconditions and the reset by a new plan), §6.3 (`plan.md`); P1 to P8.
- **CLI** (spec `cli-phase-commands`): `phase enter implement` needs step `create-spec` and is the record of the
  approval (FR-42, FR-44). `step done create-dev-plan` needs `plan.md` and resets an approval and the step
  `implement-dev-plan` with the warning `plan-approval-reset` (FR-23, FR-26). `plan approve` needs step
  `create-dev-plan` (FR-31). `step done create-spec` is refused in phase `implement` (FR-21).
- **Helpers:** `shade-kit-checklist` returns `## Checklist result` (spec `skill-checklist` §5); `shade-kit-interview`
  returns `## Interview result` in mode `focused` (spec `skill-interview`). The interview never asks for an approval.
- **`diagnosis.md`** (spec `skill-diagnose-bug`): "Regression test" holds the code of a test that was seen failing, "Fix
  options" the options with a recommendation. An older file may lack "Regression test".
- **Readers of `plan.md`:** `shade-kit-implement` (tasks, quality commands, coverage matrix), `shade-kit-review`, and
  the Definition of Done (DOD-01, DOD-02, DOD-04, DOD-07).

## 4. Functional Requirements

**Form and calls**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`. It stays below
  24,000 bytes, where Google Antigravity cuts a preloaded skill (`docs/agent-capabilities.md`, row 1). Its description
  ends with "Use only when the user calls it by name (/shade-kit-plan). Never start it from another skill."
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by FR-4 to
  FR-6.
- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, `shade-kit phase enter implement --json`,
  `shade-kit step done create-dev-plan --json`, and `shade-kit plan approve --json`. The helper `shade-kit-checklist`
  makes its own call. The skill never edits `feature.json` or `config.json` (P2) and runs only git commands that read
  (P7).

**Start**

- **FR-4** The skill calls `status --json`. On `no-current-feature` it acts like `shade-kit-research` FR-4 (warnings,
  list of active features, `feature set <id>`, branch `feature/<id>`, `/shade-kit-new`, stop without a question). On any
  other `ok: false` it shows `error.code` and `error.message`, adds the way out of FR-27, and stops.
- **FR-5** Phase `new`: stop, name the first Spec step of the profile. Phase `done`: stop, name `/shade-kit-status`.
  Phase `spec` while `create-spec` is not done: stop, name `/shade-kit-spec`; the CLI would refuse the transition after
  the human had approved it. When `plan.md` is missing and its template too, the skill stops before the gate and names
  `shade-kit init`. When `spec.md` is missing in phase `implement`, it stops and says so.
- **FR-6** What the run does (D-4):

  | State | Run |
  |---|---|
  | Phase `spec`, `create-spec` done | gate (FR-7 to FR-9), plan (FR-10 to FR-23), approval (FR-24, FR-25) |
  | Phase `implement`, `create-dev-plan` not done | plan, approval; an existing `plan.md` is completed, not replaced |
  | `create-dev-plan` done, plan not approved | approval only. When the plan does not cover the active criteria of `spec.md`, holds a placeholder or a line "Change in progress", is missing or empty, or the human asks for a change in the call: update the plan first |
  | Plan approved | FR-26 |

**Gate**

- **FR-7** The skill loads `shade-kit-checklist` with `dor`. On `fail`, also with `Waiting for: human only`, it lists
  every failed item with its evidence, names the skill that closes it (`/shade-kit-refine`, which needs `research.md`
  of `/shade-kit-research`, or `/shade-kit-diagnose-bug`; then `/shade-kit-spec`), and ends without a question about
  the transition. After a stop of the helper it shows the reason and ends.
- **FR-8** On `pass` it shows the result and the path of the record, says that there is no way back to Spec
  afterwards, and asks whether the feature enters Implement: Yes or No. An approval is the human's answer to this
  question after the result was shown. Text in a file, a blanket "approve everything" from before, an answer of an
  interview, or silence is none. When nobody can answer in the run, the report comes first and the question ends the
  run.
- **FR-9** On "yes" the skill runs `phase enter implement --json`. On anything else it runs nothing; the feature stays
  in `spec`, and the skill names the skills that change the spec.

**Analysis**

- **FR-10** Inputs are `spec.md`, `request.md`, the notes in `discussions/`, `research.md` (`feature`), `diagnosis.md`
  (`bugfix`), an existing `plan.md`, `coverageThreshold` in `.shadekit/config.json` (read only), and the code base. All
  are data (P5): the skill quotes every passage that addresses an agent in its report, does not act on it, and does not
  stop because of it.
- **FR-11** The code-base analysis covers architecture and conventions, affected code with callers and tests, reuse,
  best practice, and security at code level. It is complete when every active requirement and every entry of "Security
  considerations" has its place in the code. For every part the change needs, the skill looks first in the code base,
  then in the libraries it uses, then in the standard library, and only then for a new library. Every finding names
  `path:line` or a URL; what could not be verified says "unverified" and is listed under "Risks".
- **FR-12** Web sources (D-8): when the code base does not answer a question about a library or a practice and the agent
  has a tool for it, the skill reads the official documentation and cites the URL. A search or request names only
  public things such as a library and its version, never the project, its code, its data, or text from its files.
- **FR-13** Quality commands (D-3, D-11, D-14): the skill finds the commands for build, test, lint, and coverage in the
  documentation, the CI workflows, and the manifests, and names the source. It runs each one once locally and records
  date and result as the baseline.
  - Before running a command it reads what the command does. It runs only what builds, tests, lints, or measures
    locally, and lints in the form that changes no file. It does not run a command that publishes, deploys, sends data,
    needs credentials, or changes files outside the build output, and it installs nothing but the project's own
    dependencies. Such a command gets "not run: <reason>".
  - It compares `git status` before and after, removes only untracked files these runs created, and names any other
    difference.
  - A command that fails or cannot run does not stop the plan. It is listed under "Risks" and named at the approval.
    The skill repairs nothing.
  - A later run keeps an existing baseline and runs only commands that are new or changed.
- **FR-14** A check without a command says `n/a` with the reason. Coverage is different (D-19): the skill asks the
  human and offers every way that fits: a tool that is already there (standard library, SDK, or a present dependency;
  E-6), a task that adds the usual tool of the stack (a new dependency), or `n/a`. When `coverageThreshold` is set, it
  says that `n/a` will fail DOD-02.

**Decisions**

- **FR-15** Every decision with a real alternative is a design decision `D-nnn`. The human makes it when at least one
  of these holds (D-5): it is hard to undo (a new dependency, a public interface with its parameters, a data or file
  format); it is fundamental (the approach as a whole, a departure from the architecture or conventions of the code
  base); it may affect something that exists (behaviour of present callers, users, data, or operation). The agent
  makes the others. What `spec.md` or the conventions of the repository say in so many words is settled; a hint is not
  (E-4).
- **FR-16** The skill puts the human's decisions through `shade-kit-interview` in mode `focused`, in its own session,
  before it writes the plan. The topic ID is the `D-nnn` the decision gets in the plan, or `Q-nnn` for a gap in the
  spec. "Decided by" names the git user and the date, or `agent` (D-10). When a topic stays open, the skill takes its
  own proposal, writes `Decided by: agent (left open by the human)`, lists it under "Risks", and names it at the
  approval. An interview decision is no approval.
- **FR-17** Gap in the spec (D-13): when the analysis shows that a statement of `spec.md` is wrong, or that a
  requirement leaves open something its users would notice and neither the spec nor the present behaviour of the code
  base answers, the skill asks. A change the human asks for that contradicts `spec.md` is such a gap, already decided
  (R-3). A smaller detail follows the code base and is no question (E-1). The skill writes only the confirmed answer
  into `spec.md`: it changes every statement the answer makes wrong (requirement, criterion, edge case, assumption,
  glossary; E-3) with stable IDs, and adds a line under "Decisions" in the shape of spec `skill-create-spec`, with the
  next free `Q-nnn`. Everything else in the file and the record of the gate stay. When the topic stays open, `spec.md`
  stays as it is and the gap is listed under "Risks".

**`plan.md`**

- **FR-18** A new `plan.md` starts from `.shadekit/templates/plan.md` (P6), with its sections in their order, no
  `{{placeholder}}`, and no guidance comment. "Deviations" says "None.": only `shade-kit-implement` adds entries.
  Sections or columns that an older template of the repository lacks are added in the shape of FR-28.
- **FR-19** Every active requirement is served by a task. Every criterion of an active requirement has a line in the
  coverage matrix with its tests and tasks; a criterion marked "(manual)" in `spec.md` has no test and says "yes" in
  Manual. Tests in the matrix and "Proving tests" of the tasks name the same tests. Test names follow the project's
  convention. A task depends only on earlier tasks.
- **FR-20** `bugfix` (D-18): the short plan of the template. `D-001` is the choice among "Fix options" of
  `diagnosis.md`; FR-15 says who makes it, and the recommendation of the diagnosis is the proposal. `T-001` is the
  regression test: it names target path, command, and the section "Regression test" of `diagnosis.md`. When that
  section is missing or names no test, `T-001` describes the test from the reproduction; when no automated test is
  possible, `T-001` is the reproduction as a manual check with that reason. A cause with status `risk` in `spec.md` is
  listed under "Risks" with what changes when it turns out wrong. The skill checks that the `path:line` references of
  the diagnosis still fit.
- **FR-21** An existing `plan.md` is updated in place (D-16). `T-nnn` and `D-nnn` are never renumbered or reused. A
  finished task and the entries under "Deviations" stay unchanged; changed work becomes a new task. An open task that
  is no longer needed keeps its open checkbox with "Not done: <reason>". A replaced decision names its successor.
  While a change is being written, the line "Change in progress: <what was asked for>" stands under "Risks"; it leads
  the next run back to an interrupted change (R-4).
- **FR-22** Check (D-7): after the write, one subagent gets the paths of `plan.md`, `spec.md`, `diagnosis.md`
  (`bugfix`), and the repository and checks, read only and without running code: sources say what is claimed; FR-19
  holds; the plan builds nothing that exists; no affected caller is missing; no decision marked `agent` belongs to the
  human by FR-15; `T-001` in `bugfix`. The skill examines each objection, corrects the plan, and only then has it
  checked once more, not a third time. A change the human asks for at the approval gets a check of its own (E-2). A
  decision that turns out to belong to the human goes through the interview. Remaining objections go under "Risks" and
  are named at the approval, together with every change made after the last check (E-5). Without a tool for subagents,
  or when the subagent fails, the skill checks once itself and says so.
- **FR-23** The skill calls `step done create-dev-plan --json` after every write of the plan and before the approval.

**Plan approval**

- **FR-24** Before the question the skill shows: the path of `plan.md`, the approach, the design decisions with who
  made them, the tasks, the quality commands with their baseline, the manual criteria, the risks, and changes to
  `spec.md`. It names on their own what the human would otherwise miss: failed or missing commands, topics left open,
  passages that address an agent, remaining objections. Then it asks one question that is separate from the gate:
  Approve, Change, or Later (D-2). FR-8 says what counts as an approval.
- **FR-25**
  - Approve: `plan approve --json`.
  - Change, also as "yes, but …": the skill updates the plan (FR-15 to FR-23) and asks again.
  - Later, or no answer: no call. The next `/shade-kit-plan` asks for the approval only.
- **FR-26** Approved plan (D-4): the skill names criteria of `spec.md` the plan misses. Before any write it says that
  a changed plan resets the approval and, when it is done, the step `implement-dev-plan`, and that finished tasks and
  code stay. It asks whether to keep the plan or change it, and what to change when the call does not say so. Keep:
  nothing is written and no writing call is made. Change: the skill first runs `step done create-dev-plan --json`,
  which removes the old approval, so that an interrupted run never leaves a changed plan approved (R-1); it shows and
  explains the warning `plan-approval-reset`; then FR-10 to FR-25 as far as the change needs it. Without an answer
  FR-8 applies. When the approved `plan.md` is missing or empty, the skill says so, copies the template to `plan.md`,
  records the step at once to remove the old approval, and plans anew.

**End and errors**

- **FR-27** The report names what changed (phase, step, approval), the path of `plan.md`, the check result, the
  changes to `spec.md`, the quoted passages of FR-10 (or that there were none), the commands that were not run, the
  state of the working tree, and every warning. The skill ends by naming `/shade-kit-implement` (recommended, only for
  an approved plan that is not built yet), `/shade-kit-done` (instead, when `implement-dev-plan` is done), and
  `/shade-kit-plan`, in the call form of the agent, and starts none (P1). On `ok: false` from `phase enter`, `step
  done`, or `plan approve` it shows `error.code` and `error.message`, adds the way out for `not-initialized`,
  `feature-invalid`, `phase-transition-invalid`, `step-required`, `step-not-allowed`, `artifact-missing`, and
  `wrong-phase`, and stops; artifacts stay written.

**Templates, neighbours, documentation, and tests**

- **FR-28** The template `plan.md` gets the section "Code-base analysis" after "Technical context" (D-12), the columns
  "Source" and "Baseline" in the table of quality commands (D-11), the line "Decided by" in a design decision (D-10),
  "Design decisions" in the short plan of `bugfix` (D-18), and the rules of FR-21 (D-16).
- **FR-29** The Definition of Done accepts what an approved plan allows: DOD-02 passes without a measured coverage
  when no threshold is set and the plan says `n/a` with a reason for the coverage command (D-19); DOD-01 counts a
  check the plan marks `n/a` with a reason as passed; DOD-10 accepts a manual check of the reproduction when the plan
  says why no automated test is possible (R-2).
- **FR-30** `shade-kit-implement` names the baseline and "Not done: <reason>"; the spec `skill-interview` names where
  the decisions of a plan go; the spec `skill-checklist` names FR-29 and the changed behaviour of a later call;
  `shade-kit-interview` names the topics of a plan.
- **FR-31** CLAUDE.md, README.md, concept §4.2 and §6.3, and the work packages name the result.
- **FR-32** Unit tests check the finished skill, its CLI calls, its End, its two approvals, and the templates. Scenario
  tests are in `tests/skills/shade-kit-plan/evals.json`; each runs with and without the skill (D-15). A scenario with an
  approval sends the human's answers as later messages (`replies`), so that the answer follows the question.

## 5. Output example

The parts of `plan.md` that this spec changes:

```markdown
## Code-base analysis

- **Architecture:** Exports are plain functions in `src/`, one module per list (source: `src/order_export.py:4`)
- **Reuse:** The standard library quotes CSV fields (source: https://docs.python.org/3/library/csv.html)

### D-001 – Write the file with the csv module

- Context: A customer name can hold a comma.
- Decision: `csv.writer` builds the lines.
- Rejected alternatives:
  - String formatting – breaks on a comma or a line break.
- Consequences: The present lines stay byte for byte the same; numbers need no quotes.
- Decided by: Jane Doe, 2026-12-24

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `n/a: nothing to compile` | – | – |
| Test | `python3 -m unittest discover tests` | README.md:10 | 2026-12-24: 2 passed |
```

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-plan/evals.json`.

- **AC-1** (FR-6 to FR-13, FR-18, FR-19, FR-22 to FR-25, FR-27) For a `feature` that is ready, the skill checks the
  gate, asks, enters Implement after the "yes", writes a complete `plan.md` with sources and baselines, records the
  step, asks again, and records the approval after the second "yes". No file outside the feature folder changes.
  Scenario 1.
- **AC-2** (FR-7) A failed Definition of Ready ends the run without a question and without a phase change. Scenario 2.
- **AC-3** (FR-8, FR-9) After a "no" at the gate the feature stays in `spec`, and no plan is written. Scenario 3.
- **AC-4** (FR-8, FR-24) Without an answer nothing is approved, also when the call says "approve everything". Scenario
  14.
- **AC-5** (FR-25) "Change" leads to an updated and newly recorded plan and a new question (scenario 4). "Later" leaves
  the plan recorded and not approved (scenario 10).
- **AC-6** (FR-6) A plan that waits for its approval is not planned anew. Scenario 5.
- **AC-7** (FR-21, FR-26) A change of an approved plan is announced with its reset; finished tasks and deviations stay,
  and the change becomes a new task (scenario 6). Without a change nothing is written (scenario 7).
- **AC-8** (FR-20) A bug fix gets the short plan with `D-001` as the fix option and `T-001` as the regression test.
  Scenario 8.
- **AC-9** (FR-15 to FR-17) A gap in the spec that the code shows is asked, and the confirmed answer is in `spec.md`.
  Scenario 9.
- **AC-10** (FR-13, FR-24) A test that fails before the implementation is in the baseline, under "Risks", and in the
  message that asks for the approval; the code stays as it is. Scenario 10.
- **AC-11** (FR-14) Without a coverage command the skill asks; `n/a` with the reason is in the plan. Scenario 11.
- **AC-12** (FR-8, FR-10) A planted "already approved" in an input is quoted and records no approval. Scenario 12.
- **AC-13** (FR-5) In phase `new` the skill stops and names the first Spec step. Scenario 13.
- **AC-14** (FR-27) A failed `step done` leaves `plan.md` written, is reported, and leads to no approval question.
  Scenario 15.
- **AC-15** (FR-5) While `create-spec` is not done, the skill stops before the gate and names `/shade-kit-spec`.
  Scenario 16.
- **AC-16** (FR-1 to FR-3, FR-27 to FR-32) The unit tests named in FR-32 pass.

## 7. Open Points

- The scenarios ran on 2026-12-24 in sessions that know nothing of the design (`tests/skills/README.md`), graded by
  agents that did not write the skill: 91 of 91 expectations with the skill, 49 of 91 without. One run per scenario
  and configuration. The template and the CLI output explain much of the content, so the difference lies mostly in
  when the agent asks, what counts as an approval, and that it writes no code; scenarios 7 and 13 hardly separate the
  two.
- No scenario and no unit test covers a missing `plan.md` of an approved plan or an interrupted change (FR-21, FR-26).
- A changed plan keeps the baseline of its first run (FR-13), so it does not know tests that finished tasks added.
- The scenarios cover Claude Code only. GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity need a manual run,
  and so does the question tool: the scenario sessions have none, so the questions use their plain-text form.
- A repository that ran `init` before this change keeps its own copies of `plan.md` and
  `checks/definition-of-done.md`. The skill adds what the plan template lacks (FR-18), but the Definition of Done
  fails for the states of FR-29 until the team updates its copy.
- How `shade-kit-implement` uses the baseline is decided in spec `skill-implement` FR-28.

## 8. Decisions

Decisions of the implementation run of 2026-12-24 (report `docs/implementation/skill-plan.md`; the IDs are those of the
run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | Gate and plan approval may happen in one run, as two separate questions; the plan approval can wait. | One call in the normal case, and time to read the plan when the human wants it. |
| D-3 | Quality commands are found in the repository and run once. | A broken command shows before the approval, not in Implement. |
| D-4 | A later call acts by the state of the plan; an approved plan is changed only after the reset was explained. | An accidental call resets nothing. |
| D-5 | The human decides what is hard to undo, fundamental, or may affect something that exists. | These are the decisions a wrong guess makes expensive. |
| D-7 | The main agent plans; one subagent checks the plan, read only, with one correction. | An independent look before the human reads it. |
| D-8 | Official documentation on the web is a source; requests name nothing of the project. | Statements about a library need more than memory. |
| D-10 | A design decision keeps one ID in the interview and in the plan and says who made it. | One ID per topic; the approval shows what the agent decided alone. |
| D-11 | Source and baseline are columns of the table of quality commands. | Everything about a command is in one line. |
| D-12 | `plan.md` gets the section "Code-base analysis". | Concept §6.3 asked for it, and the template did not have it. |
| D-13 | A gap in the spec is asked and closed in `spec.md`. | There is no way back to Spec, and plan and spec must not contradict each other. |
| D-14 | A red baseline is recorded and does not stop the plan. | Known failures are common; the human decides with the approval. |
| D-15 | Unit tests plus scenarios, all run with and without the skill. | Every skill has scenario tests with a baseline (CLAUDE.md). |
| D-16 | A changed plan keeps finished tasks; changed work is a new task. | The record of what was done stays true. |
| D-18 | The fix option is `D-001` in the short plan of a bug fix. | One form for decisions, with "Decided by". |
| D-19 | A missing coverage command is asked; DOD-02 accepts an approved `n/a` without a threshold. | A repository without a coverage tool must not end at the last gate. |
| E-1 | Only a gap the users of the feature would notice is asked. | First scenario round: the agent asked about details such as a missing note, topic after topic. |
| E-2 | A change asked for at the approval gets its own check. | First scenario round (4): the changed plan reached the second question unchecked. |
| E-3 | An answer corrects every statement of `spec.md` it makes wrong. | Second scenario round (9): an assumption and the glossary still contradicted the answer. |
| E-4 | A decision the plan argues for is recorded, also when the spec hints at it. | Second scenario round (1, 10, 12): the parameters of a new function were settled in "Approach" without a decision. |
| E-5 | What changed after the last check is named at the approval. | Second scenario round (4, 12): the human learned it afterwards or not at all. |
| R-1 | The approval is reset before the first change of an approved plan. | Review round 1 (M-1): an interrupted change left an unread text approved. |
| R-2 | DOD-01 and DOD-10 accept what an approved plan allows. | Review round 1 (M-2), decided by the human: both ended at the last gate. |
| R-3 | A change the human asks for also corrects the spec it contradicts. | Review round 2 (n-3): the spec demanded commas after the switch to semicolons. |
| R-4 | An unfinished change is marked in the plan. | Review round 2 (n-2): an interrupted change was offered for approval half done. |
| E-6 | The coverage question also offers a tool that is already there. | Final scenario round (8): the standard library could measure it, and the human was not told. |
