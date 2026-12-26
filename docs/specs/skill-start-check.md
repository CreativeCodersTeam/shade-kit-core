# Skills — final names and shared start check

## 1. Summary

Work package A1 (`docs/work-packages.md`) freezes the names of the SHADE Kit skills before anything is distributed,
and gives every skill one shared start check: the skill calls `shade-kit version --json` once and stops with a clear
message when the CLI does not implement the contract the skill is written for. The check is one block of text,
copied word for word into every `SKILL.md`, because a skill is installed as its own directory and cannot include a
file from outside it. A unit test keeps the copies equal to the block in this spec.

## 2. Goals / Non-Goals

**Goals**

- The skill names in concept §3.2 are **Decided**, including `shade-kit-discuss` and `shade-kit-status`, which do
  not exist yet.
- Every skill names its call form for each agent (P8).
- Every skill starts with the same contract check, and a mismatch tells the human whether to update the CLI or the
  skills.
- The copies of the block cannot drift apart unnoticed.

**Non-Goals**

- Nothing specific to agent plugins: no plugin name, no plugin manifest, no plugin call form. The CLI installs the
  skills as plain skill folders, not as plugins (spec `cli-skill-install`).
- No `disable-model-invocation` and no Codex `agents/openai.yaml` (decision D-6, §8).
- No change to the CLI calls tables of the skills (spec cli-phase-commands FR-72) and no change to the CLI.
- No other `TODO` of the skills is resolved, except the call form in the agent-specific notes (FR-2).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §3.2 listed the skill names as **Proposed**; §8 said that skills
  check the contract once at their start (**Proposed**) and that how they check it is still open; §9 listed "exact
  command, skill, and field names" as an open point.
- **Code base (FACT, verified 2026-12-06):**
  - `shade-kit version --json` reports `data.version` (SemVer without build metadata) and `data.contract`
    (`CliContract.Current`, which is `1`); it has no domain error and ends with exit code `0`, or `2` on a usage error
    (spec cli-version-command FR-3 to FR-6).
  - Every step skill carried `TODO: expected contract version` and `TODO: shared start-check block for all skills`
    (`shade-kit-new` in a different wording). The helper skills had no start check.
  - `WorkflowDefinition` (`src/CreativeCoders.ShadeKit.Core/Workflow/WorkflowDefinition.cs`) already uses the names
    `shade-kit-research`, `shade-kit-refine`, `shade-kit-diagnose-bug`, `shade-kit-spec`, `shade-kit-plan`,
    `shade-kit-implement`, and `shade-kit-done`, so freezing these names changes no code.
