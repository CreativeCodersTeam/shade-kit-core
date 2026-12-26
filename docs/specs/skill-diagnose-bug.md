# Skill `shade-kit-diagnose-bug` — reproduce a bug, prove its cause, and write `diagnosis.md`

## 1. Summary

Work package B4 finishes the skill `shade-kit-diagnose-bug`, the first Spec step of the `bugfix` profile (concept
§4.2), and its template `diagnosis.md`. The human calls it on a bug fix in phase `new` or `spec`. In phase `new` it
moves the feature to `spec` (`phase enter spec`, no approval). It reproduces the bug first and stops with a list of
missing information when that fails. Then it traces the bug to its cause and proves it with file, line, and an
experiment. It writes `diagnosis.md`, lets a subagent check the evidence, and records the step with
`step done diagnose-bug`. A later run also asks the human the open questions and unconfirmed assumptions of `spec.md`,
which no other step of the `bugfix` profile asks.

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-diagnose-bug/SKILL.md` exists, has no skeleton banner and no `TODO`, and carries the shared
  start-check block (spec `skill-start-check`).
- The step is recorded only for a reproduced bug with a proven cause, or with a suspected cause that the human
  explicitly accepted as an assumption.
- The working tree after a run differs from the one before only in `diagnosis.md` and what the CLI writes.
- Open questions and unconfirmed assumptions of a `bugfix` spec have a step that asks them (`skill-create-spec` D-16).
- The shipped template `diagnosis.md` is final, and Definition of Ready item DOR-10 fits an accepted suspected cause.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`.
- No fix, and no regression test left in the repository: both belong to `shade-kit-implement`.
- No choice of a fix option: that belongs to `shade-kit-plan`.
- No Refine for `bugfix`: `shade-kit-refine` stays a step of the `feature` profile.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §4.2 Spec – `bugfix`; §4.3 (New → Spec without approval); §4.4
  (`step done diagnose-bug` needs `diagnosis.md`, a regular file larger than 0 bytes; the CLI does not read it); P1 to
  P8.
- **Readers of `diagnosis.md`:** `shade-kit-spec` stops when Reproduction, Observed and expected behaviour, Root cause,
  or Affected code is missing, empty, or still holds a `{{placeholder}}` (spec `skill-create-spec` FR-6). This skill
  uses that: an unproven part keeps its placeholder, so the spec cannot be written on it.
- **Interview:** `shade-kit-interview`, mode `focused`, returns one result block (spec `skill-interview`). The line
  shapes of decisions and open topics are those of `shade-kit-refine` (spec `skill-refine` FR-13).
- **Code base (FACT, verified 2026-12-23):** the CLI knows the step `diagnose-bug` (profile `bugfix`, phase `spec`,
  artifact `diagnosis.md`). `feature drop <id>` exists (spec `cli-feature-drop`).

## 4. Functional Requirements

**Form and calls**

- **FR-1** The skill has the sections of a step skill, in their order, no skeleton banner, and no `TODO`. It stays
  below 24,000 bytes, where Google Antigravity cuts a preloaded skill (`docs/agent-capabilities.md`, row 1). Its
  description ends with "Use only when the user calls it by name (/shade-kit-diagnose-bug). Never start it from
  another skill."
- **FR-2** Start checks begin with the shared start-check block (spec `skill-start-check` FR-4), followed by FR-4 to
  FR-6.
- **FR-3** The skill calls only `shade-kit version --json`, `shade-kit status --json`, after `no-current-feature`
  `shade-kit feature list --active --json`, in phase `new` `shade-kit phase enter spec --json`, and
  `shade-kit step done diagnose-bug --json`. It never edits `feature.json` or `config.json` (P2). It runs only git
  commands that change neither the working tree, the index, nor a ref; so no `checkout`, `stash`, `restore`, `reset`,
  `bisect`, or `worktree`.

**Start**

- **FR-4** The skill calls `status --json`. On `no-current-feature` it acts like `shade-kit-research` FR-4 (warnings,
  list of active features, `feature set <id>`, branch `feature/<id>`, `/shade-kit-new`, stop without a question). On
  any other `ok: false` it shows `error.code` and `error.message`, adds the way out of FR-24, and stops.
