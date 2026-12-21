# Agents — Google Antigravity as the fourth supported agent

## 1. Summary

SHADE Kit Core supports Google Antigravity next to Claude Code, GitHub Copilot CLI, and OpenAI Codex CLI. The skills
keep one source for all four agents (P8). Every skill gets a `Google Antigravity` bullet in its agent-specific notes,
`install` gets the agent value `antigravity`, and the documents that list the supported agents name four. The facts
about Google Antigravity are in `docs/agent-capabilities.md`. This spec decides what SHADE Kit does with them, and it
amends the agent-specific requirements of the existing specs (§4.6).

## 2. Goals / Non-Goals

**Goals**

- A human can call every SHADE Kit skill in Google Antigravity by its name and gets the same workflow as on the other
  three agents.
- The agent-specific notes (P8) of every skill name the call form, and in finished skills the question tool and
  subagent tool of Google Antigravity.
- The documents and specs that name the supported agents name all four, and the facts behind the Google Antigravity
  notes have sources.

**Non-Goals**

- No change to the CLI: `init` writes no `GEMINI.md` (decision D-16), and `install` is still planned (work package
  C3).
- No agent-specific files in the repository (P8): no `.agents/`, no `.antigravity-plugin/`, no custom subagent
  definition.
- Gemini CLI is not a supported agent (decision D-4).
- No new scenario tests and no run on Google Antigravity (decision D-15); the walk-through is an open point (§8).
- The implementation reports in `docs/implementation/` stay as they are (decision D-5); they record the state of their
  own date.
- No `TODO` of a skeleton skill is resolved.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): P8 named three agents; §3.1 listed `install [--agent
  claude|copilot|codex]`; §8 decided that the first `install` supports all three agents and said that all three can
  pin a marketplace to a git tag.
- **Agent facts** (`docs/agent-capabilities.md`, Google Antigravity column, checked 2026-12-21; FACT, each read on the
  cited official page, except the two points marked "derived"):
  - Google Antigravity has an App, a CLI (`agy`), and a standalone IDE; App and CLI share one agent harness. The
    Antigravity CLI replaces Gemini CLI, which since 2026-06-18 no longer serves Google AI Pro, Ultra, and free users.
  - Skills follow the Agent Skills standard (`SKILL.md`, `description` required, `name` defaulting to the folder
    name). Workspace skills are in `.agents/skills/`, user skills in `~/.gemini/config/skills/` and
    `~/.agents/skills/`; the standalone IDE reads only `.agents/skills/` and `~/.gemini/config/skills/`. `.claude/`
    is not among the documented locations (derived).
  - The human calls a skill `/<name>`. For a plugin skill the docs conflict: one page says `/<skill>` without a
    plugin prefix; another names plugin skills `<plugin>:<skill>`, and a walkthrough calls `/<plugin>:<skill>`.
  - The agent has the question tool `ask_question` (multiple choice, own answer through "Other") and the subagent tool
    `invoke_subagent`; a subagent starts "with a clean slate", without the parent's conversation.
  - `AGENTS.md` and `GEMINI.md` are always active. `CLAUDE.md` is not among the documented rule files, and the
    migration page says to rename it to `AGENTS.md` (derived: it is not read).
  - No review skill, review agent type, or review command is documented.
  - Plugins are installed with `agy plugin install <name>|<GitHub URL>|<local path>` and listed with
    `agy plugin list --json`; a ref or tag on the install is not documented.
- **Code base (FACT, verified 2026-12-21):**
  - Every skill sets `name` and `description` in its frontmatter (`skills/*/SKILL.md`), so the open question whether
    Google Antigravity requires `name` does not matter.
  - `SkillStartCheckTests.AgentNotes_EverySkill_NameCallFormForEachAgent` checks the call form in the bullets
    `- **Claude Code:**`, `- **GitHub Copilot CLI:**`, and `- **OpenAI Codex CLI:**` of every skill.
  - `init` writes the managed section into `AGENTS.md` (spec `cli-init-command` FR-12); no template and no code names an
    agent.

