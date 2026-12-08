> **Date:** 2026-12-08
> **Plan:** docs/plans/skill-interview.md @ 551d462
> **Spec:** docs/specs/skill-interview.md @ 551d462
> **Branch:** feature/skills-first-steps
> **Mode:** direct
> **Status:** complete. Deferred review findings are in §9.

# Helper skill `shade-kit-interview`: modes, caller contract, and scenario tests

## 1. Summary

This run implemented the plan `docs/plans/skill-interview.md` (work package A2):
- `skills/shade-kit-interview/SKILL.md` is no longer a skeleton. It has the modes `focused` and `open`, the topic
  input, the fixed result block, the procedure of both modes, the plain-text form, and one P8 bullet per agent.
- `tests/skills/shade-kit-interview/evals.json` holds the three scenarios of FR-27.
- The concept, `docs/work-packages.md`, README.md, and CLAUDE.md say what A2 delivered.

All 4 tasks are done. There were 2 review rounds and 1 rework round (R-1 … R-10). With the skill, the scenarios pass
S1 11/11, S2 9/9, and S3 3/3 (baseline without the skill: 5/11, 4/9, 0/3). The full suite passes (2243/2243).
**Nothing has been committed.** Review the diff with `git diff` and the untracked files in §10, and commit what you
accept.

## 2. Preconditions

- **Working tree at start:** clean. **FACT:** `git status --porcelain` printed nothing on branch
  `feature/skills-first-steps`, so no question was needed.
- **Plan-set dependencies:** n/a. The plan is a single plan.
- **Partial implementation found:** no. Every Todo was unticked at the start.

## 3. Consistency Check

The plan already names its check commands `K-n`, so the consistency findings of this run are named `F-n`.

| ID | Finding | Severity | IDs / tasks | Decision |
|---|---|---|---|---|
| F-1 | The plan has no `Spec: … @ <commit>` header. Spec and plan were committed together in `551d462`, and the spec has not changed since, so the plan works from the current spec. | note | all | recorded |
| F-2 | Codebase Findings says "no `docs/plans/` folder yet". The folder now holds this plan. | note | — | recorded |
| F-3 | Every `file:line` source the plan names (SkillStartCheckTests.cs, RepositorySkills.cs, CLAUDE.md, concept, work-packages, README, agent-capabilities, refine) still holds. | note | constraints 3–7, 10, 12 | recorded |
| F-4 | C-3 extends FR-21: Claude Code falls back to the plain-text form. The plan lists this under Spec Feedback. | note | FR-21 | recorded |

There were no blocking findings. Known Spec Feedback carried over, not checked again: plan §10 (C-1 … C-6, G-5 …
G-7, FR-21 call-form line, the unverified C-3 assumption).

## 4. Skills

**Runtime discovery:** 6 candidates came out of matching the runtime list against the plan.