- **Agents** (`docs/agent-capabilities.md`, checked 2026-12-06): Claude Code and GitHub Copilot CLI call a skill
  `/<name>`, OpenAI Codex CLI `$<name>`. For a skill that sets `name` in its frontmatter, Claude Code also accepts the
  bare `/<name>` when the skill comes from a plugin, unless another command uses that name
  (https://code.claude.com/docs/en/skills, "How a skill gets its command name", checked 2026-12-06). Google
  Antigravity, added on 2026-12-21 by spec `agent-antigravity-support`, calls a skill `/<name>` too.

## 4. Functional Requirements

- **FR-1** The skill names are **Decided**:
  - Step skills: `shade-kit-new`, `shade-kit-research`, `shade-kit-refine`, `shade-kit-diagnose-bug`,
    `shade-kit-spec`, `shade-kit-plan`, `shade-kit-implement`, `shade-kit-done`.
  - Skills outside the workflow steps: `shade-kit-discuss` (not written yet), `shade-kit-status`.
  - Helper skills: `shade-kit-interview`, `shade-kit-review`, `shade-kit-checklist`, `shade-kit-simplify` (added by
    spec `skill-simplify`).

  The directory name of a skill equals `name` in its frontmatter.
- **FR-2** A skill is called by its name: `/<name>` in Claude Code, GitHub Copilot CLI, and Google Antigravity,
  `$<name>` in OpenAI Codex CLI. The agent-specific notes (P8) of every skill name the call form for each of the four
  agents (Google Antigravity: spec `agent-antigravity-support` FR-3).
- **FR-3** Every skill contains the start-check block of §5.1 exactly once, word for word, in its section
  `## Start checks`, enclosed in the two marker comments shown in §5.1 (begin marker `shade-kit:start-check:begin`,
  end marker `shade-kit:start-check:end`). The text between the markers is not edited in one skill alone: a change is
  made in §5.1 and in every copy in the same change.
- **FR-4** A step skill runs the block before any other `shade-kit` call. Its own start checks (current feature,
  profile, phase, completed steps) follow the block.
- **FR-5** A helper skill runs the block only when the human calls it by name. When a step skill loaded it, the step
  skill has already run the check, and the helper skips it. The helper's `## Start checks` section says so outside
  the markers.
- **FR-6** The skill reads the envelope of `shade-kit version --json`:
  - `ok` is `true` and `data.contract` is `1`: the check passes. The skill does not report the CLI version.
  - `data.contract` is greater than `1`: the skills are older than the CLI. The skill stops with the message for this
    case in §5.1, which names `data.version`, `data.contract`, and the expected contract `1`, and asks the human to
    update the skills with `shade-kit update`.
  - `data.contract` is less than `1`: the CLI is older than the skills. The skill stops with the message for this
    case in §5.1 and asks the human to update the CLI.
- **FR-7** The skill also stops when `shade-kit` cannot be started, when the command ends with an exit code other
  than `0`, when it prints no valid JSON envelope or no whole-number `data.contract`, or when `ok` is `false`. It shows
  the human what the command printed (`error.code` and `error.message` when there is an envelope). When the command
  cannot be started, it points the human to "Getting started" in the README of SHADE Kit Core.
- **FR-8** After a stop of FR-6 or FR-7, the skill makes no other `shade-kit` call, writes no artifact, and tells the
  human to call the skill again once the cause is fixed.
- **FR-9** The contract number the block expects equals `CliContract.Current`. When `CliContract.Current` changes,
  the block in §5.1 and every copy change in the same change.
- **FR-10** No skill sets `disable-model-invocation`. P1 ("a step runs only when the human calls its skill") stays a
  rule in the text: the description of a step skill ends with "Use only when the user calls it by name (/<name>).
  Never start it from another skill."
- **FR-11** Tests:
  - A unit test in `tests/CreativeCoders.ShadeKit.Core.UnitTests/Skills/` reads `skills/*/SKILL.md` and this spec
    from the repository (it finds the repository root by `ShadeKitCore.slnx`) and checks FR-2, FR-3, and FR-9, and
    that no skill carries a contract or start-check `TODO`. It runs in CI with all other tests.
  - Scenario tests of a skill are in `tests/skills/<skill-name>/evals.json`, in the `evals.json` schema of the
    skill-creator skill (`skill_name`, `evals[]` with `id`, `prompt`, `expected_output`, `files`, `expectations`).
    Each scenario runs once with the skill and once without it (baseline). Shared fixtures are in
    `tests/skills/_fixtures/`. The scenario tests are run by hand during development, not in CI.
  - In this change, `shade-kit-new` and `shade-kit-checklist` get start-check scenarios; the other skills get theirs
    with their own work packages.

## 5. Design

### 5.1 The start-check block

The block, as it stands in every `SKILL.md` (the text between the two marker comments is compared by the test):

```markdown
<!-- shade-kit:start-check:begin -->
**Contract check.** This skill expects CLI contract `1`. Run `shade-kit version --json` once, before any other
`shade-kit` call, and read the JSON envelope it prints:

- `ok` is `true` and `data.contract` is `1`: the check passes; go on with the rest of this skill.
- `data.contract` is greater than `1`: stop and tell the human: "The installed SHADE Kit skills are older than the
  shade-kit CLI `<data.version>` (CLI contract `<data.contract>`, the skills expect `1`). Update the skills with
  `shade-kit update`, then call this skill again."
- `data.contract` is less than `1`: stop and tell the human: "The shade-kit CLI `<data.version>` is older than the
  installed SHADE Kit skills (CLI contract `<data.contract>`, the skills expect `1`). Update the CLI, then call this
  skill again."
- `shade-kit` cannot be started (command not found): stop and tell the human that the shade-kit CLI is not installed
  or not on the `PATH`; point to "Getting started" in https://github.com/CreativeCodersTeam/shade-kit-core#readme.
- The command ends with an exit code other than `0`, prints no valid JSON envelope or no whole-number
  `data.contract`, or `ok` is `false`: stop and show the human what it printed (`error.code` and `error.message`
  when there is an envelope).

After a stop, make no other `shade-kit` call, write no artifact, and ask the human to call this skill again once the
cause is fixed.
<!-- shade-kit:start-check:end -->
```

### 5.2 Placement

- Step skill: `## Start checks` starts with the block; the skill's own numbered checks follow it after the line
  "Then:".
- Helper skill: `## Start checks` comes after "Input from the caller" and before "Steps". It starts with the sentence
  "Only when the human calls this skill by name. When a step skill loaded it, that skill has already run the contract
  check; skip this section." and is followed by the block.

### 5.3 What a mismatch means for the human

The contract number changes only with a change that breaks skills written for the old number (spec
cli-version-command §7). A higher number from the CLI means the CLI was updated and the skills were not; a lower
number means the installed skills come from a newer CLI than the one that runs. The skills are embedded in the CLI
(spec `cli-skill-install`), so in both cases the fix is to bring the other side to the same release. When the CLI is
newer, `shade-kit update` brings the installed skills to it, and the message names this command. When the CLI is older,
the message names no command, because that depends on how the CLI was installed (dotnet tool or binary).

## 6. Acceptance Criteria

- **AC-1** (FR-1, FR-10) Concept §3.2 marks the skill names and the helper names **Decided**; §9 lists the skill
  names as resolved; no skill sets `disable-model-invocation`.
- **AC-2** (FR-2) The agent-specific notes of every skill name the call form for Claude Code, GitHub Copilot CLI,
  OpenAI Codex CLI, and Google Antigravity.
- **AC-3** (FR-3, FR-4, FR-5) Every `SKILL.md` contains the block of §5.1 exactly once, word for word, in
  `## Start checks`; no skill contains `TODO: expected contract version`, `TODO: shared start-check block`, or
  `TODO: contract version this skill expects`.
- **AC-4** (FR-6, FR-7, FR-8) Called with a CLI that reports contract `2`, contract `0`, or that cannot be started,
  `shade-kit-new` and `shade-kit-checklist` (called by name) stop with the matching message and make no other
  `shade-kit` call; with contract `1` they go on with their own checks.
- **AC-5** (FR-5) `shade-kit-checklist`, loaded by a step skill, does not call `shade-kit version`.
- **AC-6** (FR-9) The contract number in the block equals `CliContract.Current`.
- **AC-7** (FR-11) The unit test of FR-11 exists and passes; `tests/skills/shade-kit-new/evals.json` and
  `tests/skills/shade-kit-checklist/evals.json` exist.

## 7. Decisions

From the implementation run of 2026-12-06 (`docs/implementation/skill-start-check.md`):

| ID | Decision | Rejected alternatives |
|---|---|---|
| D-3 | Helpers check only when the human calls them by name. | Always (one more CLI call per helper load, also in every review round); never (a direct call would run unchecked). |
| D-5 | The block's text is defined here and copied into every skill between marker comments. | Text in concept §8 (longer concept); a file `skills/_shared/` (installed skills cannot read it, and a plugin loader may take it for a skill). |
| D-6 | No `disable-model-invocation`, no `agents/openai.yaml`. | Flag on step skills plus Codex YAML; flag only. |
| D-7 | The block holds only the contract check. | Contract check plus feature resolution (does not fit `shade-kit-new` and the helpers, so two variants). |
| D-8 | Names `shade-kit-*`, called by name; nothing plugin-specific. | Plugin name `shade-kit` or `sk` with `/<plugin>:<skill>`; short names `new`, `research`, … (collide without a namespace in Copilot CLI and Codex CLI). |
| D-10 | The mismatch message depends on the direction and names the CLI version. | One generic message, with or without the version. |
| AG | Google Antigravity is the fourth agent; its call form is `/<name>`, and its bullet in every skill is checked like the others (spec `agent-antigravity-support`, 2026-12-21). The name-based call form fits it without a change to the skill names. | A plugin-qualified call form `/<plugin>:<skill>` for Google Antigravity; no Google Antigravity bullet in the skeleton skills. |
| SI | The message for a newer CLI names `shade-kit update` (spec `cli-skill-install` D-5, 2026-12-22). | Name no command: the reason, no such command, is gone. |

## 8. Open Points

- Whether `disable-model-invocation` (or its Copilot CLI and Codex CLI equivalents) should enforce P1 later. Google
  Antigravity documents no such switch per skill (spec `agent-antigravity-support` §8). Today P1 is a text rule only
  (FR-10).
