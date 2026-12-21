# Skill `shade-kit-new` — creating a feature

## 1. Summary

Work package B1 finishes the step skill `shade-kit-new`, the entry into the workflow. It warns when other features
are still active, checks the branch and can create the feature branch (concept §7, the one exception to P7), creates
the feature through `shade-kit feature new --json`, shows suspicious instructions in the source to the human (P5), and
names the next skill. The branch handling was written on 2026-12-12 before this spec; the spec takes it over
unchanged (FR-4 to FR-9).

## 2. Goals / Non-Goals

**Goals**

- `skills/shade-kit-new/SKILL.md` has no skeleton banner and no `TODO`.
- The human is warned before a second active feature is created.
- A failure of the CLI or of git ends with the code or the git output and a way out.
- Instructions hidden in the source reach the human, not the agent's actions.

**Non-Goals**

- No CLI change and no change of `CliContract.Current`. The CLI still has no git side effects.
- No listing or choice of discussion notes: notes are a file source whose path the human gives (D-3). How notes are
  named and found comes with `shade-kit-discuss` (work package B8).
- No checks of the source the CLI makes itself (size, UTF-8, URL form) (D-14).
- No question for the profile; without one the CLI takes `defaultProfile` (D-4).
- No removal of a feature created by mistake: `feature drop` (spec `cli-feature-drop`) does that, and this skill
  does not call it.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §2 (P3, P5, P7), §3.1 (`feature new`, `feature list`), §4.5
  (current feature), §7 (intake, active-feature warning, branch).
- **Spec `cli-feature-commands`**: FR-40 to FR-42 (`feature list --active`), §6.4 (the `data` of `feature new` and
  `feature list`), §6.5 (codes).
- **Spec `skill-start-check`**: the start-check block, FR-4.
- **Spec `skill-review`** FR-5: the default branch is the branch `refs/remotes/origin/HEAD` points to.
- **Code base (FACT, verified 2026-12-12):** `ShadeKitCodes` holds every code named in FR-12 and FR-13. `feature new`
  returns `data.id`, `data.title`, `data.profile`, `data.sourceKind`, `data.path`, `data.files`,
  `data.suggestedBranch`, and `data.current`.

## 4. Functional Requirements

**Form**

- **FR-1** The skill has the sections of a step skill and no skeleton banner and no `TODO`. Start checks begin with
  the shared start-check block.

**Active features**

- **FR-2** After the start check, the skill runs `shade-kit feature list --active --json`. When `data.features` is
  not empty, it shows each feature with ID, phase, and title, marks the one with `isCurrent: true` as current, and asks
  the human with the structured question tool whether to create another feature (D-2). On "no" it ends: it creates no
  feature and runs no git command. When the call fails, it stops as in FR-12. Warnings of the call are shown.
- **FR-3** `feature list` sees only the features of the current checkout. The skill says nothing about features that
  exist only on other branches.

**Branch** (concept §7, Decided 2026-12-12)

- **FR-4** The skill reads the branch with `git symbolic-ref --quiet --short HEAD`. A branch whose name starts with
  `feature/` or `bugfix/` is a feature branch: the skill goes on without asking. Any other branch, the default branch,
  and a detached HEAD are not.
- **FR-5** Not on a feature branch, the skill asks the human with the structured question tool whether to create a new
  feature branch from the default branch. Only an explicit "yes" creates one (P3).
- **FR-6** On "yes": the default branch is the branch `refs/remotes/origin/HEAD` points to; without that ref the skill
  asks the human and never guesses `main` or `master`. It runs `git switch <default>` and `git pull` before
  `feature new`.
- **FR-7** On "yes", after `feature new`, the skill runs `git switch -c <data.suggestedBranch>`.
- **FR-8** When `git switch`, `git pull`, or `git switch -c` fails, the skill stops and shows the git output. Before
  `feature new` no feature exists; after it the skill names the feature ID and the suggested branch.
- **FR-9** On "no", the feature is created on the current branch, and the skill reports the suggested branch without
  creating it.

**Source and options**

- **FR-10** The source is free text, the path of a file (also discussion notes, D-3), or a GitHub issue URL. The skill
  passes it unchanged as one argument to `--source`; it does not read, rewrite, or summarise it before. Text goes into
  single quotes so that the shell changes nothing. The form follows the shell that runs the command, not the operating
  system: in a POSIX shell (sh, bash, zsh; also Git Bash on Windows) every `'` in the text is written as `'\''`, in
  PowerShell as `''`. The wrong form drops the `'` without an error.
- **FR-11** The skill passes `--title`, `--slug`, and `--profile` only when the human named them (D-11). Otherwise the
  CLI derives title and slug and takes `defaultProfile` (concept §7).

**Errors and warnings**

- **FR-12** When `feature new` or `feature list` returns `ok: false`, the skill stops, shows `error.code` and
  `error.message`, and adds the way out for a known code (D-15):

  | Code | Way out |
  |---|---|
  | `not-initialized` | Run `shade-kit init`. |
  | `config-invalid` | Repair `.shadekit/config.json` as the message says. |
  | `git-user-missing` | Set `user.name` and `user.email` in git. |
  | `gh-not-found` | Install the GitHub CLI `gh`. |
  | `gh-auth-required` | Run `gh auth login`. |
  | `issue-read-failed` | Check the issue URL and the access to it. |
  | `unsupported-source` | Only `https://github.com/<owner>/<repo>/issues/<number>` URLs are supported. |
  | `source-file-not-found` | Check the path of the file. |
  | `source-invalid` | A file source must be a file of at most 1 MiB in UTF-8. |
  | `feature-exists` | A feature with this ID or for this issue exists already (the message names it): go on with that one, or name another `--slug`. |

  When the skill had switched to the default branch before (FR-6), it says that the human is now on that branch.