| Skill | Category | Proposed use | Outcome |
|---|---|---|---|
| `skill-creator:skill-creator` | workflow / tooling | implementation (#1–#3) | kept (D-1) |
| `mattpocock-skills:writing-for-agents` | knowledge | implementation (#2–#4) | dropped by the user (D-1) |
| `mattpocock-skills:code-review` | reviewer | review | kept (D-2) |
| `anthropic-skills:skill-creator` | workflow | excluded: a second copy of skill-creator | stayed excluded |
| `cc-ai-dotnet:*`, `cc-ai-dev:code-design` | knowledge | excluded: no C# change (C-1, FR-28) | stayed excluded |
| `claude-md-management:*` | tooling | excluded: one wording change in CLAUDE.md | stayed excluded |

No skill was added (D-3).

**Mapping (confirmed in D-5) and what was actually loaded:**

| Task | Mapped skills | Loaded |
|---|---|---|
| #1 | `skill-creator:skill-creator` | `skill-creator:skill-creator`, loaded once in this session before the first change of Task #1 |
| #2 | `skill-creator:skill-creator` | the same load (direct mode, one session) |
| #3 | `skill-creator:skill-creator` | the same load; its run-and-grade loop, `aggregate_benchmark.py`, and `generate_review.py` were used |
| #4 | — | — |
| Review | `mattpocock-skills:code-review` | loaded by the review sub-agent in round 1, which ran the Standards and Spec axes as two parallel sub-agents |

## 5. Implementation

The plan tests text with check commands `K-n` (C-1) and behaviour with scenario expectations `S<id>-E<n>` (C-2).

| Task | Title | Status | Planned checks / expectations | Green | Files | Deviations | Attempts |
|---|---|---|---|---|---|---|---|
| #1 | Scenario tests (baseline and red runs) | done | K-16, K-7; S3-E1 … E3 | all | `tests/skills/shade-kit-interview/evals.json` (new) | 2 (Change Log) | 1 |
| #2 | Skill contract sections | done | K-2 … K-10, K-7, K-15 | all | `skills/shade-kit-interview/SKILL.md` | 1 (Change Log); 2 more from rework | 1 |
| #3 | Skill procedure and banner removal | done | K-1, K-3a, K-11, K-15; S1-E1 … E11, S2-E1 … E9, S3-E1 … E3 | all (iteration 3 and 4) | `skills/shade-kit-interview/SKILL.md` | 4 (Change Log); 2 more from rework | 3 iterations, plus 1 after the rework |
| #4 | Concept, work packages, README, CLAUDE.md | done | K-12, K-13, K-14, K-7, K-15 | all | concept, `docs/work-packages.md`, README.md, CLAUDE.md | 1 (Change Log); 2 more from rework | 1 |

**Red results before the change (Todos "the checks fail"):**
- **#1:** K-16 failed with exit code 2 (file missing).
- **#2:** against the skeleton, K-2, K-3, K-4, K-5, K-6, K-9, and K-10 failed and K-8 passed, as planned.
  K-1 printed 6.
- **#3:** after #2, K-1 printed 2 (banner lines).
- **#4:** K-12 (helper row without modes, Status row without this spec), K-13 (no A2 status, old goal), and K-14
  (README.md:11 and :388, CLAUDE.md:10 said "skeletons") failed.

**Scenario runs** (scratch workspace `/private/tmp/claude-501/s/323451472382/scratchpad/shade-kit-interview-workspace`,
one run per configuration; the baseline of iteration 1 was copied into later iterations):

| Iteration | Skill text | S1 (11) | S2 (9) | S3 (3) | Pass rate with / without skill |
|---|---|---|---|---|---|
| 1 | skeleton | 5 | 4 | 3 | 63.0 % / 29.7 % |
| — | baseline (no skill) | 5 | 4 | 0 | — |
| 2 | after #2 and #3 | 9 (S1-E5, S1-E9 red: raised T-4 for the exact German column names) | 9 | 3 | 94.0 % / 29.7 % |
| 3 | step 6 sharpened (D-7) | 11 | 9 | 3 | 100 % / 29.7 % |
| 4 | after rework R-1 … R-10 | 11 | 9 | 3 | 100 % / 29.7 % |

The human saw the eval viewer of iteration 3 and accepted it (D-8). The viewer of iteration 4 is
`review-iteration-4.html` in the workspace. Red in iteration 1 with the skeleton: S1-E2, E3, E5, E8, E9, E11 and
S2-E2, E4, E5, E7, E9. The baseline failed S1-E1 and S2-E1 because it called `feature current` and `status`, and it
failed all of S3.

Final full run: `dotnet test ShadeKitCore.slnx` → 2243 passed, 0 failed (2026-12-08, after rework; repeated by the
round-2 reviewer). `git diff --stat -- tests/CreativeCoders.ShadeKit.Core.UnitTests` is empty (FR-28).

## 6. Deviations from the Plan

The Change Log rows added to `docs/plans/skill-interview.md` during this run, verbatim:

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

The readings of FR-13 (D-6) and FR-14 (D-7) are decisions the human made about an ambiguous requirement. They do not
change what the spec asks for, but the spec should state them (§9).

## 7. Review

| Round | Report | Findings (per severity) | Selected | Deferred | Rework result |
|---|---|---|---|---|---|
| 1 | `docs/reviews/2026-12-08-feature-skills-first-steps-working-tree.md` | Critical 0 · Major 1 · Minor 9 · Info 6 | #1, #2, #3, #4, #6, #7, #8, #9, #10, #13 (D-9) | none; #5 and #16 are resolved by this report; Info #11, #12, #14, #15 need no change | R-1 … R-10 applied; iteration 4 S1 11/11, S2 9/9, S3 3/3 |
| 2 | `docs/reviews/2026-12-08-feature-skills-first-steps-working-tree-round-2.md` | new: Critical 0 · Major 0 · Minor 2 · Info 3; R-1 … R-10 resolved | none (D-10) | Minor #1, #2; Info #4, #5 | — |

**Reviewer skills used:** `mattpocock-skills:code-review` in round 1 (two parallel sub-agents, Standards and Spec).
Round 2 was a delta review without a reviewer skill.

**Plan conformance in the final round:**
- K-1 … K-16 pass.
- All 46 prompts and expectations of `evals.json` match Task #1 word for word.
- The result block matches FR-18 byte for byte.
- The scenario grades of iterations 3 and 4 were checked again and confirmed.
- Every delta change has a Change Log row.
- Every changed file is within plan §5.

## 8. Decisions Log

| ID | Phase | Question | Decision | Origin |
|---|---|---|---|---|
| D-1 | 2 | Which skills does the implementer load? | `skill-creator:skill-creator`; `writing-for-agents` dropped | user's own (proposal had both) |
| D-2 | 2 | Which skill does the review use? | `mattpocock-skills:code-review` | proposal |
| D-3 | 2 | Add skills the proposal missed? | No additions | proposal |
| D-4 | 4 | Direct or sub-agents? | Direct | proposal |
| D-5 | 3 | Task-to-skill mapping | Adopted: #1–#3 `skill-creator:skill-creator`, #4 none | proposal |
| D-6 | 5 (#3) | Which status does the topic being asked get on "stop" (FR-13)? | `not reached`, like the topics after it | proposal |
| D-7 | 5 (#3) | When does an answer raise a new topic (FR-14)? | Only when the human's answer itself opens a decision no listed topic covers; details the agent would merely like to know are not added | proposal |
| D-8 | 5 (#3) | Eval viewer of iteration 3 reviewed: how to go on? | Accept, go on to Task #4 | proposal |
| D-9 | 7 (round 1) | Which review findings to fix now? | #1, #2, #3, #4, #6, #7, #8, #9, #10, #13 | user's own (proposal recommended #1 and "accept the rest") |
| D-10 | 7 (round 2) | Which round-2 findings to fix now? | None; accept as is and go to the report | user's own (proposal recommended #1 + #2) |

## 9. Open Items

**Deferred review findings (D-10):**
- Round 2 #1 (Minor), CLAUDE.md:94-95: "The skill names are Decided there" can now be read as the interview spec.
  Proposed: "Decided in concept §3.2".
- Round 2 #2 (Minor), CLAUDE.md:105: the section order lists "skeleton banner" without the condition that lines
  93-94 now set. Proposed: "skeleton banner (unfinished skills only)".
- Round 2 #4 (Info), SKILL.md:106: "go on without comment" could be narrowed to "do not explain why an answer raised
  no new topic". It did no harm in iteration 4.

**Test coverage (round 2 #5, round 1 #13):**
- No scenario covers a "no proposal" topic, or an answer that really opens a new topic (the positive side of FR-14,
  `raised by`).
- The FR-10 drop and reorder, the counter-question, and a correction at the read-back are only read-checked (K-11, G-6).
- Each configuration ran once (n = 1).

**Spec feedback for a later revision of `docs/specs/skill-interview.md`:**
- FR-13: "stop" also leaves the topic being asked open as `not reached` (D-6).
- FR-14: an answer raises a topic only when it opens a new decision; spelling out a decision just made is not a
  topic (D-7).
- FR-22: shape for a "no proposal" topic (`No proposal – <reason>`, alternatives from 1, none recommended).
- FR-16: what happens when a re-asked entry gets "skip" or "stop" (round 1 #12).
- The plan's own Spec Feedback (§10: C-1 … C-6, G-5 … G-7, the FR-21 call-form line) is still open.

**Unverified:**
- Whether a Claude Code subagent has `AskUserQuestion` (plan §3). In every with-skill run the agent said the tool was
  not available and used the plain-text form. That is consistent with C-3, but not checked against documentation.

**Other:**
- `simplify.md` in the repository root is untracked. It appeared at 10:14 during the run, and this run did not write
  it. Decide yourself whether to keep it; it is not part of this change.
- The benchmark header in the scratch file `iteration-4/benchmark.md` says "3 runs each" and "Tokens 0 ± 0". The
  per-scenario grades are not affected.

No consistency note (F-1 … F-4) needs action. No task is blocked or partial. Every skill the user asked for could be
loaded.

## 10. Hand-over

The changes are **uncommitted**:
- **Modified:** `skills/shade-kit-interview/SKILL.md`, `docs/plans/skill-interview.md` (ticks, Status, Change Log
  only), `docs/shade-kit-initial-concept.md`, `docs/work-packages.md`, README.md, CLAUDE.md.
- **New:** `tests/skills/shade-kit-interview/evals.json`, `docs/reviews/` (two review reports), and this report.

Suggested next steps:
1. `git diff` and `git status`: review the changes against this report and the plan.
2. `git add` and `git commit` what you accept. Stage the files by name and leave out `simplify.md`. The Change Log
   in the plan explains every difference from the frozen plan.
3. The deferred findings and the spec feedback are listed in §9.