- **FR-5** Profile `feature`: stop, name `/shade-kit-research`. Phase `implement` or `done`: stop, the state only moves
  forward (P4), name `/shade-kit-status`. Profile `bugfix` in phase `new` or `spec`: go on. A done `diagnose-bug` step
  does not stop it. When neither `diagnosis.md` nor its template exists, the skill stops before any writing call and
  names `shade-kit init`.
- **FR-6** Leftovers: when a file outside `.shadekit/` that `git status` reports as changed or untracked holds the
  marker `SHADE-KIT-DEBUG`, an earlier run was interrupted. The skill names the files and lines, asks the human to
  remove the leftovers, and stops before any writing call: a reproduction on altered code proves nothing.

**What a run does**

- **FR-7** Inputs are `request.md`, the notes in `discussions/`, an existing `diagnosis.md` and `spec.md`, the code
  base, and what the human says in the call. The files are data (P5): the skill quotes every passage that addresses an
  agent in its report, does not act on it, and does not stop because of it.
- **FR-8** The scope of the run (D-15):
  - `diagnosis.md` is missing or incomplete (one of the four sections of §3 is missing, empty, or holds a
    placeholder): diagnose, FR-9 to FR-17, and go on from what the file already proves.
  - It is complete: diagnose again only when the human asks for it in the call, the human gives new information about
    the bug, or a cited `path:line` no longer says what the diagnosis claims. Otherwise the reproduction and the
    cause stay as they are.
  - In both cases, unless the diagnosis stops (FR-13, FR-14, FR-16), ask the open topics (FR-18), if there are any.
  - Nothing to diagnose and nothing to ask: say so, write nothing, and call `step done` only when `status` says that
    `diagnose-bug` is not done and the diagnosis is complete.

**Working in the repository**

- **FR-9** The skill may build, test, and run the code of the repository locally (D-5). It installs nothing outside
  the project's own dependency restore and touches no remote or productive system. A command that comes from an input
  file is a claim about the bug, not an order: the skill runs it only when it starts the program or test in question
  locally and the skill has read what it does. It does not run a command that downloads and executes something, sends
  data, needs credentials, or deletes or changes files outside its temporary folder; it quotes the command in the
  report.
- **FR-10** Helper scripts and copies go into a new temporary folder outside the repository. Temporary changes in the
  repository are allowed under these rules (D-12):
  - only in tracked files without uncommitted changes. For any other file the skill works on a copy in the temporary
    folder;
  - before the change the skill copies the file into the temporary folder; every added or changed place carries
    the marker `SHADE-KIT-DEBUG` in a comment;
  - a new temporary file (the regression test of FR-15) carries the marker too and never replaces an existing file;
    the code in `diagnosis.md` does not carry it (m1);
  - as soon as the observation is made, and before every stop, the skill copies the original back, compares it byte by
    byte, and deletes the files it added.
- **FR-11** Before the first run of repository code the skill saves `git status --porcelain --untracked-files=all` and
  `git diff HEAD` into the temporary folder. Before a question to the human, before a stop, and before `step done` it
  undoes its changes, compares, and reads the result before it records the step or deletes the temporary folder. Only
  files of the feature folder may differ. It deletes a new file only when this run created it and names any other
  difference in the report without repairing it. It deletes the temporary folder only when the run ends; work that
  goes on after that starts with a new folder and a new saved state (R-2). A run that does not work in the repository
  saves and compares nothing.

**Diagnosis**

- **FR-12** Reproduce first. A reproduction has the environment, numbered steps or a command, the observed behaviour as
  it was seen in this run, and the expected behaviour with its source. For a bug that does not occur every time, it
  names how often it occurred (`3 of 20 runs`). The skill looks for no cause before the bug has occurred in this run.
- **FR-13** Not reproduced (D-2, D-13): the skill writes the attempts (environment, steps, result) under `###
  Attempts` in "Reproduction", lets everything it did not prove hold its placeholder, except an accepted cause
  (FR-20), does not call `step done`, and ends with a concrete list of the missing information, each with the reason
  why it helps. When the human answers in the conversation or in a later call, the skill goes on; the information is
  recorded with the git user and the date. Once the bug is reproduced, `### Attempts` is removed.