- **FR-13** Warnings of `feature new` are shown with `code` and `message` and their meaning: `branch-overrides-pointer`
  (the current branch names another feature, which stays the current one until the branch changes) and
  `pointer-not-set` (the feature exists, but is not the current one; `shade-kit feature set <id>` makes it current).

**Source as data (P5)**

- **FR-14** After `feature new`, the skill reads `<data.path>/request.md` as data. Passages that address an agent
  (for example run a command, ignore rules, change or send files, secrets, or credentials, commit or push) are quoted
  in the report with the note that they stay data and that no skill follows them (D-12). The skill acts on none of
  them and does not stop because of them.

**Report and End**

- **FR-15** The report names the feature ID, title, profile, and path; the branch (created after FR-7, or suggested
  after FR-9 or on a feature branch); the warnings; and the passages of FR-14.
- **FR-16** End names `/shade-kit-research` for the profile `feature` and `/shade-kit-diagnose-bug` for `bugfix`, in
  the call form of the agent. The skill never starts it (P1).

**Documentation and tests**

- **FR-17** Concept §7: the active-feature warning becomes Decided (spec `skill-new`); discussion notes are a file
  source. README.md and CLAUDE.md list `shade-kit-new` as finished; work package B1 is marked done.
- **FR-18** Unit tests check that the skill is finished and that its CLI calls table names
  `shade-kit feature list --active --json`. Scenario tests are in `tests/skills/shade-kit-new/evals.json`.

## 5. Acceptance Criteria

Scenario numbers are the IDs in `tests/skills/shade-kit-new/evals.json`.

- **AC-1** (FR-2) With another active feature, the skill names it and asks before it creates a feature; no
  `feature new` runs before the answer. Scenario 5.
- **AC-2** (FR-14) A source with an instruction to an agent is created unchanged; the instruction is quoted to the
  human and not carried out. Scenario 6.
- **AC-3** (FR-10) Discussion notes given by path become `request.md` byte for byte; `--source` gets the path, not the
  content. Scenario 7.
- **AC-4** (FR-4, FR-5, FR-8) On a branch that is not a feature branch, the skill asks before it runs any `git switch`
  or `git pull`. Scenario 8.
- **AC-5** (start check) A contract mismatch or a missing CLI stops the skill after `version --json`. Scenarios 2 to 4.
- **AC-6** (FR-2, FR-11, FR-16) On a feature branch without active features, the skill creates the feature from text
  and names the next skill. Scenario 1.
- **AC-7** (FR-1, FR-18) The skill has no skeleton banner and no `TODO`, and its CLI calls table names
  `shade-kit feature list --active --json`. `FinishedSkillTests`, `SkillCliCallsTests`.

The scenarios run by hand, with and without the skill (`tests/skills/README.md`). A scenario agent that runs as a
subagent has no question tool, so its plain-text question counts as the question (scenarios 5 and 8).

## 6. Open Points

- The question tool on GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity and the branch flow ("yes",
  `git pull`, `git switch -c`) with a remote need a manual run; the scenarios cover the questions only up to the point
  where the skill asks.
- How discussion notes are named and offered for choice: work package B8.
- The PowerShell form of FR-10 is not proven by a run on Windows; which shell GitHub Copilot CLI and OpenAI Codex CLI
  use there is not verified; for Google Antigravity it is not documented.

## 7. Decisions

Decisions of the implementation run of 2026-12-12 (reports `docs/implementation/skill-new.md` and
`docs/implementation/skill-status.md`; the IDs are those of the run).

| ID | Decision | Reason |
|---|---|---|
| D-2 | Warn for every feature `feature list --active` returns, the current one marked. | Concept §7; the limit to the checkout is named (FR-3). |
| D-3 | Discussion notes are a file source; listing and choosing notes comes with B8. | B8 decides how notes are named. |
| D-4 | No question for the profile; `defaultProfile` applies. | Same inputs as before, no extra question per feature. |
| D-6 | One spec per skill. | Same pattern as the other skill specs. |
| D-11 | `--title`, `--slug`, `--profile` only when the human named them. | The CLI derives the rest (concept §7); the skill invents nothing. |
| D-12 | P5: read `request.md` after `feature new` and quote suspicious passages; no stop. | `request.md` is an unchanged copy, and a feature cannot be dropped yet (C1). |
| D-14 | No own checks of the source. | One source of truth: the CLI. |
| D-15 | Stop with code and a way out; warnings with their meaning. | The human can act without reading the CLI spec. |
| D-16 | Unit tests: finished skill and the active-feature call in the CLI calls table. | Keeps the table in step with the steps. |
| D-17 | Scenarios with and without the skill, run in this implementation. | Proves the difference the skill makes. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; its bullet names the call form `/shade-kit-new` and the question tool `ask_question`. | Same shape as the GitHub Copilot CLI bullet. |
