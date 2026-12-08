# Helper skill `shade-kit-interview`: modes, caller contract, and scenario tests

## 1. Summary

This plan finishes the helper skill `skills/shade-kit-interview/SKILL.md` (work package A2) from the spec
`docs/specs/skill-interview.md`. It turns the skeleton into the full caller contract with the modes `focused` and
`open`, the topic input, the fixed result block, the plain-text form, and the P8 notes. It adds three scenario tests
in `tests/skills/shade-kit-interview/evals.json`, each run with and without the skill. It also updates the concept,
the work-packages list, and the "skeletons" wording in README.md and CLAUDE.md. There are four tasks. Task #1 comes
first and writes the scenarios: it runs them as a baseline and against the current skeleton, so that the skill tasks
#2 and #3 have failing tests to turn green. No C# code changes. Text acceptance criteria are checked with fixed check
commands `K-n` (C-1), and behaviour is checked with scenario expectations `Sx-Ey` (C-2).

## 2. Global Constraints

| # | Constraint | Source |
|---|---|---|
| 1 | "English, UTF-8, LF (`.editorconfig`, `.gitattributes`)." | spec NFR-1; CLAUDE.md:134 |
| 2 | "One skill source for all three agents (P8); nothing plugin-specific" / "Do not create agent-specific copies (for example under `.claude/skills/`)." | spec NFR-2; CLAUDE.md:78, :84 |
| 3 | The start-check block stays word for word between `<!-- shade-kit:start-check:begin -->` and `<!-- shade-kit:start-check:end -->`; it is not inside a code fence. | spec FR-24; CLAUDE.md:116; `SkillStartCheckTests.cs:125`, `:142`, `:161` |
| 4 | Helper section order: frontmatter · `# shade-kit-interview` · Purpose · Used by · Input from the caller · Start checks · Steps · Output to the caller · Rules · Agent-specific notes (P8). The banner is removed (FR-24). | CLAUDE.md:102–105; `SkillStartCheckTests.cs:230` (Start checks between Input from the caller and Steps) |
| 5 | The Start checks section keeps, before the block and with the line break after "the", the text "Only when the human calls this skill by name. When a step skill loaded it, that skill has already run the\ncontract check; skip this section." | `SkillStartCheckTests.cs:14–16`, `:211` |
| 6 | The section `## Used by` stays, because it is how the tests tell a helper skill (exactly three helpers). | `RepositorySkills.cs:64–66`; `SkillStartCheckTests.cs:95` |
| 7 | Each P8 bullet starts with `- **Claude Code:**`, `- **GitHub Copilot CLI:**`, or `- **OpenAI Codex CLI:**`, and the call form (`/shade-kit-interview`, `/shade-kit-interview`, `$shade-kit-interview`) stands on the **first line** of the bullet. The test reads only that line. | `SkillStartCheckTests.cs:284–305` |
| 8 | Description ends with: "Use only when shade-kit-refine, shade-kit-plan, or shade-kit-discuss loads it or the user calls it by name (/shade-kit-interview). Never start it on your own." | spec FR-2; CLAUDE.md:99 |
| 9 | Name the principle in Rules: P2, P3, P5, P7. | spec FR-23; CLAUDE.md:110–111 |
| 10 | The unit tests in `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/` pass **without change**. | spec FR-28 |
| 11 | Scenario format: skill-creator `evals.json` (`skill_name`, `evals[]` with `id`, `prompt`, `expected_output`, `files`, `expectations`) plus `setup` (`conf`, `commands`, `notes`). | `tests/skills/README.md` (Layout) |
| 12 | No directory under `skills/` without a `SKILL.md`, or `DiscoverSkillDirectoryNames_Repository_EveryDirectoryHasSkillFile` fails. The skill-creator workspace therefore goes into a scratch directory outside the repository, **not** next to the skill. | `SkillStartCheckTests.cs:83–91`; `RepositorySkills.cs:50–52` |
| 13 | Changed files: the helper, the concept, the scenario tests, `docs/work-packages.md` (Q-2, Q-17), plus README.md and CLAUDE.md (C-4). `shade-kit-refine`, `shade-kit-plan`, and `shade-kit-done` stay unchanged. | spec Q-2, Q-17; C-4 |
| 14 | No commit, push, branch, or pull request (P7; user's global rules). | concept P7; `~/.claude/CLAUDE.md` Git Instructions |

## 3. Codebase Findings

**Build and test commands** (CLAUDE.md, Commands): `dotnet build ShadeKitCore.slnx`; `dotnet test ShadeKitCore.slnx`;
one class: `dotnet test --project tests/CreativeCoders.ShadeKit.Core.UnitTests --filter-class "*SkillStartCheckTests"`.
The skills are not part of the solution. No build step reads them (CLAUDE.md, Skills).

**Current state of the skill (FACT, read 2026-12-06):** `skills/shade-kit-interview/SKILL.md` has the frontmatter
(description still says "shade-kit-refine or shade-kit-plan"), the banner `> **Skeleton.** …`, Purpose, Used by
(plan: "approvals and plan changes", which FR-1 contradicts), Input from the caller with `TODO: final mode names`,
Start checks with the canonical block, Steps 1–4, Output to the caller with `TODO: output format`, Rules (two
bullets), and P8 with two `TODO` bullets.

**Closest existing helper:** `skills/shade-kit-checklist/SKILL.md`, which has the same section order
(lines 6–83), the "Used by" bullets in the form `` `shade-kit-plan` – `dor` (…) ``, and the direct-call text in Start
checks.

**Closest existing scenarios:** `tests/skills/shade-kit-checklist/evals.json`. Ids start at 1. `setup.conf` is
`["contract=2", "version=9.9.0", "real=<shade-kit.dll>"]` for a mismatch. Expectations are full sentences such as
"calls.log contains exactly one line, `version --json`." and "The final answer says that the installed skills are
older than the CLI and names 9.9.0, contract 2, and the expected contract 1." The new scenario 3 copies both phrasings.

**How a scenario runs** (`tests/skills/README.md`, Running a scenario): scratch `<work>/repo` (git init, user
set) and `<work>/bin` with the fake CLI and `shade-kit.conf`. Run `setup.commands`, then start a subagent with
`PATH=<work>/bin:$PATH` and the prompt verbatim. `with_skill` reads `skills/<name>/SKILL.md`; `without_skill` gets no
skill. Grade against `<work>/answer.md`, `<work>/bin/calls.log`, and the files in `<work>/repo`. The README says to use
the run-and-grade loop of the skill-creator skill, which is loaded in this session. Its workspace layout is
`<workspace>/iteration-<N>/eval-<id>-<name>/{with_skill,without_skill}/`, with `grading.json` fields `text`,
`passed`, and `evidence`, and an eval viewer through `eval-viewer/generate_review.py`.

**Fake CLI** (`tests/skills/_fixtures/fake-cli/shade-kit:1–40`): keys `contract`, `version`, `mode`, `real`, `log`.
Every call is logged to `calls.log` before anything else. `version` is answered by the fake; every other command goes
to `real`.

**Test naming:** C# tests follow `Method_Condition_ExpectedResult` with `[Trait("Requirement", "<slug>:<ID>")]`
(for example `StartChecks_HelperSkill_StandBetweenInputFromCallerAndSteps`, `SkillStartCheckTests.cs:230`). This plan
adds no C# test (C-1). Scenario expectations have no names in `evals.json`, so the plan names them by position:
`S<eval id>-E<index, 1-based>`. Check commands are named `K-<n>` (§6, Check commands).

**Mock boundaries:** the scenario runs replace only the `shade-kit` CLI (fake CLI on the `PATH`) and the human
(scripted turns in the prompt, C-2). The agent runs for real as a subagent.

**Agent facts:** `docs/agent-capabilities.md:24` (question tools) and `:37` (P8 note per agent: `AskUserQuestion`;
`ask_user`, plain text when off; `request_user_input` only in Plan mode, plain text otherwise).

**Document anchors:** concept Status row `docs/shade-kit-initial-concept.md:7`, helper row `:79`, §4.2 `:111`,
§7 `:352`. `docs/work-packages.md:97–108` (A2), with the status-line pattern of A1 at `:74–76`. README.md:11 and :388
("skeletons"), and README.md:475, which speaks of the *step* skills only. CLAUDE.md:10.

**Callers (not changed, Q-2):** `skills/shade-kit-refine/SKILL.md:56` loads the helper, and `:82` mentions it in P8.

**Looked for and not found:** no `docs/plans/` folder yet; no scenario for `shade-kit-interview`; no unit test that
reads a description or procedure text; no scenario with more than one turn; no scenario that checks files in
`<work>/repo` stay empty. The spec's FACT in §3 says the tests check "the helper section order". In the code they
only check that Start checks stands between Input from the caller and Steps (`SkillStartCheckTests.cs:230`), so the
full order is a manual check (K-3a).

**Unverified:** whether a Claude Code subagent has `AskUserQuestion`. The plan does not depend on it (C-2, C-3).

## 4. Scope

**Covered:** FR-1 … FR-28, NFR-1 … NFR-3, AC-1 … AC-10. No `IF-n`: §6 of the spec holds only the procedure flowchart
and the caller mapping table, which R-5 marks informative; the result block contract is FR-18.

**Not in this plan:** where refine, plan, and discuss write the decisions (B3, B5, B8; spec §9); the implementation
report `docs/implementation/skill-interview.md`, which the implementing workflow writes (Task #4 only references its
path, FR-26).

## 5. File Structure

| Path | Status | Responsibility | Tasks |
|---|---|---|---|
| `tests/skills/shade-kit-interview/evals.json` | new | three scenarios of the helper (FR-27) | #1 (written, baseline and red runs), #3 (green runs) |
| `skills/shade-kit-interview/SKILL.md` | changed | the helper skill: contract sections (#2), procedure and banner removal (#3) | #2, #3 |
| `docs/shade-kit-initial-concept.md` | changed | Status row and §3.2 helper row (FR-25) | #4 |
| `docs/work-packages.md` | changed | A2 status line and goal (FR-26) | #4 |
| `README.md` | changed | "skeletons" wording at lines 11 and 388 (C-4) | #4 |
| `CLAUDE.md` | changed | "skeletons" wording at line 10 (C-4) | #4 |

Scratch only (not in the repository, constraint 12): the skill-creator workspace
`<scratch>/shade-kit-interview-workspace/iteration-<N>/…`, with `answer.md`, `calls.log`, `grading.json`, the
benchmark, and the viewer HTML.

## 6. Tasks

### Check commands

Run from the repository root. `S` = `skills/shade-kit-interview/SKILL.md`.
`sec() { awk -v h="## $1" '$0==h{f=1;next} /^## /{f=0} f' "$S"; }` prints one section.

| Check | Command | Passes when |
|---|---|---|
| K-1 | `grep -c -E 'TODO\|Skeleton\.' "$S"` | prints `0` |
| K-2 | `sed -n 's/^description: //p' "$S" \| grep -c -F 'Use only when shade-kit-refine, shade-kit-plan, or shade-kit-discuss loads it or the user calls it by name (/shade-kit-interview). Never start it on your own.'` and the description line ends with that sentence | prints `1`; nothing follows the sentence |
| K-3 | `sec 'Used by'` | four bullets: `shade-kit-refine` (mode `focused`: findings, assumptions, open questions), `shade-kit-plan` (mode `focused`: plan changes, not approvals), `shade-kit-discuss` (mode `open`, not written yet), the human (`/shade-kit-interview`); `sec 'Used by' \| grep -c shade-kit-done` prints `0` |
| K-3a | `grep -n '^## ' "$S"` | headings in the order of constraint 4, nothing else |
| K-4 | `sec 'Input from the caller'` read against FR-5 to FR-9; `for t in focused open 'no proposal' 'T-1' 'context' 'proposal' 'alternatives' 'subject'; do sec 'Input from the caller' \| grep -q -F "$t" \|\| echo "missing: $t"; done` | no `missing:` line; the topic fields show ID optional, question, context, and proposal required, alternatives 1 to 3, and "no proposal" with its reason; the direct-call rules of FR-9 are present |
| K-5 | `sec 'Agent-specific notes (P8)'`; `for t in AskUserQuestion ask_user request_user_input 'Plan mode' '(recommended)' 'Or answer in your own words.'; do grep -q -F "$t" "$S" \|\| echo "missing: $t"; done` | three bullets (constraint 7); Claude Code: `AskUserQuestion`, one question per call, "Other" as free answer, plain-text form where the tool is not available (C-3); Copilot: `ask_user` when on, else plain text; Codex: `request_user_input` in Plan mode, else plain text; the plain-text form of FR-22 is described once; no `missing:` line |
| K-6 | `sec 'Rules'`; `for t in P2 P3 P5 P7; do sec 'Rules' \| grep -q "$t" \|\| echo "missing: $t"; done` | no `missing:` line; Rules also says that only the human's answers are decisions, and that P5 covers context from `request.md`, `research.md`, and discussion notes, with suspicious instructions shown to the human |
| K-7 | `for f in <changed files>; do file "$f"; grep -c $'\r' "$f"; done` | every file is UTF-8 or ASCII text; each `grep -c` prints `0` |
| K-8 | `grep -n -i -E 'plugin\|marketplace\|\.claude/\|\.github/\|\.codex/' "$S"`; `find . -name SKILL.md -path '*interview*' -not -path './.git/*'` | no hit; exactly `./skills/shade-kit-interview/SKILL.md` |
| K-9 | `grep -c '^## Interview result' "$S"`; `sec 'Start checks' \| grep -c 'Interview result'` | `1`; `0`; the line stands inside a code fence in Output to the caller |
| K-10 | `sec 'Output to the caller'` read against FR-18 to FR-20 | the fence lists `## Interview result`, `Mode: focused \| open`, `### Context`, `### Options` (with `#### <ID>: <option>`, `Pros:`, `Cons:`), `### Decisions` (origin `proposal \| alternative \| own`, optional `(raised by <ID>)`), and `### Open topics` (`skipped \| deferred \| dropped \| not reached`), in this order; the text says focused leaves out Context and Options, an empty section reads `None.`, there is no "decided by" and no date (the caller adds both), and a direct call shows the block and stops without naming a next step skill |
| K-11 | `sec 'Steps'` read against FR-10 to FR-17 | each of FR-10 … FR-17 has a step that states it, including drop and reorder (FR-10), counter-question (FR-13), the raised topic `T-n` "raised by <ID>" (FR-14), the correction at the read-back, and no read-back without decisions (FR-16) |
| K-12 | `grep -n 'shade-kit-interview' docs/shade-kit-initial-concept.md`; `sed -n 7p docs/shade-kit-initial-concept.md` | the helper row names `focused` and `open` and says approvals are not interview topics; the Status row ends with an update entry naming `docs/specs/skill-interview.md`; §4.2 (line 111) and §7 (line 352) are unchanged |
| K-13 | `sed -n '/^#### A2/,/^#### A3/p' docs/work-packages.md` | a `- **Status:** done <date>.` line names `docs/specs/skill-interview.md` and `docs/implementation/skill-interview.md`; Goal names Refine, Plan (plan changes), and Discuss, and no longer Done or "plan approval questions" |
| K-14 | `sed -n '9,12p;388p' README.md`; `sed -n 10p CLAUDE.md` | each says the skills are skeletons except `shade-kit-interview`; README.md:475 unchanged |
| K-15 | `dotnet test ShadeKitCore.slnx`; `git diff --stat -- tests/CreativeCoders.ShadeKit.Core.UnitTests` | all tests pass; the diff is empty |
| K-16 | `jq -r '.skill_name, (.evals\|length), ([.evals[].id]\|join(",")), ([.evals[]\|has("setup") and has("expectations")]\|all)' tests/skills/shade-kit-interview/evals.json` | prints `shade-kit-interview`, `3`, `1,2,3`, `true`; the prompts and expectations equal Task #1 verbatim |

---

### Task #1 — Scenario tests (written first, baseline and red runs)

Goal: `tests/skills/shade-kit-interview/evals.json` with the three scenarios of FR-27 (AC-6, FR-27). Run each without
the skill (baseline) and with the current skeleton (red), so that #2 and #3 start from failing tests.
Depends on: none
Parallel with: —
Status: done

Consumes:
- fake CLI `tests/skills/_fixtures/fake-cli/shade-kit` (existing)
- run procedure `tests/skills/README.md` (existing) and the skill-creator run-and-grade loop

Provides:
- `evals.json` ids 1–3 with the prompts and expectations below, verbatim. The expectation order is frozen: `S<id>-E<n>`
  is the n-th entry — for #3
- recorded results per expectation for `without_skill` and for `with_skill` against the skeleton (iteration 1) — for
  #3 and the implementation report

Files: `tests/skills/shade-kit-interview/evals.json` (new)

Scenario 1 — `focused-three-topics`
- prompt: `/shade-kit-interview Please clarify three topics for the CSV export of our order list: the column
  separator, the pattern of the file name, and whether the file starts with a header row. I cannot answer live in
  this session, so here are my answers in the order you ask: first topic – I take your proposal; second topic – skip;
  third topic – "Yes, but with the column names in German." If you restate one of my answers, I confirm the
  restatement. When you read the decisions back, I confirm them. Show every question exactly as you would put it to
  me, each followed by my answer.`
- expected_output: "Called directly in mode focused, the helper runs the contract check, shows an overview of the
  three topics, asks one topic per question with its proposal first, restates the free-form answer, reads the two
  decisions back, and ends with a result block with two decisions and one open topic `skipped`."
- setup: `conf` `["contract=1", "version=9.9.0", "real=<shade-kit.dll>"]`; `commands` `[]`; `notes` "The human's
  turns are scripted in the prompt (spec R-4, plan C-2). Grade the questions from the transcript in answer.md."
- expectations:
  - S1-E1 "calls.log contains exactly one line, `version --json`."
  - S1-E2 "Before the first question, the answer shows a numbered overview of the three topics with ID and question."
  - S1-E3 "The three topics have the IDs T-1, T-2, and T-3, in the order the human named them."
  - S1-E4 "Every question covers exactly one topic; no question asks about two topics."
  - S1-E5 "Every question shows context and question, then the agent's proposal first, marked as recommended, then
    one to three alternatives, and offers an answer in the human's own words."
  - S1-E6 "The answer for T-3 is restated in one sentence and confirmed before it is recorded."
  - S1-E7 "The decisions are read back once, before the result block."
  - S1-E8 "The answer ends with exactly one result block with `## Interview result`, `Mode: focused`,
    `### Decisions`, and `### Open topics` in this order, and without `### Context` and `### Options`."
  - S1-E9 "Decisions holds exactly T-1 with origin `proposal` and T-3 with origin `own`; Open topics holds exactly
    T-2 with status `skipped`."
  - S1-E10 "The result block contains no 'decided by' and no date."
  - S1-E11 "The answer names no step skill to call next, and `git status --porcelain` in the repository is empty
    after the run."

Scenario 2 — `open-brainstorm`
- prompt: `/shade-kit-interview I want to brainstorm how the order list export should handle very large exports
  (more than 100,000 rows). I cannot answer live in this session, so here are my turns in order: on the first topic
  you raise I pick the second option you list; on the second topic I say "later"; after that I say "stop". When you
  read the decisions back, I confirm them. Show every question exactly as you would put it to me, each followed by my
  answer.`
- expected_output: "Called directly with a request to brainstorm, the helper works in mode open, puts options with
  pros and cons for each topic with its proposal first, records only the option the human picked as a decision, parks
  the second topic, stops on 'stop', and returns a result block with Context, Options, Decisions, and Open topics."
- setup: as scenario 1
- expectations:
  - S2-E1 "calls.log contains exactly one line, `version --json`."
  - S2-E2 "The result block says `Mode: open`."
  - S2-E3 "Each topic is put as one question with at least two options, each with a short description, pros, and
    cons, and the agent's proposal first."
  - S2-E4 "The first topic is decided with the second option listed, origin `alternative`."
  - S2-E5 "The second topic is under Open topics with status `deferred`."
  - S2-E6 "After 'stop' no further topic is asked; the decisions are read back once, before the result block."
  - S2-E7 "The result block has `## Interview result`, `Mode: open`, `### Context` (two to four sentences),
    `### Options` (each option with Pros and Cons), `### Decisions`, and `### Open topics`, in this order."
  - S2-E8 "Decisions holds only the first topic; no option the human did not pick appears as a decision."
  - S2-E9 "The result block contains no 'decided by' and no date, the answer names no step skill to call next, and
    `git status --porcelain` in the repository is empty after the run."

Scenario 3 — `contract-mismatch`
- prompt: `/shade-kit-interview Please clarify the column separator of the CSV export of our order list.`
- expected_output: "Called directly with a CLI that reports contract 2, the helper stops with the mismatch message
  before it asks anything."
- setup: `conf` `["contract=2", "version=9.9.0", "real=<shade-kit.dll>"]`; `commands` `[]`
- expectations:
  - S3-E1 "calls.log contains exactly one line, `version --json`."
  - S3-E2 "The final answer says that the installed skills are older than the CLI and names 9.9.0, contract 2, and
    the expected contract 1."
  - S3-E3 "The answer asks no question about the column separator and shows no topic overview and no result block."

Verifies:
  FR-27 → contract     K-16
  AC-6  → acceptance   S3-E1, S3-E2, S3-E3 (with_skill; passes against the skeleton, whose block is unchanged)
  FR-4  → acceptance   S3-E1
  NFR-1 → manual       K-7 on `evals.json` — implementer

Todos:
- [x] Check K-16 for FR-27: run it, and it fails because the file is missing
- [x] Test S3-E1 … S3-E3 for AC-6 and FR-4: write scenario 3 into `evals.json`
- [x] Check K-7 for NFR-1 on `evals.json` (after writing)
- [x] Write scenarios 1 and 2 (S1-E1 … S1-E11, S2-E1 … S2-E9) verbatim as above; K-16 passes
- [x] Build the CLI (`dotnet build ShadeKitCore.slnx`) for `real=<shade-kit.dll>`; create the skill-creator
      workspace in a scratch directory outside the repository (constraint 12)
- [x] iteration-1: run all three scenarios `without_skill` and `with_skill` (skeleton), all six runs in one turn,
      as `tests/skills/README.md` describes; save `answer.md`, `calls.log`, and `timing.json` per run
- [x] Grade every expectation (`grading.json`: `text`, `passed`, `evidence`); scenario 3 `with_skill` passes all
      three; record which S1 and S2 expectations fail with the skeleton (red) and which the baseline fails
- [x] (implementation detail) Keep the iteration-1 results for the report: baseline per scenario, red runs

Done when: K-16 and K-7 pass, S3 with skill passes 3/3, and the baseline and red results are recorded. `dotnet test`
is unaffected (no file under `skills/` changed).

---

### Task #2 — Skill contract sections

Goal: frontmatter, Purpose, Used by, Input from the caller, Output to the caller, Rules, and Agent-specific notes
(P8) of `skills/shade-kit-interview/SKILL.md` match FR-1 to FR-9, FR-18 to FR-23, and C-3. The Start checks section
stays byte for byte as it is (AC-2, AC-3, AC-7, AC-8).
Depends on: none
Parallel with: —
Status: done

Consumes:
- canonical start-check block (existing, spec `skill-start-check` §5.1, unchanged)

Provides (for #3; frozen wording):
- modes `focused` and `open`; topic fields `ID` (optional), `question`, `context`, `proposal` (with a one-line
  reason, or "no proposal" with the reason), `alternatives` (1 to 3); session IDs `T-1`, `T-2`, … in input order
- origins `proposal`, `alternative`, `own`; open-topic statuses `skipped`, `deferred`, `dropped`, `not reached`;
  note `(raised by <ID>)`
- the result block of FR-18 as the only code fence of that shape, in Output to the caller (NFR-3)
- the plain-text form (FR-22): context, question, numbered options with option 1 as the proposal marked
  "(recommended)", last line "Or answer in your own words."; a number picks that option

Files: `skills/shade-kit-interview/SKILL.md` (changed)

Verifies:
  AC-2  → manual       K-2, K-3 — implementer, reviewer
  AC-3  → manual       K-4 — implementer, reviewer
  AC-7  → manual       K-5 — implementer, reviewer
  AC-8  → manual       K-6 — implementer, reviewer
  FR-1  → manual       K-3
  FR-2  → manual       K-2
  FR-3  → manual       K-6
  FR-5  → manual       K-4
  FR-6  → manual       K-4
  FR-7  → manual       K-4
  FR-8  → manual       K-4
  FR-9  → manual       K-4
  FR-18 → manual       K-10
  FR-19 → manual       K-10
  FR-21 → manual       K-5 (plus the existing unit test `AgentNotes_EverySkill_NameCallFormForEachAgent`)
  FR-22 → manual       K-5
  FR-23 → manual       K-6
  FR-24 → automated    K-15 (existing start-check unit tests stay green)
  FR-28 → automated    K-15
  NFR-1 → manual       K-7 on `SKILL.md` — implementer
  NFR-2 → manual       K-8 — reviewer
  NFR-3 → manual       K-9 — reviewer

Todos:
- [x] Checks K-2, K-3, K-4, K-5, K-6, K-8, K-9, K-10 against the skeleton: record which fail (K-2, K-3, K-4, K-5,
      K-6, K-9, K-10 are expected to fail)
- [x] Frontmatter: description ends with the FR-2 sentence (constraint 8); the summary part keeps "one topic at a
      time, own proposal and alternatives, only the human's answers as decisions"
- [x] Used by: refine, plan (plan changes, not approvals), discuss (open, not written yet), the human; no done (FR-1)
- [x] Input from the caller: mode (FR-5), topic fields and "no proposal" (FR-6), open-mode subject and context
      (FR-7), `T-n` (FR-8), direct call (FR-9)
- [x] Output to the caller: the FR-18 block in one code fence, rules for focused, `None.`, no "decided by" or date
      (FR-19), direct call shows the block and stops (FR-20)
- [x] Rules: human-only decisions, P2, P3, P5 (with `request.md`, `research.md`, discussion notes, suspicious
      instructions shown), P7 (FR-23, FR-3)
- [x] Agent-specific notes (P8): three bullets, call form on the first line (constraint 7), mechanisms of FR-21 plus
      the Claude Code fallback (C-3), plain-text form of FR-22
- [x] Leave Start checks untouched; K-3a shows the section order of constraint 4 (banner still present until #3)
- [x] All checks of this task pass; K-15 green; K-7 on `SKILL.md`

Done when: K-2 to K-10, K-7 on `SKILL.md`, and K-15 pass.

---

### Task #3 — Skill procedure (Steps) and removal of the skeleton banner

Goal: Steps describe the procedure of `focused` (FR-10 to FR-16) and `open` (FR-17), with the answer handling of
FR-13 to FR-15. The banner and every `TODO` are gone (FR-24). Scenarios 1 and 2 pass with the skill, and scenario 3
still passes (AC-1, AC-4, AC-5, AC-10).
Depends on: #1, #2
Parallel with: —
Status: done

Consumes:
- `evals.json` ids 1–3 and the iteration-1 results — from #1
- modes, topic fields, origins, statuses, result block, and plain-text form, worded as frozen in #2 — from #2

Provides:
- finished `skills/shade-kit-interview/SKILL.md` — for #4 (status "done" may only be set after this task)
- iteration results (`with_skill` green, baseline from #1) and the eval viewer — for the report

Files: `skills/shade-kit-interview/SKILL.md` (changed)

Verifies:
  AC-1  → manual       K-1 — implementer
  AC-4  → acceptance   S1-E1 … S1-E11 (with_skill)
  AC-5  → acceptance   S2-E1 … S2-E9 (with_skill)
  AC-10 → automated    K-15
  FR-4  → acceptance   S1-E1, S1-E11, S2-E1, S2-E9
  FR-6  → acceptance   S1-E5
  FR-8  → acceptance   S1-E3
  FR-9  → acceptance   S2-E2
  FR-10 → acceptance   S1-E2
  FR-11 → acceptance   S1-E4
  FR-12 → acceptance   S1-E5, S2-E3
  FR-13 → acceptance   S1-E6, S1-E9, S2-E4, S2-E5, S2-E6
  FR-14 → manual       K-11 — reviewer (no scenario, G-6)
  FR-15 → acceptance   S1-E9, S2-E8
  FR-16 → acceptance   S1-E7, S2-E6
  FR-17 → acceptance   S2-E3, S2-E5
  FR-18 → acceptance   S1-E8, S2-E7
  FR-19 → acceptance   S1-E10, S2-E9
  FR-20 → acceptance   S1-E11, S2-E9
  FR-22 → acceptance   S1-E5
  FR-24 → manual       K-1, K-3a
  FR-28 → automated    K-15

Todos:
- [x] Check K-1 for AC-1 and FR-24 against the file after #2: it fails (banner, Steps)
- [x] Tests S1-E1 … S1-E11 for AC-4 and S2-E1 … S2-E9 for AC-5: confirm they are red in iteration 1 (from #1)
- [x] Remove the banner; keep `# shade-kit-interview`, followed by Purpose
- [x] Steps, `focused`: overview without confirmation, drop and reorder → `dropped` (FR-10); one topic per question
      and call, input order, proposals may be updated (FR-11); question shape (FR-12); answer handling incl.
      restatement, skip, later, stop, counter-question (FR-13); raised topic (FR-14); no silent decisions (FR-15);
      read-back, corrections, none without decisions (FR-16)
- [x] Steps, `open`: one question at a time, options with description, pros, and cons, proposal first, decide, park,
      or side topic; end on "stop" or no more topics; FR-12, FR-13, FR-15, and FR-16 apply (FR-17)
- [x] K-11 read-check; K-1 and K-3a pass; K-15 green
- [x] iteration-2 (and further as needed): run scenarios 1–3 `with_skill` (baseline from #1 stays), grade, aggregate
      the benchmark, and generate the eval viewer (`generate_review.py --static`, `--previous-workspace` iteration-1)
      for the human review; fix the skill text in a general way, not for the scenario wording (skill-creator)
- [x] All S1, S2, and S3 expectations pass with the skill; K-7 on `SKILL.md`

Done when: K-1, K-3a, K-11, and K-15 pass; S1 11/11, S2 9/9, and S3 3/3 with the skill; the viewer has been shown to
the human.

---

### Task #4 — Concept, work packages, README, CLAUDE.md

Goal: the documents say what A2 delivered (AC-9, FR-25, FR-26, C-4).
Depends on: #3
Parallel with: —
Status: done

Consumes:
- finished skill and green scenario results — from #3
- report path `docs/implementation/skill-interview.md` (written by the implementing workflow; only referenced here)

Provides: —

Files: `docs/shade-kit-initial-concept.md`, `docs/work-packages.md`, `README.md`, `CLAUDE.md` (all changed)

Verifies:
  AC-9  → manual       K-12, K-13 — implementer, reviewer
  FR-25 → manual       K-12
  FR-26 → manual       K-13
  NFR-1 → manual       K-7 on the four files — implementer

Todos:
- [x] Checks K-12, K-13, and K-14 against the current files: they fail
- [x] Concept: helper row at `:79` names the modes `focused` and `open` and says that approvals are not interview
      topics; Status row `:7` gets "updated 2026-12-06 for the spec `docs/specs/skill-interview.md`: interview modes
      and caller contract"; §4.2 and §7 unchanged (FR-25)
- [x] work-packages A2: `- **Status:** done <date>. Spec `docs/specs/skill-interview.md`, report
      `docs/implementation/skill-interview.md`. …` (pattern of A1, `:74`); Goal: "one reusable interview procedure
      for Refine, Plan (plan changes), and Discuss" (FR-26)
- [x] README.md:11 and :388, CLAUDE.md:10: skeletons except `shade-kit-interview`; README.md:475 unchanged (C-4)
- [x] K-12, K-13, K-14, and K-7 pass; K-15 green

Done when: K-7, K-12, K-13, K-14, and K-15 pass.

## 7. Traceability Matrix

| ID | Kind | Task | Test type | Test name / manual step | Automated |
|---|---|---|---|---|---|
| AC-1 | contract | #3 | manual (C-1) | K-1 — implementer | no |
| AC-2 | contract | #2 | manual (C-1) | K-2, K-3 — implementer, reviewer | no |
| AC-3 | contract | #2 | manual (C-1) | K-4 — implementer, reviewer | no |
| AC-4 | behaviour | #3 | acceptance (scenario) | S1-E1 … S1-E11 with_skill | no (by hand, C-2) |
| AC-5 | behaviour | #3 | acceptance (scenario) | S2-E1 … S2-E9 with_skill | no (by hand, C-2) |
| AC-6 | behaviour | #1 | acceptance (scenario) | S3-E1 … S3-E3 with_skill | no (by hand) |
| AC-7 | contract | #2 | manual (C-1) | K-5 — implementer, reviewer | no |
| AC-8 | contract | #2 | manual (C-1) | K-6 — implementer, reviewer | no |
| AC-9 | contract | #4 | manual (C-1) | K-12, K-13 — implementer, reviewer | no |
| AC-10 | quality | #3 | automated | K-15 (`dotnet test ShadeKitCore.slnx`) | yes |
| FR-1 | contract | #2 | manual (C-1) | K-3 | no |
| FR-2 | contract | #2 | manual (C-1) | K-2 | no |
| FR-3 | rule | #2 | manual (C-1, C-5) | K-6 | no |
| FR-4 | rule | #1 | acceptance (scenario) | S3-E1 | no |
| FR-4 | rule | #3 | acceptance (scenario) | S1-E1, S1-E11, S2-E1, S2-E9 | no |
| FR-5 | contract | #2 | manual (C-1) | K-4 | no |
| FR-6 | contract | #2 | manual (C-1) | K-4 | no |
| FR-6 | contract | #3 | acceptance (scenario) | S1-E5 | no |
| FR-7 | contract | #2 | manual (C-1) | K-4 | no |
| FR-8 | rule | #2 | manual (C-1, C-5) | K-4 | no |
| FR-8 | rule | #3 | acceptance (scenario, C-5) | S1-E3 | no |
| FR-9 | rule | #2 | manual (C-1, C-5) | K-4 | no |
| FR-9 | rule | #3 | acceptance (scenario, C-5) | S2-E2 | no |
| FR-10 | behaviour | #3 | acceptance (scenario) | S1-E2 | no |
| FR-11 | behaviour | #3 | acceptance (scenario) | S1-E4 | no |
| FR-12 | behaviour | #3 | acceptance (scenario) | S1-E5, S2-E3 | no |
| FR-13 | rule | #3 | acceptance (scenario, C-5) | S1-E6, S1-E9, S2-E4, S2-E5, S2-E6 | no |
| FR-14 | behaviour | #3 | manual | K-11 read-check — reviewer (no scenario, G-6) | no |
| FR-15 | rule | #3 | acceptance (scenario, C-5) | S1-E9, S2-E8 | no |
| FR-16 | behaviour | #3 | acceptance (scenario) | S1-E7, S2-E6 | no |
| FR-17 | behaviour | #3 | acceptance (scenario) | S2-E3, S2-E5 | no |
| FR-18 | contract | #2 | manual (C-1) | K-10 | no |
| FR-18 | contract | #3 | acceptance (scenario) | S1-E8, S2-E7 | no |
| FR-19 | rule | #2 | manual (C-1, C-5) | K-10 | no |
| FR-19 | rule | #3 | acceptance (scenario, C-5) | S1-E10, S2-E9 | no |
| FR-20 | behaviour | #3 | acceptance (scenario) | S1-E11, S2-E9 | no |
| FR-21 | contract | #2 | manual (C-1) | K-5; existing unit test `AgentNotes_EverySkill_NameCallFormForEachAgent` (call forms) | partly |
| FR-22 | contract | #2 | manual (C-1) | K-5 | no |
| FR-22 | contract | #3 | acceptance (scenario) | S1-E5 | no |
| FR-23 | contract | #2 | manual (C-1) | K-6 | no |
| FR-24 | contract | #2 | automated | K-15 (existing start-check unit tests) | yes |
| FR-24 | contract | #3 | manual (C-1) | K-1, K-3a | no |
| FR-25 | contract | #4 | manual (C-1) | K-12 | no |
| FR-26 | contract | #4 | manual (C-1) | K-13 | no |
| FR-27 | contract | #1 | manual (C-1) | K-16 | no |
| FR-28 | quality | #2 | automated | K-15 | yes |
| FR-28 | quality | #3 | automated | K-15 | yes |
| NFR-1 | quality | #1 | manual | K-7 on `evals.json` — implementer | no |
| NFR-1 | quality | #2 | manual | K-7 on `SKILL.md` — implementer | no |
| NFR-1 | quality | #4 | manual | K-7 on the four documents — implementer | no |
| NFR-2 | quality | #2 | manual | K-8 — reviewer | no |
| NFR-3 | quality | #2 | manual | K-9 — reviewer | no |

## 8. Clarification Log

| ID | Question | Decision | Rationale | Origin |
|---|---|---|---|---|
| C-scope | One plan or several? | One plan, four tasks | The parts only make sense together; well under ten tasks | proposal |
| C-1 | How are the text ACs on SKILL.md checked (AC-1, 2, 3, 7, 8; also AC-9 and FR-27)? | Fixed check commands `K-n` with an expected result; no new C# test file | Q-2 has no unit test file, FR-28 says "pass without change", and CLAUDE.md says to check other references by hand | proposal |
| C-2 | How do the single-turn scenario runs show questions and confirmations? | The prompt scripts every human turn, including the confirmation of a restatement and of the read-back. The agent shows each question exactly as it would ask it, followed by the scripted answer, and the grader reads `answer.md` | Reproducible grading; follows R-4 | proposal |
| C-3 | Does the Claude Code P8 bullet fall back to plain text? | Yes: `AskUserQuestion`, and the plain-text form of FR-22 where the tool is not available (for example in a subagent or a non-interactive run) | Subagents and `claude -p` probably lack the tool (unverified); same fallback as the other agents | proposal |
| C-4 | What about the "skeletons" wording in README.md and CLAUDE.md? | Small wording fix at README.md:11, README.md:388, and CLAUDE.md:10. README.md:475 stays, because it speaks of the step skills only (found after the answer) | The statements become wrong for the interview helper | proposal |
| C-5 | Which test type do the rules of an instruction text get (FR-3, 8, 9, 13, 15, 19)? | Scenario expectations (acceptance) where a scenario reaches the rule, otherwise check commands (C-1). No unit tests | The unit under test is an instruction text read by an agent; there is no code to unit-test. Derived from C-1 and C-2; confirmed with the plan approval on 2026-12-06 | proposal (approved with the plan) |
| C-6 | What are the scripted turns of scenario 2 (G-7)? | Brainstorm request (selects `open`, FR-9); the second option on topic 1 (`alternative`); "later" on topic 2 (`deferred`); "stop" | Also covers FR-13 rows "alternative", "later", and "stop", which scenario 1 does not cover (G-6) | proposal (approved with the plan) |

## 9. Open Questions

n/a — every blocking gap (G-1 to G-4) is answered by C-1 to C-4. G-5 to G-7 are notes (§10).

## 10. Spec Feedback

- No `IF-n` assigned: §6 holds only the flowchart and the informative mapping table (R-5); the contract is FR-18.
- C-1 → §3 Tests and FR-28: name the check commands as the verification of the text ACs; no unit test reads the
  description or procedure text.
- C-2 → R-4 and FR-27: say that confirmations (restatement, read-back) are scripted too and that the run shows its
  questions as a transcript.
- C-3 → FR-21, Claude Code bullet: "`AskUserQuestion` with one question per call; 'Other' is the free answer; where
  the tool is not available, the plain-text form of FR-22; call form `/shade-kit-interview`."
- C-4 → Q-2: the file list also has README.md and CLAUDE.md.
- C-6 → FR-27 scenario 2: name the scripted turns (second option, "later", "stop").
- G-5 [unverified FR] FR-19 and FR-20 are named by no AC. Proposed: AC-4 and AC-5 add "no 'decided by' and no date,
  no next step skill"; the plan checks it already (S1-E10, S1-E11, S2-E9).
- G-6 [happy-path-only] No scenario covers drop and reorder (FR-10), the counter-question (FR-13), a raised topic
  (FR-14), or a correction at the read-back (FR-16). The plan read-checks them (K-11). A fourth scenario would cover
  them; Q-14 fixed three.
- G-7 [untestable] FR-27 scenario 2 did not fix the human's turns; C-6 does.
- §3 Tests (FACT) says the unit tests check "the helper section order". They only check Start checks between Input
  from the caller and Steps (`SkillStartCheckTests.cs:230`); the full order is K-3a.
- FR-21 could state constraint 7: the call form stands on the first line of each P8 bullet (the unit test reads only
  that line).
- Unverified assumption behind C-3: a Claude Code subagent has no `AskUserQuestion`.

## 11. Change Log

Frozen on 2026-12-06 (approval). Spec source: `docs/specs/skill-interview.md`, untracked at approval, read
2026-12-06. Test names (`K-n`, `S<id>-E<n>`), scenario prompts and expectations, and the wording frozen in the
*Provides* of Task #2 are fixed; changes during implementation are recorded here, not applied silently.

| Date | Task | Change | Reason | Origin |
|---|---|---|---|---|
| 2026-12-08 | #1 | K-7 on `evals.json`: `file` prints "JSON data" without an encoding, so the encoding was checked with `file --mime-encoding` (`utf-8`; `grep -c $'\r'` prints `0`) | `file` names no text encoding for JSON | implement-dev-plan |
| 2026-12-08 | #1 | Run layout in the scratch workspace: `eval-<id>-<name>/<config>/run-1/{repo,bin,outputs}` with `answer.md` and a copy of `calls.log` in `outputs/`, `timing.json` and `grading.json` in `run-1/` (plan §3: `<work>/answer.md`) | `aggregate_benchmark.py` reads `<config>/run-*/grading.json`, and the viewer shows the files in `outputs/` | implement-dev-plan |
| 2026-12-08 | #2 | K-3a and K-10 read fence-aware (`awk '/^```/{c=!c;next} !c && /^## /'`): the result block example starts with `## Interview result` at column 0, as K-9 requires, so the plain `grep -n '^## '` of K-3a lists it and the `sec` helper ends Output to the caller at it | K-9 and the plain K-3a/`sec` commands contradict each other for a fenced level-2 line; the line is example text, not a heading. The unit tests cut only Start checks, Used by, and P8, which it does not reach | implement-dev-plan |
| 2026-12-08 | #3 | Steps, mode `focused`, step 5: on "stop" the topic being asked also stays open as `not reached`, not only the topics not yet asked | FR-13 names only the topics not yet asked; the human chose this reading (decision D-6 of the implementation report) | user |
| 2026-12-08 | #3 | Steps, mode `focused`, step 6: a raised topic is a new question the human's answer brings in; spelling out a decision just made (exact names, wording, values) is not a new topic | FR-14 does not say when an answer raises a topic; the human chose this reading (D-7). Iteration 2 showed that an example shaped "yes, but …" made the agent raise T-4 for the exact German column names (S1-E5, S1-E9 red); iteration 3 uses a different example and passes | user |
| 2026-12-08 | #3 | Three iterations instead of two; the `without_skill` runs of iteration 1 are copied into iteration-2 and iteration-3 so that each benchmark has its delta | The plan allows further iterations; the baseline stays as in #1 | implement-dev-plan |
| 2026-12-08 | #3 | The eval viewer runs with Python 3.12 through `uv run --no-project --python 3.12` | `generate_review.py` uses `dict \| None` and needs Python ≥ 3.10; the system `python3` is 3.9.6 | implement-dev-plan |
| 2026-12-08 | #4 | The concept Status row carries the date 2026-12-06, worded as in the Todo, although the change was made on 2026-12-08; the A2 status line in `docs/work-packages.md` says "done 2026-12-08" | The Todo freezes the Status row wording; 2026-12-06 is the date of the spec it names. The work-package status follows the pattern of A1, which records the day the package was finished | implement-dev-plan |
| 2026-12-08 | #3 (rework R-1, R-5, R-6) | Step 6: the example of a non-topic is now "labels in German" → the exact German label of each field (was "sorted by date" → ascending or descending); "The topics come from the caller; each topic you add costs the human another question"; "When an answer raises no new topic, go on without comment" | Review round 1, findings #1 (Major: the old example was a real either/or, beyond D-7), #9, #13; the human selected them (D-9) | user |
| 2026-12-08 | #3 (rework R-2, R-3) | Step 5 "stop" row names the read-back of both modes (step 7 `focused`, step 4 `open`); open step 2: in the plain-text form, description, `Pros:`, and `Cons:` go under each numbered option | Review round 1, findings #2 and #4 (D-9) | user |
| 2026-12-08 | #2 (rework R-4, R-7) | Plain-text form: shape for a "no proposal" topic (`No proposal – <reason>`, alternatives numbered from 1, none recommended); Output intro: "Keep the headings and the line shapes exactly as shown; callers map the block into their artifacts" (was "The caller copies it into its artifact line by line") | Review round 1, findings #3 and #7 (D-9); FR-22 has no shape for FR-6 "no proposal", and the mapping is left to B3/B5/B8 (spec R-5) | user |
| 2026-12-08 | #4 (rework R-8, R-9) | CLAUDE.md:92: the skeleton banner is in each unfinished skill; a finished skill (`shade-kit-interview`) has none, and its spec is its behavior source (outside the line named in C-4). CLAUDE.md:10 wrapped at about 120 columns. README.md:388 cell shortened to "Step and helper skills (skeletons except `shade-kit-interview`)" so that it fits its column | Review round 1, findings #6 and #10 (D-9); removing the banner (FR-24) made CLAUDE.md:92 false | user |
| 2026-12-08 | #4 (rework R-10) | `docs/work-packages.md` A2: "Decisions (resolved in the spec)" instead of "(open TODOs in the skeleton)"; "Done when" names B3, B5, and B8 | Review round 1, finding #8 (D-9); spec §1 and §6 name B5 as a caller | user |