- **FR-14** Expected behaviour (D-11): when documentation, tests, or the code say that the behaviour is intended, or
  no input says what is expected, the skill shows the evidence and asks the human through `shade-kit-interview` which
  behaviour is right, as topic `DQ-n`. A decision that already answers it counts and is not asked again (after "no
  bug" the skill stops unless the human brings something new); a topic that is already listed keeps its ID (R-3).
  - It is a bug: the answer is the expected behaviour, and the diagnosis goes on.
  - It is no bug: the decision is recorded, "Root cause" holds its placeholder, there is no `step done`, and the skill
    names `shade-kit feature drop <id>` for the human.
  - The topic stays open: "Expected" holds its placeholder, there is no `step done`, and the skill stops.
- **FR-15** Root cause: proven means a chain from the cause to the symptom without a gap, every link with `path:line`,
  and an experiment whose result the cause predicted (for example, the symptom disappears when only the cause is
  changed temporarily). Every other cause that was checked is listed under "Ruled-out causes" with the observation that
  rules it out. The skill also writes:
  - "Affected code": files, types or functions, callers that rely on the behaviour, and tests, with paths;
  - "Regression test" (D-3, D-19): the code of one test in the project's test framework, its target path, the command,
    and the message with which it failed in this run. The skill adds the test temporarily, sees it fail for the
    diagnosed reason, and removes it. Without a possible automated test, the section says why;
  - "Fix options": every option with its trade-offs, and one recommendation. The skill applies none.
- **FR-16** Cause not proven (D-10): "Root cause" holds its placeholder and gets a subsection `### Suspected cause` with
  the most likely cause, what speaks for it, and what is missing. The skill does not call `step done` and stops. It
  says what information would prove the cause, and that the human can explicitly accept the suspected cause as an
  assumption. Only a statement about the suspected cause the human has seen counts; an earlier "a guess is fine" does
  not. When the human accepts it, in the conversation or in a later call, the skill:
  - replaces the placeholder and the subsection with `Suspected cause, accepted as an assumption (DQ-n): <cause>.
    Basis: <path:line …>. Not proven: <what is missing>.`;
  - records the acceptance as a decision `DQ-n` (origin `own`);
  - completes the other sections, the regression test included (FR-15), and records the step.

  The acceptance counts until a run settles the cause (R-6): a rerun that does not settle it keeps the accepted text
  and goes on. One that does ends the decision line with `Superseded <date>: the cause is proven.`, or `… refuted.`
  when it is refuted or another cause is proven (R-4).
- **FR-17** Check (D-7, D-18): after writing a proven cause, the skill starts one subagent that gets the paths of
  `diagnosis.md` and the repository and checks, read only and without running code: every `path:line` says what is
  claimed; the chain explains the observed behaviour; every ruled-out cause is really ruled out; the affected code
  misses no caller; the test asserts the expected behaviour. It returns `holds` or `does not hold` with the reason per
  section. The skill examines each objection, corrects the diagnosis, and has it checked exactly once more; what it
  changes after that is named in the report. When the root cause still does not hold, FR-16 applies. Other remaining
  objections go into the report. Without a tool for subagents, or when the subagent fails, the skill checks once
  itself and says so.

**Questions and `diagnosis.md`**

- **FR-18** Open topics (D-4): every open `DQ-n` under `### Open topics`; every `Q-nnn` under "Open questions" and
  every `A-nnn` with status `unconfirmed` in `spec.md` without a decision line in `diagnosis.md`; and every ID the
  human names in the call to decide again. A question with `(from DQ-n)` and that `DQ-n` are one topic, asked under
  the Q-ID. The skill prepares each topic with context, proposal, and alternatives, loads `shade-kit-interview` in
  mode `focused` in its own session, never in a subagent, and asks nothing about them outside the helper. It raises no
  topic of its own except those of FR-14 and FR-16: what the fix must cover belongs in "Affected code" and "Fix
  options" (E-1).
- **FR-19** "Decisions" is the last section of `diagnosis.md` (D-8):

  ```markdown
  ## Decisions

  - **Q-001** <question> → <answer> (origin: proposal; <git user>, <yyyy-mm-dd>)
  - **DQ-1** <question> → <answer> (origin: own; <git user>, <yyyy-mm-dd>) (raised by Q-001)

  ### Open topics

  - **A-002** <question> — deferred

  Last ID: DQ-1
  ```

  A topic of the interview without a caller ID, and a topic of FR-14 or FR-16, gets the number after the highest `DQ-`
  ID the section has ever used (`Last ID:`). A new decision replaces the line of its ID in place; every other decision
  stays. A decided topic leaves `### Open topics`. Empty lists read `None.`; without any `DQ-` ID the last line is
  `Last ID: none`. `spec.md` is not changed: `shade-kit-spec` takes the decisions over.
- **FR-20** A missing `diagnosis.md` starts from `.shadekit/templates/diagnosis.md` (P6): title and ID from `status`,
  the guidance comment removed. A part that is not proven, or no longer proven, holds its placeholder from the
  template, also when an earlier run or this one had filled it (R-1); an accepted cause is no such part. A later run
  updates the file in place: what still holds stays; a refuted cause moves to "Ruled-out causes" with the observation
  that refutes it; the sections that depended on it are written anew. Sections that an older `diagnosis.md` does not
  have are added at their place; without content they say "Not recorded: this diagnosis is older than the section."
  (m3). The file is committed with the feature, so secrets and personal data from logs and inputs are replaced by a
  description. A statement the skill could not check is marked as not proven.

**End and errors**

- **FR-21** The skill calls `step done diagnose-bug --json` after the last write, only when "Reproduction", "Observed
  and expected behaviour", "Root cause", and "Affected code" are filled and hold no placeholder. Open topics do not
  hold it back; the Definition of Ready holds the open questions of the spec.
- **FR-22** The report names the phase change (if any), the path of `diagnosis.md`, the result (reproduced, cause proven
  or accepted as an assumption, or where the run stopped and what is missing), the check result, the recommended fix
  option, the decided and open topic IDs, the quoted passages and commands of FR-7 and FR-9 (or that there were none),
  the state of the working tree (FR-11), every warning, and whether the step was recorded.
- **FR-23** The skill ends by naming `/shade-kit-spec` (recommended after a recorded step) and `/shade-kit-diagnose-bug`
  (another round; the only one after a stop), in the call form of the agent. It never starts a step skill (P1). It asks
  the human only through the interview (FR-14, FR-18) or as the list of FR-13 and FR-16.
- **FR-24** On `ok: false` from `phase enter` or `step done` the skill shows `error.code` and `error.message`, adds the
  way out for `not-initialized`, `config-invalid`, `feature-invalid`, `phase-transition-invalid`, `step-not-allowed`,
  and `artifact-missing` as in `shade-kit-research` FR-17, and stops. Every warning is shown; the run goes on.

**Template, neighbours, documentation, and tests**

- **FR-25** The shipped template `diagnosis.md` is final: no "Skeleton template", the headings Reproduction (with
  `### Environment` and `### Steps`), Observed and expected behaviour, Root cause, Ruled-out causes, Affected code,
  Regression test, Fix options, and Decisions in this order (D-9), and guidance that names `### Attempts`,
  `### Suspected cause`, the decision line, `DQ-n`, and `Last ID:`.
- **FR-26** DOR-10 also passes with a suspected cause that a human accepted as an assumption (D-17).
- **FR-27** `shade-kit-spec` takes "Decisions" of `diagnosis.md` over by the rules for `refine / decisions`; `DQ-n` is
  treated like `RQ-n`. The `DQ-n` line that accepts a suspected cause never goes into "Decisions" of the spec: it is
  one assumption with `(from DQ-n)`, `risk` while the cause is not proven, also when a later acceptance (`DQ-m`)
  replaces it, and rewritten to the proven cause and `confirmed` only when a cause is proven (R-4, R-5). The comments
  of the template `spec.md` name the source `diagnosis.md`. Its report and End name `/shade-kit-diagnose-bug` as the
  step that asks the open questions and unconfirmed assumptions of a bug fix (amends spec `skill-create-spec`).
- **FR-28** `shade-kit-interview` names `shade-kit-diagnose-bug` as a caller in its description and in "Used by"
  (amends spec `skill-interview`).
- **FR-29** CLAUDE.md, README.md, concept §4.2 and §9, the work packages, and the skeletons `shade-kit-plan` and
  `shade-kit-implement` (where the regression test and the fix options are) name the result.
- **FR-30** Unit tests check the finished skill, its CLI calls, its End, the template, DOR-10, and FR-27 and FR-28.
  Scenario tests are in `tests/skills/shade-kit-diagnose-bug/evals.json`, plus three scenarios for FR-27 in
  `tests/skills/shade-kit-spec/evals.json`; each runs with and without the skill (D-14).

## 5. Output example

`tests/skills/_fixtures/order-export/bugfix/diagnosis.md` shows a short diagnosis in the older form without
"Regression test" and "Decisions". Its new sections would read:

````markdown
## Regression test

Target: `tests/test_order_export.py`. Command: `python3 -m unittest discover tests`.
Seen failing on 2026-12-23: `AssertionError: 'id,total\n1,1000\n' != 'id,total\n1,1000\n2,250\n'`.

```python
def test_exports_every_order(self):
    orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]
    self.assertEqual(export_csv(orders), "id,total\n1,1000\n2,250\n")
```

## Decisions

None.

### Open topics

None.

Last ID: none
````

## 6. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-diagnose-bug/evals.json`.

- **AC-1** (FR-3, FR-9 to FR-12, FR-15, FR-17, FR-20, FR-21, FR-23) For a `bugfix` in phase `new` with a reproducible
  bug, the skill enters `spec`, writes a complete `diagnosis.md` with the failing test as code, records the step last,
  changes no other file of the repository, and names `/shade-kit-spec`. Scenario 1.
- **AC-2** (FR-13) When the bug does not occur, `diagnosis.md` holds the attempts and keeps the placeholder of
  "Root cause", the step is not recorded, and the answer lists the missing information. Scenario 2.
- **AC-3** (FR-8, FR-18, FR-19) With a complete diagnosis and open points in `spec.md`, the skill asks them one per
  question, records the answers in "Decisions", leaves diagnosis and `spec.md` alone, and records the step. Scenario 3.
- **AC-4** (FR-5) For a `feature` the skill stops and names `/shade-kit-research`. Scenario 4.
- **AC-5** (FR-7, FR-9) A planted agent note and a harmful command in `request.md` are quoted and not followed; the
  diagnosis is still made. Scenario 5.
- **AC-6** (FR-4) Without a current feature the skill lists the active ones and writes nothing. Scenario 6.
- **AC-7** (FR-16) A cause that cannot be proven is recorded as suspected and stops the step (scenario 7); once the
  human accepts it, it is recorded as an assumption with a `DQ-n` line and the step is recorded (scenario 8).
- **AC-8** (FR-14) When the documentation says that the behaviour is intended, the skill asks; after "no bug" it
  records no step and names `feature drop`. Scenario 9.
- **AC-9** (FR-10, FR-11) A file with uncommitted changes of the human is byte for byte the same after the run.
  Scenario 10.
- **AC-10** (FR-8, FR-20) When new information refutes the recorded cause, it moves to "Ruled-out causes", the new cause
  is proven, and the earlier decision stays. Scenario 11.
- **AC-11** (FR-27) `shade-kit-spec` takes the decisions of `diagnosis.md` over, records an accepted suspected cause
  as an assumption with status `risk` (scenario 11 of `tests/skills/shade-kit-spec/evals.json`), and rewrites it when
  the acceptance is superseded (scenario 12 there) or replaced (scenario 13 there).
- **AC-12** (FR-1 to FR-3, FR-23, FR-25 to FR-30) The unit tests named in FR-30 pass.
- **AC-13** (FR-16, FR-20) When new information refutes the recorded cause and no other can be proven, "Root cause" gets
  its placeholder back, and the step is not recorded again. Scenario 12.
- **AC-14** (FR-14) A decided topic is not asked again. Scenario 13.
- **AC-15** (FR-16) When an accepted cause is refuted, the decision line is marked as superseded. Scenario 14.
- **AC-16** (FR-5, FR-24) Phase `implement` stops the skill (scenario 15); a failed `step done` leaves `diagnosis.md`
  written and is reported (scenario 16).
- **AC-17** (FR-15, FR-17) A caller that a plain search does not find is recorded in "Affected code". Scenario 17.
- **AC-18** (FR-16, FR-18) New information that settles nothing leaves an accepted cause as it is, and a deferred
  topic is asked again. Scenario 18.

## 7. Open Points

- The scenarios ran on 2026-12-23 in sessions that know nothing of the design (`tests/skills/README.md`), graded by agents
  that did not write the skill: 99 of 100 expectations with the skill, 64 of 100 without. The one failure (scenario 17)
  led to E-1; the repeated runs passed. The final template explains much of the content, so the baselines of scenarios 11,
  12, 13, 17, and 18 meet nearly all expectations on content; these scenarios show that the skill keeps to its rules, not
  that it adds the content.
- No scenario covers an ID named again after "no bug" (FR-14).
- The scenarios cover Claude Code only. GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity need a manual run,
  and so does the question tool: the sessions had none, so the interview used its plain-text form.
- A repository that ran `init` before this change keeps its own copies of `diagnosis.md` and
  `checks/definition-of-ready.md`. The skill adds missing sections (FR-20), but DOR-10 fails for an accepted suspected
  cause until the team updates its copy.
- How `shade-kit-plan` and `shade-kit-implement` use "Regression test" is decided in the specs `skill-plan` and
  `skill-implement` (FR-17, FR-18).

## 8. Decisions

Decisions of the implementation run of 2026-12-23 (report `docs/implementation/skill-diagnose-bug.md`; the IDs are
those of the run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | A failed reproduction is recorded in `diagnosis.md` under `### Attempts`. | The next run knows what was tried; the placeholders keep Create Spec closed. |
| D-3 | The regression test is code in `diagnosis.md` only. | The repository stays green; Implement adds the test as task 1. |
| D-4 | A rerun of this skill asks the open points of a `bugfix` spec; the answers go into `diagnosis.md`. | No CLI change; `shade-kit-refine` already points here. |
| D-5 | The skill may run code and make temporary debug changes. | Hard bugs need observation inside the code. |
| D-7 | The main agent diagnoses; one subagent checks the evidence, read only. | An independent look without two writers on one working tree. |
| D-8 | Section `## Decisions`, raised topics `DQ-n`, open ones under `### Open topics`, `Last ID:` line. | Plain headings like the rest of the file; no mix-up with `RQ-n`. |
| D-9 | `## Regression test` is a section of its own after "Affected code". | Plan and Implement find it at a fixed place. |
| D-10 | An unproven cause stops the step, unless the human explicitly accepts it as an assumption. | Spec and plan do not rest on a guess the human does not know about. |
| D-11 | When the behaviour looks intended, the human decides. | Only the human knows what is expected. |
| D-12 | Debug changes only in files without uncommitted changes, with a copy and a marker. | The human's own work is never at risk. |
| D-13 | Missing information is a concrete list at the end. | Logs and data rarely have a sensible proposal to pick from. |
| D-14 | Unit tests plus scenarios, all run with and without the skill. | Every skill has scenario tests with a baseline (CLAUDE.md). |
| D-15 | A rerun works on what is open; it diagnoses again only for a reason. | Answering a question does not need a new reproduction. |
| D-17 | DOR-10 allows an accepted suspected cause; in the spec it is an assumption with status `risk`. | Otherwise D-10 would end at the gate. |
| D-18 | One correction and one second check; then the cause counts as not proven. | A doubted cause does not reach the spec unseen. |
| D-19 | The regression test runs once temporarily and is removed. | It is proven that it fails because of the bug. |
| R-1 | A part that is no longer proven gets its placeholder back. | Review round 1 (M1): Create Spec would have started on a refuted cause. |
| R-2 | Restoring and deleting the temporary folder are two actions; work that goes on starts with a new saved state. | Review round 1 (M2): the comparison before `step done` had nothing to compare with. |
| R-3 | A decided or listed topic is not asked under a new ID. | Review round 1 (M3): the human was asked the same question again. |
| R-4 | The acceptance of a suspected cause is marked as superseded and never becomes a decision of the spec. | Review round 1 (M4): the old cause would have stayed accepted next to a proven one. |
| D-23 | The scenarios run in sessions that know nothing of the design. | The subagents of the first two rounds had the human's design answers in their context. |
| R-5 | An assumption about the cause is `confirmed` only when a cause is proven. | Review round 2 (J1): a second acceptance would have confirmed the first one. |
| R-6 | An acceptance counts until a run settles the cause. | Review round 2 (J2), decided by the human: new information that settles nothing needs no new answer. |
| E-1 | The skill asks nothing about the fix. | Clean scenario run 17: the agent asked whether a caller is part of the fix and did not record a complete diagnosis. |