## 4. Functional Requirements

### 4.1 Supported agents

- **FR-1** Google Antigravity is a supported agent, with all its surfaces: the Antigravity App, the Antigravity CLI
  (`agy`), and the standalone Antigravity IDE. Documents name it "Google Antigravity". P8 covers four agents with one
  skill source.
- **FR-2** Gemini CLI is not a supported agent. `docs/agent-capabilities.md` says why in one place.

### 4.2 Skills

- **FR-3** A skill is called `/<name>` in Google Antigravity. The agent-specific notes (P8) of every skill have one
  bullet that starts with `- **Google Antigravity:**` and names the call form `/<skill-name>`. This amends spec
  `skill-start-check` FR-2.
- **FR-4** In a finished skill, the Google Antigravity bullet names the same kinds of mechanism as the GitHub Copilot
  CLI bullet of that skill, with the Google Antigravity tool:
  - question: `ask_question`; where it is not available (for example in headless mode, `agy -p`), ask in plain text;
  - subagent: the `invoke_subagent` tool; because the subagent starts with a clean context, every rule it needs goes
    into its prompt;
  - helper loading: load the helper by its name; the existing fallback of the skill (read the helper's `SKILL.md` next
    to this skill's folder) covers an agent that cannot.
- **FR-5** In a skeleton skill, the Google Antigravity bullet names the call form and the same `TODO` as the GitHub
  Copilot CLI and OpenAI Codex CLI bullets of that skill.
- **FR-6** Chain step 3 of `shade-kit-review` (the agent's own review skill) is none in Google Antigravity: the
  subagent goes on with chain step 4 and reviews along the template rubric. This amends spec `skill-review` D-2.
- **FR-7** The general sentences after the bullets stay as they are; their call form `/<skill>` already covers Google
  Antigravity.

### 4.3 CLI

- **FR-8** `init` stays as it is. Google Antigravity reads the managed section in `AGENTS.md`; `init` writes no
  `GEMINI.md`.
- **FR-9** The planned command is `install [--agent claude|copilot|codex|antigravity]`. The first version of `install`
  supports Google Antigravity (concept §8). Its commands are in `docs/agent-capabilities.md` §2.3. How `install`
  pins the Google Antigravity skills to the release tag is open (§8) and is decided in work packages C2/C3.

### 4.4 Documentation

- **FR-10** README.md, CLAUDE.md, the concept (P8, §3.1, §3.2, §8, §9), and `docs/work-packages.md` (A0, C2, C3) name
  Google Antigravity wherever they list the supported agents or their call forms.
- **FR-11** `docs/agent-capabilities.md` has a Google Antigravity column in the capability table (§1), the P8 table
  (§2.1), and the `install` table (§2.3), with the date checked, the versions, and the sources [AG-…]. A cell without
  a source says "not documented".

### 4.5 Tests

- **FR-12** `SkillStartCheckTests.AgentNotes_EverySkill_NameCallFormForEachAgent` also checks that the
  `- **Google Antigravity:**` line of every skill contains `/<skill-name>`. The test keeps its trait
  `skill-start-check:FR-2` and also carries `agent-antigravity-support:FR-3`.

### 4.6 Amended specs

- **FR-13** The agent-specific requirements and open points of these specs name Google Antigravity, and each spec's
  decisions table refers to this spec: `skill-start-check`, `skill-interview`, `skill-review`, `skill-refine`,
  `skill-create-spec`, `skill-research`, `skill-new`, `skill-status`, `skill-checklist`, `checklist-copy`, and (context
  only) `cli-init-command`.

## 5. Design

### 5.1 The Google Antigravity bullets

The bullet of each skill, word for word as it goes into `## Agent-specific notes (P8)` after the OpenAI Codex CLI
bullet:

| Skill | Bullet |
|---|---|
| `shade-kit-new` | ``- **Google Antigravity:** call form `/shade-kit-new`. Question: `ask_question`; where it is not available, ask in plain text.`` |
| `shade-kit-research` | ``- **Google Antigravity:** call form `/shade-kit-research`. Subagents: the `invoke_subagent` tool, one subagent per focus, both in one call so that they run in parallel. A subagent starts with a clean context, so put every rule of step 4 into its prompt.`` |
| `shade-kit-refine` | ``- **Google Antigravity:** call form `/shade-kit-refine`. Load `shade-kit-interview` by its name; its questions go through `ask_question`. Run the interview yourself, not in an `invoke_subagent` subagent.`` |
| `shade-kit-spec` | ``- **Google Antigravity:** call form `/shade-kit-spec`. Self-check: one subagent through the `invoke_subagent` tool. It starts with a clean context, so put every rule of step 5 into its prompt.`` |
| `shade-kit-status` | ``- **Google Antigravity:** call form `/shade-kit-status`; write the next skills as `/<skill>`.`` |
| `shade-kit-interview` | ``- **Google Antigravity:** call form `/shade-kit-interview`. Ask with `ask_question`, one question per call; "Other" is the free answer. Where the tool is not available (for example in headless mode, `agy -p`), use the plain-text form.`` |
| `shade-kit-checklist` | ``- **Google Antigravity:** call form `/shade-kit-checklist`. Subagent: the `invoke_subagent` tool; it starts with a clean context, so put every rule of step 2 into its prompt. Question: `ask_question`; where it is not available, ask in plain text.`` |
| `shade-kit-review` | ``- **Google Antigravity:** call form `/shade-kit-review`. Subagent: the `invoke_subagent` tool; it starts with a clean context, so put the review rules and the report format of step 6 into its prompt. Question: `ask_question`; where it is not available, ask in plain text. Chain step 3: there is no review skill; go on with step 4.`` |
| `shade-kit-diagnose-bug` | ``- **Google Antigravity:** call form `/shade-kit-diagnose-bug`; TODO question tool.`` |
| `shade-kit-plan` | ``- **Google Antigravity:** call form `/shade-kit-plan`; TODO question tool.`` |
| `shade-kit-implement` | ``- **Google Antigravity:** call form `/shade-kit-implement`; TODO subagent support and question tool.`` |
| `shade-kit-done` | ``- **Google Antigravity:** call form `/shade-kit-done`; TODO question tool.`` |

A bullet longer than 120 characters wraps like the other bullets of the skill. `shade-kit-review` also names Google
Antigravity in chain step 3 of its steps ("Google Antigravity has none").

### 5.2 Why no change to `init`

Google Antigravity reads `AGENTS.md` and `GEMINI.md` and keeps them always active. The managed section already is in
`AGENTS.md`, so it reaches Google Antigravity. A `GEMINI.md` with an `@AGENTS.md` import, as `init` writes for
`CLAUDE.md`, would load nothing new, and whether Google Antigravity resolves such an import is not documented.

## 6. Acceptance Criteria

- **AC-1** (FR-1, FR-10) README.md, CLAUDE.md, concept P8, §3.2, and §8, and `docs/work-packages.md` name Google
  Antigravity as a supported agent; none of them says "three agents" for the supported agents.
- **AC-2** (FR-2, FR-11) `docs/agent-capabilities.md` has a Google Antigravity column in §1, §2.1, and §2.3; every
  cell has a source in [AG-…] or [GDB-…] or says "not documented"; every source used is listed in §4; the Gemini CLI
  note is there.
- **AC-3** (FR-3, FR-12) Every skill has exactly one `- **Google Antigravity:**` line with `/<skill-name>`; the unit
  test of FR-12 checks it and passes.
- **AC-4** (FR-4, FR-5, FR-7) The bullets equal §5.1: where the GitHub Copilot CLI bullet of a finished skill names
  `ask_user` or the `task` tool, the Google Antigravity bullet names `ask_question` or `invoke_subagent`; skeleton
  bullets keep their `TODO`.
- **AC-5** (FR-6) `shade-kit-review` names Google Antigravity in chain step 3 and in its bullet as "no review skill,
  step 4"; spec `skill-review` D-2 says the same.
- **AC-6** (FR-8, FR-9) No file under `src/` changes; concept §3.1 and work package C3 name
  `--agent claude|copilot|codex|antigravity`; concept §8 and §9 record the tag pin for Google Antigravity as open.
- **AC-7** (FR-13) Each spec of FR-13 names Google Antigravity in its agent-specific requirements or open points and
  refers to this spec in its decisions table.

## 7. Decisions

From the implementation run of 2026-12-21 (`docs/implementation/agent-antigravity-support.md`). D-1, D-17, and D-19
concern the run, not the product, and are left out.

| ID | Decision | Rejected alternatives |
|---|---|---|
| D-2 | All surfaces of Google Antigravity are supported: App, CLI, standalone IDE. | App and CLI only (same harness, same skill locations); CLI only, like the other three agents. |
| D-3 | The first `install` supports Google Antigravity; the tag pin is an open point for C2/C3. | A later, separate work package; skills only, installed by hand. |
| D-4 | Gemini CLI is named as not supported, in `docs/agent-capabilities.md`. | Not mentioned; supported as a fifth agent. |
| D-5 | The implementation reports stay unchanged. | A note in every affected report. |
| D-6 | Docs, specs, all skills, and the unit test change together. | Docs and specs only, skills later (spec and skills would disagree); docs only. |
| D-7 | This spec plus in-place changes to the existing specs, which refer to it. | In-place changes only; this spec only. |
| D-8 | Google Antigravity is a fourth column in `docs/agent-capabilities.md`, the one source of agent facts. | A separate section; a separate file. |
| D-9 | The agent is called "Google Antigravity"; the bullet is `- **Google Antigravity:**`. | "Antigravity" (no vendor); "Google Antigravity CLI" (contradicts D-2). |
| D-10 | The `install` value is `antigravity`. | `agy` (a binary name, unlike the other values). |
| D-11 | Spec name `agent-antigravity-support`. | `agent-antigravity`; `skill-agent-antigravity`. |
| D-12 | Finished skills get a full bullet like GitHub Copilot CLI (call form, question tool, subagent, helper loading); skeletons get the call form and their `TODO`. | Call form only; call form and question tool only. |
| D-13 | `docs/agent-capabilities.md` §2.3 and C3 name the documented `agy` commands and mark the tag pin "not documented". | Decide now that `install` fetches the tag and installs from a local path. |
| D-14 | Chain step 3 of `shade-kit-review` is none in Google Antigravity. | `/teamwork` (paid plans only, report file not documented); a custom `code-reviewer` subagent shipped by the kit (agent-specific file). |
| D-15 | Only the existing call-form test is extended. | An extra test for the bullet content; scenario runs on Google Antigravity. |
| D-16 | `init` stays as it is; `AGENTS.md` is enough. | `init` also writes `GEMINI.md`. |

## 8. Open Points

- Installing the skills at the release tag in Google Antigravity: `agy plugin install` documents no ref. C2/C3 decide
  the path, for example fetching the tag and running `agy plugin install <local path>`.
- The call form of a plugin skill: one page says `/<skill>` without a plugin prefix; another names plugin skills
  `<plugin>:<skill>`, and a walkthrough calls `/<plugin>:<skill>`. It matters only if the skills are installed as a
  plugin (C2); the skills themselves name `/<skill-name>` only.
- Whether a subagent started with `invoke_subagent` gets `AGENTS.md` and the rules: not documented. The bullets put
  every rule into the prompt, so the skills do not depend on it.
- How one skill loads another in Google Antigravity: not documented, as on the other three agents.
- No skill has run on Google Antigravity. Every finished skill, and in particular helper loading, the parallel
  research subagents, and the review chain, needs a walk-through on Google Antigravity.
- Which shell the Google Antigravity agent runs commands in on Windows (spec `skill-new` FR-10): not documented.
- A per-skill switch that keeps a skill away from the model: not documented in Google Antigravity. It matters only if
  P1 is enforced by a flag later (spec `skill-start-check` §8).
