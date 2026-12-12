# Skill authoring requirements and best practices (Agent Skills spec, Claude Code, GitHub Copilot CLI, OpenAI Codex CLI), applied to a code-review helper skill

Research date: 2026-12-12. All pages were fetched on that date. Most pages carry no publication or update date; where one exists it is noted. Labels: **MUST** = normative/hard constraint stated by the source (spec "must", or a validator/loader rejects it); **SHOULD/REC** = recommendation.

## 1. What the open Agent Skills specification (agentskills.io) requires

### Takeaway
The spec has only a few hard rules. A skill is a directory with a `SKILL.md` that starts with YAML frontmatter. `name` (1–64 chars, `[a-z0-9-]`, no leading, trailing or double hyphen, equal to the directory name) and `description` (1–1024 chars) are required. `license`, `compatibility` (≤500 chars), `metadata` (string→string map) and `allowed-tools` (experimental) are optional. Everything else is a recommendation: `scripts/`, `references/`, `assets/`, progressive disclosure, SKILL.md under 500 lines / under 5,000 tokens, file references one level deep.

### Cited Findings
**Hard requirements (MUST)**
- A skill is a directory that contains at least a `SKILL.md` file. "The `SKILL.md` file must contain YAML frontmatter followed by Markdown content." — [agentskills.io Specification](https://agentskills.io/specification)
- `name` (required): "Must be 1-64 characters"; "May only contain unicode lowercase alphanumeric characters (`a-z`, `0-9`) and hyphens (`-`)"; "Must not start or end with a hyphen"; "Must not contain consecutive hyphens (`--`)"; "Must match the parent directory name". — [Specification](https://agentskills.io/specification)
- `description` (required): "Must be 1-1024 characters"; it "Should describe both what the skill does and when to use it" and "Should include specific keywords that help agents identify relevant tasks". — [Specification](https://agentskills.io/specification)
- `license` (optional): a license name or a reference to a bundled license file; keeping it short is recommended. — [Specification](https://agentskills.io/specification)
- `compatibility` (optional): "Must be 1-500 characters if provided". Include it only for specific environment requirements (intended product, system packages, network). "Most skills do not need the `compatibility` field." — [Specification](https://agentskills.io/specification)
- `metadata` (optional): "A map from string keys to string values". Clients can store properties the spec does not define. Recommended: "making your key names reasonably unique". — [Specification](https://agentskills.io/specification)
- `allowed-tools` (optional): "A space-separated string of tools that are pre-approved to run". "Experimental. Support for this field may vary between agent implementations". Example: `allowed-tools: Bash(git:*) Bash(jq:*) Read`. — [Specification](https://agentskills.io/specification)
- Body: "There are no format restrictions." — [Specification](https://agentskills.io/specification)
- Validation: `skills-ref validate ./my-skill` "checks that your `SKILL.md` frontmatter is valid and follows all naming conventions." — [Specification](https://agentskills.io/specification)

**Recommendations (SHOULD) in the spec**
- Body sections recommended: "Step-by-step instructions", "Examples of inputs and outputs", "Common edge cases". — [Specification](https://agentskills.io/specification)
- Optional directories are "recommendations for organizing common types of content": `scripts/` (self-contained or documented dependencies, helpful error messages, handle edge cases), `references/` (e.g. `REFERENCE.md`, `FORMS.md`, domain files; "Keep individual reference files focused"), `assets/` (templates, images, data files). — [Specification](https://agentskills.io/specification)
- Progressive disclosure, three tiers: Metadata "~100 tokens" loaded at startup for all skills; Instructions "< 5000 tokens recommended", loaded on activation; Resources "as needed". "Keep your main `SKILL.md` under 500 lines." — [Specification](https://agentskills.io/specification)
- File references: "use relative paths from the skill root". "Keep file references one level deep from `SKILL.md`. Avoid deeply nested reference chains." — [Specification](https://agentskills.io/specification)
- The client guide puts the catalog cost at "~50-100 tokens per skill" and the instructions at "<5000 tokens (recommended)". — [agentskills.io: Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)

**How conforming clients treat skills (shows what is portable)**
- The spec "does not mandate where skill directories live (it only defines what goes inside them)". `.agents/skills/` (project and user) "have emerged as a widely-adopted convention for cross-client skill sharing"; some clients also scan `.claude/skills/`. — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Lenient validation is recommended to clients: a name that does not match the directory → "warn, load anyway"; a name over 64 chars → "warn, load anyway"; a missing or empty description → skip the skill; YAML that cannot be parsed → skip. Unquoted values with colons (`description: Use this skill when: …`) are "technically invalid YAML", and some clients try a fallback. — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Name collisions: "project-level skills override user-level skills" (universal convention). — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- The catalog holds `name`, `description` and optionally `location`. Activation happens either by a file read of `SKILL.md` or through a dedicated tool. User activation uses "`/skill-name` or `$skill-name`". The model may get the full file with frontmatter or the body only; "Among existing implementations with dedicated activation tools, most take this approach" (strip the frontmatter). — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Filtering: a skill "opted out of model-driven activation (e.g., via a `disable-model-invocation` flag)" should be hidden from the catalog entirely. — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Subagent delegation, where a skill runs in a separate subagent session, "is an advanced pattern only supported by some clients." — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Clients are advised to protect skill content from context compaction, but this is a client-side recommendation and not guaranteed. — [Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)
- Anthropic published Agent Skills as an open standard on December 18, 2025 (update note on the Oct 16, 2025 engineering post). — [Anthropic Engineering: Equipping agents for the real world with Agent Skills](https://www.anthropic.com/engineering/equipping-agents-for-the-real-world-with-agent-skills)

### Inferences
- `shade-kit-review` already meets the naming MUSTs if the directory is `skills/shade-kit-review/` and `name: shade-kit-review` (lowercase, single hyphens, ≤64 chars).
- The spec gives no fixed section layout, so the project's own section order (Used by / Input from the caller / Start checks / Steps / Output to the caller) is allowed.
- Clients may hand the model the body without the frontmatter. Information the model needs at run time (for example the call form) belongs in the body and not only in frontmatter fields.
- Colons in the `description` are a real portability risk: quote the value or use a YAML block scalar (`>`).

### Gaps
- The spec page shows no version number or date. I found no changelog for it.
- I did not run `skills-ref`, so its exact checks (for example, whether it enforces the 500-line recommendation) are unverified.

## 2. Anthropic authoring best practices (platform.claude.com) and the Anthropic engineering post

### Takeaway
Anthropic's guidance: assume the model is already smart and add only what it lacks. Match the degree of freedom to how fragile the task is. Write the description in the third person, stating what the skill does and when to use it. Keep the SKILL.md body under 500 lines, with references one level deep and a table of contents in long references. Use workflows, copyable checklists and feedback loops. Avoid time-sensitive information and inconsistent terms. Build evaluations before writing extensive content. Anthropic-product constraints go beyond the open spec: no XML tags in name or description, and no reserved words "anthropic" or "claude" in `name`.

### Cited Findings
**Anthropic-specific hard constraints (beyond the open spec)**
- `name`: max 64 chars, lowercase letters/numbers/hyphens, "Cannot contain XML tags", "Cannot contain reserved words: `anthropic`, `claude`". `description`: non-empty, max 1,024 chars, "Cannot contain XML tags". — [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Conciseness**
- "The context window is a public good." "Default assumption: Claude is already very smart". "Only add context Claude doesn't already have." Ask: "Does this paragraph justify its token cost?" — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- The agentskills.io version: ask "Would the agent get this wrong without this instruction?" If not, cut it. "Overly comprehensive skills can hurt more than they help". "Concise, stepwise guidance with a working example tends to outperform exhaustive documentation." — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)

**Degrees of freedom**
- High freedom (text instructions) "when multiple approaches are valid, decisions depend on context". Medium (pseudocode/parameterized scripts). Low (exact scripts) when "operations are fragile", "consistency is critical", "a specific sequence must be followed". Analogy: "narrow bridge with cliffs" versus "open field". Anthropic's example of an open field is code review: "code reviews where context determines the best approach". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- "Most skills have a mix. Calibrate each part independently." "Provide defaults, not menus." — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)

**Testing across models**
- "Test your Skill with all the models you plan to use it with": Haiku (enough guidance?), Sonnet (clear and efficient?), Opus (avoids over-explaining?). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Naming**
- Consider the gerund form (`processing-pdfs`). Noun phrases or action-oriented names are acceptable. Avoid vague names (`helper`, `utils`), overly generic names, reserved words, and "Inconsistent patterns within your skill collection". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Descriptions**
- "Always write in third person. The description is injected into the system prompt, and inconsistent point-of-view can cause discovery problems." Good: "Processes Excel files and generates reports"; avoid "I can help you…" and "You can use this…". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Include what the skill does and specific triggers. Claude picks "from potentially 100+ available Skills". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Conflicting phrasing guidance: agentskills.io recommends "imperative phrasing… 'Use this skill when...' rather than 'This skill does...'" and "Err on the side of being pushy". — [agentskills.io: Optimizing descriptions](https://agentskills.io/skill-creation/optimizing-descriptions.md). skill-creator also says to make descriptions "a little bit 'pushy'" because Claude tends to undertrigger. — [anthropics/skills skill-creator SKILL.md](https://raw.githubusercontent.com/anthropics/skills/main/skills/skill-creator/SKILL.md). The two are compatible: a third-person "what" sentence followed by a "Use when…" clause (the pattern in Anthropic's own examples).

**Progressive disclosure and structure**
- "Keep the `SKILL.md` body under 500 lines for optimal performance." — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- "Keep references one level deep from `SKILL.md`". Nested references may be only partly read (Claude "might use commands such as `head -100`"). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- "For reference files longer than 100 lines, include a table of contents at the top." — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices). skill-creator uses a threshold of 300 lines for a TOC. — [skill-creator SKILL.md](https://raw.githubusercontent.com/anthropics/skills/main/skills/skill-creator/SKILL.md) (the two numbers conflict; 100 is the stricter one)
- Say when to load each file: "'Read `references/api-errors.md` if the API returns a non-200 status code' is more useful than a generic 'see references/ for details.'" — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)
- Name files descriptively; always use forward slashes, never Windows paths. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Workflows, checklists, feedback loops**
- "Break complex operations into clear, sequential steps." For complex workflows, "provide a checklist that Claude can copy into its response and check off as it progresses." "Clear steps prevent Claude from skipping critical validation." — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Feedback loop: "Run validator → fix errors → repeat… greatly improves output quality." A reference document can serve as the validator (for example STYLE_GUIDE.md). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Plan-validate-execute for batch or destructive operations; make validators verbose with specific errors. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Conditional workflow pattern: "Creating new content? → Follow 'Creation workflow'". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Content rules**
- Avoid time-sensitive information ("before August 2025, use the old API"); put legacy material in an "Old patterns" `<details>` section. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- "Choose one term and use it throughout the Skill" (bad: mixing "API endpoint", "URL", "API route", "path"). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Template pattern: strict ("ALWAYS use this exact template structure") or flexible ("sensible default format, but use your best judgment"). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Examples pattern: input/output pairs "convey the desired style and level of detail… more clearly than descriptions alone." — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Gotchas sections are "The highest-value content in many skills": "concrete corrections to mistakes the agent will make without being told otherwise". Keep them in SKILL.md. — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)
- "Favor procedures over declarations": teach how to approach a class of problems, not the answer to one instance. — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)
- Explain the why: "Reasoning-based instructions ('Do X because Y tends to cause Z') work better than rigid directives ('ALWAYS do X, NEVER do Y')." — [agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills). skill-creator calls ALL-CAPS ALWAYS/NEVER a "yellow flag". — [skill-creator SKILL.md](https://raw.githubusercontent.com/anthropics/skills/main/skills/skill-creator/SKILL.md). Counterpoint: platform best practices say Claude A "might recommend… using stronger language such as 'MUST filter' instead of 'always filter'" when a rule is missed. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- MCP tools must use fully qualified names (`ServerName:tool_name`). Do not assume packages are installed. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Anti-patterns**: Windows paths; "offering too many options"; deeply nested references; vague descriptions ("Helps with documents"); voodoo constants in scripts; scripts that "defer to Claude" instead of handling errors. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Anthropic's checklist** (summary): description specific, with what and when; body <500 lines; details in separate files; no time-sensitive info; consistent terminology; concrete examples; references one level deep; clear workflow steps; validation steps and feedback loops for critical tasks; "At least three evaluations created"; "Tested with Haiku, Sonnet, and Opus"; tested with real scenarios. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

**Engineering post (Oct 16, 2025; open-standard note Dec 18, 2025)**
- Recommendations: "Start with evaluation" (find capability gaps on representative tasks, then build incrementally); "Structure for scale" (split files, keep contexts that are rarely combined on separate paths, make clear whether a script is to be executed or read); "Think from Claude's perspective" ("Pay special attention to the name and description"); "Iterate with Claude" (capture successful approaches and common mistakes). Security: "installing skills only from trusted sources"; audit bundled files. — [Anthropic Engineering](https://www.anthropic.com/engineering/equipping-agents-for-the-real-world-with-agent-skills)

### Inferences
- For a review skill, Anthropic files code review under "high freedom". Hard gates (where output goes, who may move the phase, the structured result format) still need low freedom. Calibrate per section.
- Because a review skill is loaded by other skills, the instructions with the highest value are gotchas specific to the project (what counts as a finding, false-positive categories, scope = changed code only). Generic review heuristics add little, because the model already knows them.

### Gaps
- The platform best-practices page shows no last-updated date.
- The platform guide notes "There is not currently a built-in way to run these evaluations." Since then, `claude plugin eval` has appeared (see §4). The platform page may not reflect that.

## 3. Claude Code specifics; skills vs. slash commands vs. subagents; Copilot CLI and Codex CLI consumption; the portable field set

### Takeaway
Claude Code merged custom slash commands into skills. It extends the open standard with many optional frontmatter fields (`disable-model-invocation`, `user-invocable`, `allowed-tools`, `context: fork`, `agent`, `model`, `effort`, `paths`, `hooks`, …) and silently ignores fields it does not recognize. claude.ai and the Skills API reject any field outside the six spec fields. Copilot CLI documents only `name`, `description`, `license` and `allowed-tools`. Codex requires `name` and `description` and keeps UI and invocation policy in a separate `agents/openai.yaml`. Fields that are portable in practice: `name` and `description`, plus `license`/`metadata` as harmless spec fields. `allowed-tools` is not portable, because each agent uses different tool names.

### Cited Findings
**Claude Code (code.claude.com/docs/en/skills)**
- Locations: Enterprise (managed settings), Personal `~/.claude/skills/<name>/SKILL.md`, Project `.claude/skills/<name>/SKILL.md`, Nested `<subdir>/.claude/skills/`, `--add-dir`, Plugin `<plugin>/skills/<name>/SKILL.md` (invoked as `/plugin-name:skill-name`). "Enterprise over personal, and personal over project." When a skill and a `.claude/commands/` file share a name, the skill runs. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- `.agents/skills` does not appear in Claude Code's documented location table. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Commands vs. skills: "Custom commands have been merged into skills. Your existing `.claude/commands/` files keep working." A skill adds supporting files and can be model-invoked. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Frontmatter: "All fields are optional, though `description` is recommended." `name` defaults to the directory name. `description` plus `when_to_use` are "truncated at 1,536 characters in the skill listing" ("Put the key use case first"). Further fields: `argument-hint`, `arguments`, `disable-model-invocation` (default false; `true` "blocks automatic loading and preloading into subagents"), `user-invocable` (default true; `false` hides the skill from the `/` menu), `allowed-tools` (no permission prompts while the skill is active), `disallowed-tools`, `model`, `effort`, `context: fork` (runs in a forked subagent), `agent` (subagent type, default `general-purpose`), `background` (default `true` with fork), `hooks`, `paths` (glob activation), `shell`. `metadata`, `license`, `compatibility`: "Claude Code accepts but doesn't act on them". — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Invocation matrix: default = user and Claude can invoke; `disable-model-invocation: true` = user only; `user-invocable: false` = Claude only. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- `context: fork`: "The subagent doesn't see your conversation history, so the skill's instructions have to stand on their own." A subagent's `skills` field preloads skills; `disable-model-invocation: true` blocks that. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Substitutions `$ARGUMENTS`, `$N`, `${CLAUDE_SKILL_DIR}`, etc., and dynamic context `` !`cmd` `` ("A failed command aborts the entire skill invocation"). These are Claude Code extensions. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Portability: "Claude Code follows the open Agent Skills standard… and extends it". Outside Claude Code (claude.ai uploads, Skills API) "only `name`, `description`, `license`, `compatibility`, `metadata`, and `allowed-tools` are allowed. Other keys cause a hard error". In Claude Code, "Unrecognized field names are ignored without reporting an error." If the YAML is malformed, "the skill still loads with no fields set". Frontmatter is read only if `---` is on the first line. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Lifecycle: invoked skill content "stays in context across turns". Claude Code "doesn't re-read the file". After compaction it keeps "the first 5,000 tokens of each" re-attached skill, within "a combined budget of 25,000 tokens", so "put the most important instructions near the top of `SKILL.md`". — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- When Claude stops following a skill: move rules that must hold every time into a hook; word guidance so it covers the whole task ("Run the tests after every edit"). — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- The listing budget "scales at 1% of the model's context window". When it overflows, descriptions of the least-invoked skills are dropped first. Settings: `skillListingBudgetFraction`, `SLASH_COMMAND_TOOL_CHAR_BUDGET`, `skillListingMaxDescChars`. `<` and `>` in descriptions display as `&lt;`/`&gt;`; use `[branch]` instead. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Triggers too often: make the description more specific or add `disable-model-invocation: true`. Not triggering: check the keywords, check `What skills are available?`, run `claude plugin validate .claude/skills` (v2.1.233+). — [Claude Code: Skills](https://code.claude.com/docs/en/skills)

**GitHub Copilot CLI (docs.github.com, no date shown)**
- Project skills: `.github/skills`, `.claude/skills`, or `.agents/skills`. Personal skills: `~/.copilot/skills` or `~/.agents/skills`. — [GitHub Docs: Adding agent skills for Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills); [GitHub Docs: About agent skills](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- `~/.claude/skills` is not listed as a personal location for Copilot. — [GitHub Docs: Adding agent skills for Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)
- File must be named exactly `SKILL.md`; directory names lowercase with hyphens. Frontmatter: `name` (required; "typically matching the directory name"), `description` (required), `license` (optional), `allowed-tools` (optional, e.g. `shell`; pre-approving `shell`/`bash` removes confirmation, and the docs advise omitting it when in doubt). — [GitHub Docs: Adding agent skills for Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)
- Invocation: automatic ("based on the prompt and the skill's description"; SKILL.md content is injected) or explicit `/skill-name`. `/skills list|get|add|reload|remove`; terminal `copilot skill list|add|remove|disable|enable`. All files in the skill directory are made available on invocation. — [GitHub Docs: Adding agent skills for Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)
- Skills work across the Copilot app, Copilot CLI, the cloud agent, Copilot code review on GitHub.com, and agent mode in VS Code, Visual Studio and JetBrains. GitHub calls the Agent Skills specification "an open standard". — [GitHub Docs: About agent skills](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills)
- Skills vs. custom instructions: instructions for simple guidance that applies to almost every task; skills for detailed instructions loaded only when relevant. — [GitHub Docs: Adding agent skills for Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)

**OpenAI Codex (developers.openai.com/codex/skills → 308 redirect to learn.chatgpt.com/docs/build-skills; no date shown)**
- Locations: repo `$CWD/.agents/skills`, `$CWD/../.agents/skills` (inside a git repo), `$REPO_ROOT/.agents/skills`; user `$HOME/.agents/skills`; admin `/etc/codex/skills`; system (bundled `skill-creator`, `skill-installer`). Symlinked skill folders are followed. — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- The current page does not list `~/.codex/skills`. It lists `$HOME/.agents/skills` as the user location. (The research brief assumed `~/.codex/skills`; unverified for the current version.) — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- `SKILL.md` "Must include `name` and `description`"; no length limits stated. Write the description to say "when the skill should and should not trigger. Front-load the key use case and trigger words." — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- Invocation: explicit via `/skills` or typing `$` in Codex CLI/IDE (`$skill-name`), `@` in ChatGPT; implicit when the task matches the `description`. — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- Context budget: the initial list uses "at most 2% of the context window, or 8,000 characters when the window size is unknown". Descriptions are shortened first, and skills may be omitted. `skills.max_context_tokens` goes up to 10,000. — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- `agents/openai.yaml` (optional): `interface` (`display_name`, `short_description`, `icon_small`, `icon_large`, `brand_color`, `default_prompt`), `policy.allow_implicit_invocation` (default `true`; when `false` "only explicit `$skill` invocation works"), `dependencies.tools` (e.g. MCP servers). — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- Disabling: `[[skills.config]]` with `path` or `name` and `enabled = false` in `~/.codex/config.toml`. Skills with the same `name` are not merged; both can appear. — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- OpenAI best practices: "Keep each skill focused on one job"; "Prefer instructions over scripts unless you need deterministic behavior or external tooling"; "Write imperative steps with explicit inputs and outputs"; "Test prompts against the skill description to confirm the right trigger behavior." — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)

**Portable field set (comparison of the sources above)**

| Field | Spec | Claude Code | Copilot CLI (documented) | Codex |
| - | - | - | - | - |
| `name` | MUST | optional (defaults to dir) | required | required |
| `description` | MUST | recommended | required | required |
| `license` | optional | accepted, no effect | optional | not mentioned |
| `compatibility` | optional | accepted, no effect | not mentioned | not mentioned |
| `metadata` | optional | accepted, no effect | not mentioned | not mentioned |
| `allowed-tools` | experimental | supported (Claude tool names) | supported (e.g. `shell`) | not mentioned |
| `disable-model-invocation`, `user-invocable`, `context`, `agent`, `model`, … | — | Claude Code only | not mentioned | not mentioned (Codex uses `agents/openai.yaml` policy) |

Sources: [Specification](https://agentskills.io/specification), [Claude Code: Skills](https://code.claude.com/docs/en/skills), [GitHub Docs](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills), [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills).

**Overlap of discovery paths**: project `.claude/skills` is read by Claude Code and Copilot; project `.agents/skills` by Copilot and Codex; user `~/.agents/skills` by Copilot and Codex; user `~/.claude/skills` is documented only for Claude Code. No single documented directory covers all three agents. — [Claude Code: Skills](https://code.claude.com/docs/en/skills); [GitHub Docs](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills); [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)

### Inferences
- For one source file in three agents, keep the frontmatter to `name` and `description`. Agent-specific behavior goes into the body (e.g. "Agent-specific notes"), which fits the project's P8 rule. Claude Code-only keys such as `disable-model-invocation` or `context: fork` are ignored silently by Claude Code if mistyped. Outside Claude Code (Skills API/claude.ai) they cause a hard error, so leaving them out improves portability.
- A helper skill that other skills load must stay model-invocable in Claude Code. `disable-model-invocation: true` would stop Claude from loading it through the Skill tool and from preloading it into subagents. The same applies to Codex: `allow_implicit_invocation: false` limits use to explicit `$skill`. Whether one skill telling the agent to "load skill X" counts as explicit is undocumented (see Gaps).
- Claude Code keeps only the first 5,000 tokens of a skill after compaction, and some clients strip frontmatter. Put the review's hard rules (scope, no edits, output contract) near the top of the body.
- The project's call-form rule (`/<name>` in Claude Code and Copilot CLI, `$<name>` in Codex) matches all three docs.
- A description over 1,024 characters breaks the spec MUST. Claude Code's 1,536-character listing cap and Codex's shortening under budget mean the key use case should come in the first sentence.

### Gaps
- Copilot CLI docs do not say whether unknown frontmatter keys (e.g. `metadata`, `compatibility`) are ignored or rejected, and do not state length limits.
- Codex docs do not state behavior for unknown frontmatter keys or length limits. I did not read the `openai/skills` GitHub repo or an OpenAI blog post on skills (budget).
- No source documents how a skill that instructs the agent to load another skill by name behaves under `allow_implicit_invocation: false` (Codex) or `disable-model-invocation: true` (Claude Code).
- Whether `context: fork`-style subagent execution has an equivalent in Copilot CLI or Codex is not documented on the fetched pages.

## 4. How skills should be tested and evaluated

### Takeaway
Everyone converges on evaluation-driven development. First measure the task without the skill (baseline). Then write the minimum skill and compare with-skill against without-skill (or against the old version) on realistic prompts with objective assertions, LLM or script grading, human review, and iteration. Trigger accuracy is tested separately with about 20 should- and should-not-trigger queries (near-misses), 3 runs each, a 60/40 train/validation split, and up to 5 iterations. Tooling: Anthropic's skill-creator (`evals/evals.json`, `grading.json`, `benchmark.json`, blind A/B, description tuning) and, for plugins, `claude plugin eval` (v2.1.269+). OpenAI and GitHub give only minimal testing guidance.

### Cited Findings
- Evaluation-driven development: "Create evaluations BEFORE writing extensive documentation." Steps: identify gaps without the skill → "Build three scenarios" → establish the baseline → "Write minimal instructions" → iterate. The example eval has fields `skills`, `query`, `files`, `expected_behavior`. "There is not currently a built-in way to run these evaluations." — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Claude A / Claude B: one instance writes and refines, a fresh instance with the skill runs real tasks, and you observe navigation (unexpected paths, missed connections, ignored files). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- agentskills.io eval method: test case = prompt + expected_output + optional files in `evals/evals.json` (`skill_name`, `evals[].id/prompt/expected_output/files/assertions`). "Start with 2-3 test cases." Vary phrasing and cover edge cases. Run each case "with the skill" and "without it (or with a previous version)". Workspace `iteration-N/eval-*/with_skill|without_skill/` with `outputs/`, `timing.json` (`total_tokens`, `duration_ms`), `grading.json`. — [agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)
- "Each eval run should start with a clean context"; in Claude Code a subagent per run provides this. — [agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)
- Assertions: add them after the first run. Good ones are verifiable ("The output file is valid JSON") or countable. Weak ones are vague ("The output is good") or brittle (exact phrasing). Grading: "Require concrete evidence for a PASS. Don't give the benefit of the doubt." Review the assertions themselves. Use scripts for mechanical checks. Blind comparison for A/B. — [agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)
- Analysis: remove assertions that always pass in both configurations; investigate those that always fail; study pass-with/fail-without; tighten instructions when stddev is high; read transcripts for outliers. Iterate: generalize from feedback, "Keep the skill lean", "Explain the why", bundle repeated work into `scripts/`. — [agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)
- skill-creator: run with-skill and baseline runs "in the same turn". Grading fields `text`, `passed`, `evidence`. `python -m scripts.aggregate_benchmark` → `benchmark.json`/`.md`. Viewer `eval-viewer/generate_review.py`. `feedback.json`. Description optimization: 20 queries (8–10 / 8–10), `python -m scripts.run_loop --max-iterations 5`, 60% train / 40% held-out, 3 runs per query, choose by held-out score. — [skill-creator SKILL.md](https://raw.githubusercontent.com/anthropics/skills/main/skills/skill-creator/SKILL.md)
- Trigger evals: "Aim for about 20 queries: 8-10 that should trigger and 8-10 that shouldn't." The most valuable negatives are "near-misses". Run each query 3 times; threshold 0.5. Train ~60% / validation ~40%. "Avoid adding specific keywords from failed queries — that's overfitting." "Five iterations is usually enough." Afterwards test with 5–10 fresh queries. The example script detects triggering via `claude -p … --output-format json` and a `Skill` tool_use. Note: "A simple, one-step request… may not trigger a … skill even if the description matches perfectly". — [agentskills.io: Optimizing descriptions](https://agentskills.io/skill-creation/optimizing-descriptions.md)
- Claude Code skill-creator plugin (`/plugin install skill-creator@claude-plugins-official`): test cases in `evals/evals.json`, an isolated subagent per case, `grading.json`, `benchmark.json` (with vs. without), blind version A/B, description tuning, an HTML review viewer. — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- `claude plugin eval` (Claude Code v2.1.269+; Git 2.31+): requires a plugin directory with `plugin.json`/`.claude-plugin/plugin.json` or a "skills-directory plugin". Cases are `evals/<case>/prompt.md` and/or `case.yaml` (`schema_version: "1.1"`) with `graders/*.md`. Six grader types: `regex`, `tool_used`, `tool_order`, `file_exists` (free), `llm`, `baseline` (judge model); "There are no custom-code graders." Each case runs 3 times by default, plus a no-plugin baseline arm (`WITH`, `W/OUT`, `Δ`). `tool_used: Skill` graders are excluded from scoring in both arms. `--threshold` defaults to 1.0; exit codes 0/1/2 for CI. Shell grants require an OS sandbox. `claude plugin eval init` proposes cases. Its case files are not compatible with skill-creator's `evals.json` ("neither tool reads the other's case files"). Advice: for long output use `regex` graders, keep `llm` graders for short outputs with concrete PASS/FAIL rubrics, and pair one result grader with one process grader (`tool_used`/`tool_order`). — [Claude Code: Test plugins with evals](https://code.claude.com/docs/en/plugin-evals)
- OpenAI: the only testing advice is "Test prompts against the skill description to confirm the right trigger behavior." — [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)
- GitHub Copilot CLI docs contain no testing guidance; `/skills get` and `/skills reload` only verify registration. — [GitHub Docs](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)
- Anthropic checklist: "At least three evaluations", "Tested with Haiku, Sonnet, and Opus". — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)

### Inferences
- The project's existing convention (`tests/skills/<skill>/evals.json` in skill-creator schema plus `setup`, a baseline without the skill, manual runs) matches the agentskills.io/skill-creator method. Two differences: the official layout keeps `evals/evals.json` inside the skill directory, and the project keeps it outside on purpose (so the skill stays free of test material).
- For a helper skill that other skills load and that a human calls by name, description-trigger optimization matters less than output-quality evals. Near-miss negative queries are still useful so the helper does not fire on a generic "review my code" (compare the dotnet-reviewer and angular-reviewer descriptions, which say "Must NOT activate on generic 'review my code' requests").
- For a code-review skill, good assertions are objective: findings cite file and line, every finding has a severity/category, there are no findings outside the changed scope, a seeded bug is found, no files are modified, and the output follows the template. A seeded-defect fixture gives a measurable with/without delta.
- `claude plugin eval` would need the skills directory to be packaged as a plugin or a skills-directory plugin. It is Claude Code only and does not cover Copilot or Codex.

### Gaps
- I found no official cross-agent eval harness. Copilot CLI and Codex have no documented equivalent of skill-creator or `claude plugin eval`.
- "skills-directory plugin" requirements for `claude plugin eval` (whether a bare `skills/` folder qualifies) were not read in detail.

## 5. Guidance specific to review-type skills (subagents, structured output, checklists)

### Takeaway
The official authoring docs use code review only as the example for "high freedom" instructions, with a short list of checks. The concrete primary example of a review workflow is Anthropic's official `code-review` plugin command. It uses parallel specialized subagents, a strict "high signal only" bar, an explicit false-positive list, a separate validation subagent per finding, a filtering step, and a fixed output format for the "no issues" case. Several community skills use confidence scores (for example ≥80/100) and structured JSON findings, but those are secondary sources.

### Cited Findings
- The high-freedom example in Anthropic's best practices is a four-step "Code review process" (structure, bugs/edge cases, readability, project conventions). Code review is the "open field" case. — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- agentskills.io's version gives concrete checks instead: "Check all database queries for SQL injection", "Verify authentication checks on every endpoint", "Look for race conditions", "Confirm error messages don't leak internal details". Explaining *why* beats rigid directives for flexible parts. — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)
- Source material that suits a review skill: "Code review comments and issue trackers (captures recurring concerns and reviewer expectations)". — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)
- A reference document can act as the validator in a feedback loop (review against a checklist → note each issue "with specific section reference" → revise → re-check). — [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)
- Official Anthropic `code-review` command (anthropics/claude-plugins-official, `plugins/code-review/commands/code-review.md`, read 2026-12-12):
  - Frontmatter: narrow `allowed-tools` (`Bash(gh pr diff:*)`, …), `description: Code review a pull request`, `disable-model-invocation: false`.
  - "Agent assumptions (applies to all agents and subagents)… Make sure this is clear to every subagent that is launched."
  - Steps: gate check by a small agent (closed/draft/trivial/already reviewed → stop); collect relevant CLAUDE.md paths; summarize the change; "Launch 4 agents in parallel to independently review the changes", each returning issues "with a description and the reason it was flagged". Two agents for CLAUDE.md compliance, two bug agents (diff-only; "Only look for issues that fall within the changed code").
  - "CRITICAL: We only want HIGH SIGNAL issues." Flag only compile/parse failures, definite logic errors, and "Clear, unambiguous CLAUDE.md violations where you can quote the exact rule being broken". Do NOT flag style, input-dependent issues, or subjective suggestions. "If you are not certain an issue is real, do not flag it. False positives erode trust and waste reviewer time."
  - Every subagent gets the PR title and description (author intent).
  - Step 5: "launch parallel subagents to validate the issue" (Opus for bugs, Sonnet for CLAUDE.md); step 6: filter out unvalidated issues.
  - Fixed output: list the issues, or exactly "No issues found. Checked for bugs and CLAUDE.md compliance."
  - Explicit false-positive list: pre-existing issues, apparent bugs that are correct, pedantic nitpicks, linter-catchable issues, general quality concerns unless CLAUDE.md requires them, issues silenced in code.
  - "Only post ONE comment per unique issue." "Create a todo list before starting." Cite and link each issue.
  — [anthropics/claude-plugins-official code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
- Secondary sources: a DeepWiki summary of the plugin reports a confidence-score threshold of 80/100 in an earlier version. Community review skills (arkhe code-review, compound-engineering ce-review) use parallel reviewers with confidence filtering (<80 removed) and structured JSON findings that are merged and de-duplicated. — [DeepWiki: code-review plugin](https://deepwiki.com/anthropics/claude-plugins-official/7.2.4-code-review-plugin); [skills.sh: arkhe code-review](https://skills.sh/joaquimscosta/arkhe-claude-plugins/code-review); [openskillindex: ce-code-review](https://openskillindex.com/skills/everyinc-compound-engineering-plugin-ce-code-review). (The current official file read above uses validation subagents, not a numeric score, so the 80/100 detail does not match the current primary source.)
- Claude Code `context: fork`: a forked subagent "doesn't see your conversation history, so the skill's instructions have to stand on their own". — [Claude Code: Skills](https://code.claude.com/docs/en/skills)
- Templates for output format are "more reliable than describing the format in prose, because agents pattern-match well against concrete structures"; put long templates in `assets/`. — [agentskills.io Best practices](https://agentskills.io/skill-creation/best-practices.md)

### Inferences
- Patterns worth taking over for `shade-kit-review`: (1) a written definition of what counts as a finding, plus an explicit false-positive / do-not-flag list; (2) scope limited to the changed code or the feature's artifacts, with pre-existing issues excluded; (3) every finding with location, rule or reason, and evidence; (4) a validation pass that re-checks each finding before reporting; (5) a fixed output template, including a fixed "no findings" sentence; (6) subagent prompts that are self-contained (intent, scope, rules), because subagents do not see the conversation.
- Model names (haiku/sonnet/opus), `mcp__…` tool names and `allowed-tools` with Claude tool syntax in the official command are Claude-specific. A portable skill must express "use subagents if available" generically, with the agent-specific mechanism (Claude Code Agent tool; Copilot/Codex equivalents) only in agent-specific notes. Without subagents, the steps must still work sequentially in one context.
- The confidence-score pattern is common in community skills but not in the current official primary source. If adopted, define the scale and the threshold explicitly; a validation step is the official alternative.

### Gaps
- No official Anthropic, OpenAI or GitHub documentation was found that addresses review-type skills specifically. The guidance above comes from one official command file and from general authoring docs.
- Copilot CLI and Codex docs do not describe subagent spawning from a skill, so a portable "parallel reviewers" design cannot be confirmed for those agents from the fetched sources.
- The official `feature-dev/agents/code-reviewer.md` and `pr-review-toolkit/agents/code-reviewer.md` exist in the same repo but were not read (budget).
