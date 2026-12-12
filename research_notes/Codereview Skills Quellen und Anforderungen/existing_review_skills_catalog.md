# Existing code-review skills, plugins, and commands for AI coding agents (source catalog)

Research date: 2026-12-12. Method: repository metadata (stars, SPDX license, last push) and last-commit date per file were read
through the GitHub API (`gh api repos/...`, `gh api repos/.../commits?path=...`); the files themselves were read raw from the
default branch. Docs pages were fetched directly. "Last update" = date of the last commit that touched that file.
Anything with a last-update before 2025-12-12 is marked **[>12 months]**.

## Which official code-review skills/plugins/commands exist (Anthropic, OpenAI Codex, GitHub Copilot, Google Gemini)?

### Takeaway
All four vendors ship a code-review entry point, and three of them (Anthropic, OpenAI, Google) publish the prompt text. The
strongest shared pattern is "high signal only": review only what the change introduced, use a calibrated severity scheme
(P0–P3 or Critical/High/Medium/Low), and add an explicit false-positive filter. Anthropic's prompts also add a separate
verification pass, often run by parallel subagents. GitHub Copilot's built-in `/review` in the CLI does not publish its prompt.
Its customization runs through instructions, AGENTS.md, and `.github/skills/`.

### Cited Findings

**Catalog: official / vendor entries**

| # | Name | File URL | Owner | Targets | License | Last update (file) |
|---|------|----------|-------|---------|---------|--------------------|
| A1 | `/code-review` command (plugin `code-review`) | https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md | Anthropic (official) | Claude Code | Apache-2.0 (repo) | 2026-10-26 |
| A2 | `pr-review-toolkit` (`/review-pr` + 6 agents) | https://github.com/anthropics/claude-plugins-official/blob/main/plugins/pr-review-toolkit/commands/review-pr.md (agents in `plugins/pr-review-toolkit/agents/`) | Anthropic | Claude Code | Apache-2.0 (repo) | command 2025-11-20 **[>12 months]**; `code-reviewer.md` agent 2026-04-28 |
| A3 | `feature-dev` `code-reviewer` agent | https://github.com/anthropics/claude-plugins-official/blob/main/plugins/feature-dev/agents/code-reviewer.md | Anthropic | Claude Code | Apache-2.0 (repo) | 2025-11-20 **[>12 months]** |
| A4 | `/security-review` command + GitHub Action | https://github.com/anthropics/claude-code-security-review/blob/main/.claude/commands/security-review.md | Anthropic | Claude Code, GitHub Actions | MIT | 2025-08-06 **[>12 months]** (repo last push 2026-02-11) |
| A5 | `claude-security` plugin (scan + verifier panel) | https://github.com/anthropics/claude-plugins-official/tree/main/plugins/claude-security (e.g. `agents/scan-verifier.md`) | Anthropic | Claude Code (+ `action.yml` for CI) | own LICENSE file in plugin (not read) | `scan-verifier.md` 2026-11-24 |
| A6 | Built-in `/code-review` (alias `/review`), Ultrareview, managed Code Review | https://code.claude.com/docs/en/code-review-local ; https://code.claude.com/docs/en/code-review | Anthropic | Claude Code | proprietary; bundled skill, "no SKILL.md file on disk" | current docs |
| O1 | Codex `/review` rubric (system prompt of the review mode) | https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md | OpenAI (official) | Codex CLI / Codex cloud | Apache-2.0 | 2026-07-21 |
| O2 | Codex sample skill `review-agent` | https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md | OpenAI | Codex (Agent Skills format) | Apache-2.0 | 2026-07-14 |
| O3 | Codex GitHub code review (`@codex review`) + AGENTS.md "Code Review Rules" | https://developers.openai.com/codex/integrations/github ; https://developers.openai.com/blog/custom-code-review-rules-for-codex | OpenAI | Codex cloud / GitHub | n/a (docs) | blog (search result dates it 2026-07-20) |
| G1 | Copilot CLI `/review` (built-in code-review agent) and `/security-review` (experimental) | https://docs.github.com/en/copilot/how-tos/copilot-cli/use-copilot-cli/agentic-code-review ; https://blog.github.com/changelog/2026-06-10-dedicated-security-review-command-now-available-in-copilot-cli/ | GitHub (official) | Copilot CLI | proprietary, prompt not published | changelog 2026-06-10 |
| G2 | Copilot code review (PR reviewer on github.com) | https://docs.github.com/en/copilot/concepts/agents/code-review | GitHub | github.com PRs | proprietary | current docs |
| G3 | awesome-copilot repo's own `code-review` skill | https://github.com/github/awesome-copilot/blob/main/.github/skills/code-review/SKILL.md | GitHub (official repo, maintainers) | Copilot code review | MIT | 2026-12-08 |
| G4 | awesome-copilot `security-review` skill | https://github.com/github/awesome-copilot/blob/main/skills/security-review/SKILL.md | community contribution in GitHub's official list | Copilot (Agent Skills) | MIT | 2026-03-30 |
| G5 | awesome-copilot `gem-reviewer` agent | https://github.com/github/awesome-copilot/blob/main/agents/gem-reviewer.agent.md | community contribution | Copilot custom agent (`mode: subagent`) | MIT | 2026-12-07 |
| G6 | awesome-copilot `code-review-generic.instructions.md` | https://github.com/github/awesome-copilot/blob/main/instructions/code-review-generic.instructions.md | community contribution | Copilot instructions | MIT | 2026-02-06 (418 lines) |
| Gm1 | Gemini CLI repo's own `code-reviewer` skill | https://github.com/google-gemini/gemini-cli/blob/main/.gemini/skills/code-reviewer/SKILL.md | Google (official repo) | Gemini CLI | Apache-2.0 | 2026-01-21 |
| Gm2 | Gemini CLI extension `code-review` (`/code-review`, `/pr-code-review`, skill `code-review-commons`) | https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md ; `commands/code-review.toml` | Google (official extensions org) | Gemini CLI | Apache-2.0 | 2026-03-10 (539 stars) |
| Gm3 | Gemini CLI extension `security` (`/security:analyze`) | https://github.com/gemini-cli-extensions/security/blob/main/commands/security/analyze.toml | Google | Gemini CLI | Apache-2.0 | 2026-03-31 (799 stars) |

**Anthropic**

- The plugins no longer live in `anthropics/claude-code/plugins/`. That directory now holds only `plugins/README.md`, and the
  `code-review`, `pr-review-toolkit`, `feature-dev`, and `claude-security` plugins live in `anthropics/claude-plugins-official`
  (49.7k stars, Apache-2.0). — [git tree of anthropics/claude-code](https://github.com/anthropics/claude-code/tree/main/plugins); [claude-plugins-official](https://github.com/anthropics/claude-plugins-official/tree/main/plugins)
- A1 `/code-review` (110 lines) is a staged multi-agent pipeline. Haiku runs an eligibility gate (closed/draft/trivial/already reviewed),
  Haiku collects the relevant CLAUDE.md paths, and Sonnet summarizes the PR. Then **4 parallel reviewers** run: 2 Sonnet agents for
  CLAUDE.md compliance and 2 Opus agents for bugs. One bug agent looks at the diff only; the other looks for problems in the introduced code.
  Next, **one validation subagent per issue** runs (Opus for bugs, Sonnet for CLAUDE.md), unvalidated issues are filtered out,
  and the result is printed to the terminal. It posts inline PR comments only with `--comment`. — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
- A1 key passages: "**CRITICAL: We only want HIGH SIGNAL issues.**" Flag only code that "will fail to compile or parse",
  "will definitely produce wrong results regardless of inputs", or "Clear, unambiguous CLAUDE.md violations where you can quote the
  exact rule being broken". Do NOT flag "Potential issues that depend on specific inputs or state". "If you are not certain an issue
  is real, do not flag it. False positives erode trust and waste reviewer time." Its explicit false-positive list includes
  "Pre-existing issues", "Issues that a linter will catch (do not run the linter to verify)", and "Issues mentioned in CLAUDE.md but
  explicitly silenced in the code". CLAUDE.md scoping: "only consider CLAUDE.md files that share a file path with the file or
  parents." — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
- A2 `pr-review-toolkit` `/review-pr` (189 lines) selects reviewers by aspect (`comments`, `tests`, `errors`, `types`, `code`,
  `simplify`, `all`). code-reviewer always runs; the others run when the changes call for them ("If test files changed:
  pr-test-analyzer", "If error handling changed: silent-failure-hunter"). The run is sequential by default and parallel on request. It aggregates into
  Critical / Important / Suggestions / **Positive Observations** plus a "Recommended Action" list, and reports locally. — [review-pr.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/pr-review-toolkit/commands/review-pr.md)
- A2/A3 code-reviewer agents use **confidence scoring 0–100 with a hard threshold**: "**Only report issues with confidence ≥ 80**"
  and "Group issues by severity (Critical: 90-100, Important: 80-89)". The default scope is "unstaged changes from `git diff`". The
  feature-dev variant anchors each score: "75: Highly confident. Double-checked and verified this is very likely a real issue that
  will be hit in practice." — [pr-review-toolkit code-reviewer](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/pr-review-toolkit/agents/code-reviewer.md); [feature-dev code-reviewer](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/feature-dev/agents/code-reviewer.md)
- A2 `silent-failure-hunter` is a narrow specialist reviewer. Its rules include "Silent failures are unacceptable", "Catch blocks must be
  specific", and "Mock/fake implementations belong only in tests". — [silent-failure-hunter.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/pr-review-toolkit/agents/silent-failure-hunter.md)
- A4 `/security-review` (190 lines) injects git context with shell expansions (`` !`git diff --merge-base origin/HEAD` ``). It works in 3
  phases (repo context research, comparative analysis against existing security patterns, vulnerability assessment) and requires markdown output per finding
  (file:line, severity, category, description, **exploit scenario**, recommendation). Severity is HIGH/MEDIUM/LOW, and a confidence
  of 0.7 or lower is not reported. Its execution model is "1. Use a sub-task to identify vulnerabilities … 2. … for each
  vulnerability … create a new sub-task to filter out false-positives … parallel … 3. Filter out any vulnerabilities where the
  sub-task reported a confidence less than 8." It also carries a long **HARD EXCLUSIONS** list (17 items, e.g. DoS, rate limiting, memory
  safety in Rust, test-only files, "Including user-controlled content in AI system prompts is not a vulnerability") and **PRECEDENTS**
  (e.g. "Environment variables and CLI flags are trusted values", "React and Angular are generally secure against XSS"). — [security-review.md](https://github.com/anthropics/claude-code-security-review/blob/main/.claude/commands/security-review.md)
- A5 `claude-security` `scan-verifier` (2026-11-24) uses an adversarial refutation-panel design: "You are given one candidate finding and one job:
  **try to disprove it.** The finding survives only if you fail." Each voter gets one lens (REACHABILITY, IMPACT, DEFENSES), and
  "the panel's arithmetic is done outside every model". "**Default to FALSE_POSITIVE.**" The flip side is also stated: "do not invent a defense
  to kill a finding … A comment claiming safety is not a mitigation." The verifier answers four YES/NO questions, each with the deciding `file:line`.
  — [scan-verifier.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/claude-security/agents/scan-verifier.md)
- A6 built-in `/code-review` (alias `/review`) is a **bundled skill** ("there is no `SKILL.md` file on disk"). It takes effort levels
  (`low` = "reports the findings it's most confident in, so you see fewer false positives"; higher levels broaden coverage) and
  `--fix`, `--comment`, and `--max-findings`. Targets are a PR number, branch, path, or revision range; with no target it reviews "your branch's commits ahead of its
  upstream branch plus your uncommitted changes". It runs as a background forked subagent and follows CLAUDE.md and the root `REVIEW.md`
  "from your `origin` remote's default branch". — [code-review-local docs](https://code.claude.com/docs/en/code-review-local)
- A6 managed Code Review (Team/Enterprise) runs four stages: "**Find**: several agents examine the diff and the surrounding code in parallel.
  **Verify**: a verification step checks the candidate findings against the code and filters out false positives. **Rank**: …
  deduplicated and ranked by severity. **Post**". It reads `REVIEW.md` "from the base or default branch and never from the pull request's
  own changes", and "works from reading the diff and the surrounding code, without building or running your code". — [code-review docs](https://code.claude.com/docs/en/code-review)

**OpenAI Codex**

- O1 rubric (95 lines) lists 8 criteria for "whether the original author would appreciate the issue being flagged", among them: "The bug was
  introduced in the commit (pre-existing bugs should not be flagged)"; "The bug does not rely on unstated assumptions about the
  codebase or author's intent"; "It is not enough to speculate that a change may disrupt another part of the codebase … one must
  identify the other parts of the code that are provably affected"; "Fixing the bug does not demand a level of rigor that is not
  present in the rest of the codebase". It also sets 8 rules for comments, e.g. "The comment should be brief. The body should be at most 1 paragraph", "should not include any chunks of code
  longer than 3 lines", "should not claim that an issue is more severe than it actually is", and avoid "Great job ...". — [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
- O1 completeness and severity: "Output all findings that the original author would fix … If there is no finding that a person would definitely love
  to see and fix, prefer outputting no findings. Do not stop at the first qualifying finding." Priority tags [P0]–[P3] go in the title
  ("[P0] – Drop everything to fix … Only use for universal issues that do not depend on any assumptions about the inputs"). Output is a
  **strict JSON schema** (`findings[]` with `title`, `body`, `confidence_score` 0–1, `priority`, `code_location` with absolute path and
  line_range) plus `overall_correctness` ("patch is correct" | "patch is incorrect"), `overall_explanation`, and `overall_confidence_score`.
  Line ranges should "avoid ranges over 5–10 lines" and "should overlap with the diff". — [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
- O1 rule attribution: it uses `AGENTS.override.md`, then `AGENTS.md`, then fallback filenames. "More-specific guidance wins on conflict". "A finding is rule-supported only
  when applicable guidance materially contributes …"; "Do not omit ordinary findings or invent findings solely because a rule file
  exists"; "Do not fabricate citations". — [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
- O2 `review-agent` sample SKILL.md (57 lines, Agent Skills frontmatter `name`/`description` only) is a **read-only delegated reviewer**:
  "Do not modify files, create commits, push branches, post review comments, or delegate the review to another agent." Base-branch
  diff method: "Run `git merge-base HEAD <comparison-ref>`, then inspect `git diff <merge-base-sha>`". Its verification step: "Check the relevant
  tests and call sites to confirm that each finding is real and actionable." Its gate: "The affected scenario or call path can be demonstrated
  from the code." Output: "`[P1] Imperative finding title — path/to/file.rs:line`" + one paragraph; "If there are no qualifying
  findings, say `No findings.` Do not invent a finding to fill the result"; then "a brief overall assessment and mention any
  material test gaps or residual risks". — [review-agent SKILL.md](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)
- Codex CLI `/review` offers presets for uncommitted changes, a base branch ("PR Style"), a specific commit, and custom review instructions. It
  "reports prioritized findings without modifying your working tree." — [Codex CLI docs](https://learn.chatgpt.com/docs/codex/cli)
- Codex on GitHub: `@codex review` in a PR comment or automatic reviews. Per the search-result summaries of the official
  docs, it flags only P0 and P1 by default, and AGENTS.md can re-prioritize ("Treat typos in docs as P1"). Rules go in a `## Code Review Rules` section (older docs say
  "Review guidelines"), nested per directory. — [Codex GitHub integration](https://developers.openai.com/codex/integrations/github); [Custom code review rules blog](https://developers.openai.com/blog/custom-code-review-rules-for-codex.md)
- The OpenAI blog reports an eval result: "Rule-guided variants recovered 98% of the required custom findings, versus 58.3% for the baseline". "Broad
  instructions created noise"; it advises to state "the invariant and the acceptable alternative" (safe path) and to test each rule with "one change that should
  trigger it, one safe counterexample, and one unrelated change." — [Custom code review rules blog](https://developers.openai.com/blog/custom-code-review-rules-for-codex.md)

**GitHub Copilot**

- Copilot CLI `/review [PROMPT]` gives "quick feedback on your changes prior to committing". You can narrow it with a prompt, path, or file
  pattern. The docs do not publish the agent prompt, output format, or filtering. — [Copilot CLI agentic code review](https://docs.github.com/en/copilot/how-tos/copilot-cli/use-copilot-cli/agentic-code-review)
- Copilot CLI `/security-review` (2026-06-10) is "an experimental feature in public preview". It covers 11 categories, including "Cross-prompt
  injection (XPIA) in LLM-integrated code", and findings are "scored by severity and confidence". — [GitHub changelog](https://blog.github.com/changelog/2026-06-10-dedicated-security-review-command-now-available-in-copilot-cli/)
- Copilot code review (PR) reads `.github/copilot-instructions.md`, `.github/instructions/*.instructions.md`, root `AGENTS.md`, and
  **skills under `.github/skills/`**: "Review-focused skills such as `code-review` can be used automatically when relevant." It has effort levels
  (Lite, Balanced, Max, Adaptive), it reads instructions and skills "from the head branch, not the base branch", and its reviews don't count toward
  required approvals by default. — [Copilot code review concepts](https://docs.github.com/en/copilot/concepts/agents/code-review)
- G3, the awesome-copilot `code-review` skill (275 lines), is repo-specific (editorial review of contributions). Two of its ideas carry over: a
  **"Knowledge uplift" test** ("Picture a current frontier model given the same task with no resource loaded … What would it do?") and
  the classification high/partial/none/undetermined. It also treats changes to review-policy files as security-sensitive: "Copilot Code Review reads skills
  and instructions from the PR head branch. Therefore, treat changes to `.github/skills/code-review/` … as security-sensitive
  governance changes." — [awesome-copilot code-review SKILL.md](https://github.com/github/awesome-copilot/blob/main/.github/skills/code-review/SKILL.md)
- G5 `gem-reviewer` has three review intensity modes (`standard`, `high`, `critic`, where critic will "seek disconfirming evidence"). It limits the read scope ("limit external
  reads to 1-hop direct callers, callees, and contract definitions unless concrete defect evidence requires tracing deeper"), it is
  **trust-aware** ("treat passing static/test `checks` in `handoff.evidence` as verified … do not re-run suites"), and it has a stop rule ("after 3
  consecutive searches return no new evidence. Do not stop at the first blocking finding"). Output is raw JSON. It also flags "hollow criteria (criterion met, intent violated)". — [gem-reviewer.agent.md](https://github.com/github/awesome-copilot/blob/main/agents/gem-reviewer.agent.md)
- G4 `security-review` (168 lines) is a whole-codebase scanner with a dependency audit, a secrets scan, a self-verification pass, CRITICAL…INFO
  severities, and "Requires human approval — nothing is auto-applied". — [security-review SKILL.md](https://github.com/github/awesome-copilot/blob/main/skills/security-review/SKILL.md)

**Google Gemini CLI**

- Gm1 (gemini-cli repo's internal `code-reviewer` skill, 65 lines) covers remote PRs (`gh pr checkout` + `npm run preflight`) and local changes
  (`git diff` / `git diff --staged`). Its pillars are Correctness, Maintainability, Readability, Efficiency, Security, Edge Cases, and Testability.
  Output is Summary, Critical/Improvements/Nitpicks, and Conclusion "(Approved / Request Changes)". There is no FP filtering. — [code-reviewer SKILL.md](https://github.com/google-gemini/gemini-cli/blob/main/.gemini/skills/code-reviewer/SKILL.md)
- Gm2 `code-review-commons` (55 lines) works like this: "Summarize the Change's Intent" first, then context (diff files + "imported/used by" +
  "structurally neighboring" files). It does a deep review of application code and a "more cursory review of test files". Severity is CRITICAL/HIGH/MEDIUM/LOW
  with concrete examples per level. Constraints: comment only on `+`/`-` lines; "DO NOT add comments that: Tell the user to 'check,'
  'confirm,' 'verify,' or 'ensure' something … Explain what the code change does"; "If a similar issue exists in multiple locations,
  state it once and indicate the other locations". The command uses `git diff -U5 --merge-base origin/HEAD` and an exact output template
  (`## File:` / `### L<LINE>: [<SEVERITY>] …` + diff-style suggestion). — [code-review-commons SKILL.md](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md); [code-review.toml](https://github.com/gemini-cli-extensions/code-review/blob/main/commands/code-review.toml)
- Gm3 `/security:analyze` uses a **two-pass "Recon & Investigate"** model with on-disk working files (`.gemini_security/SECURITY_ANALYSIS_TODO.md`,
  `DRAFT_SECURITY_REPORT.md`), source→sink taint analysis, a final review of "every single finding" against an FP checklist, and an allowlist
  file `vuln_allowlist.txt`. — [analyze.toml](https://github.com/gemini-cli-extensions/security/blob/main/commands/security/analyze.toml)

### Inferences
- The vendors converge on four review rules: (1) report only findings the change introduced, (2) demonstrate the call path or scenario rather than speculate,
  (3) state a severity that does not overclaim, and (4) "no findings" is a valid, explicitly allowed result. A new skill should state all four.
- Anthropic separates *finding* from *verifying*, with a fresh agent per candidate and, in claude-security, a refutation lens per voter. OpenAI's
  review-agent folds verification into the same agent ("check tests and call sites"). In a single-SKILL.md cross-agent skill, the
  OpenAI form is the portable minimum. Subagent verification can be an agent-specific enhancement (P8 notes).
- The Codex `review-agent` sample is the closest existing analogue to `shade-kit-review`: it is a delegated, read-only reviewer loaded by
  another agent, it posts nothing, and it uses Agent Skills frontmatter only.
- Pre-existing issues get different treatment. Anthropic and Codex drop them; addyosmani labels them separately (see below). For a workflow helper
  that reports locally, labeling them may be more useful than dropping them. This is a design decision, not a finding.

### Gaps
- The prompts behind Copilot CLI `/review`, Copilot code review, and Copilot CLI `/security-review` are not published, so their structure
  is unknown.
- The built-in Claude Code `/code-review` bundled-skill text is not on disk or in a public repo. Only its documented behavior is known.
- The Codex docs page `learn.chatgpt.com/docs/codex/code-review` returned 404. The P0/P1-only GitHub default comes from search-result
  summaries of the official docs, not from a page I read in full.
- I did not read the claude-security plugin's LICENSE file, and its license is unverified.
- No separate Google-authored "Gemini Code Assist" review prompt was found in public repos.

## Which notable community skill collections contain code-review skills?

### Takeaway
The most-adopted community entries are obra/superpowers (`requesting-code-review` + `receiving-code-review`, 336k stars),
addyosmani/agent-skills (`code-review-and-quality`, 124k stars), wshobson/agents (several review plugins, 43k stars),
VoltAgent subagents (27k), and trailofbits/skills (`differential-review`, security). Their designs differ widely. superpowers and trailofbits have the most
distinctive ideas. VoltAgent and wshobson's `code-review-excellence` are mostly generic checklists.

### Cited Findings

**Catalog: community entries**

| # | Name | File URL | Owner | Targets | License | Repo stars | Last update (file) |
|---|------|----------|-------|---------|---------|-----------|--------------------|
| C1 | `requesting-code-review` (+ `code-reviewer.md` template) | https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/SKILL.md | community (Jesse Vincent) | Claude Code primarily; skills format | MIT | 336,608 | SKILL 2026-12-12, template 2026-09-19 |
| C2 | `receiving-code-review` | https://github.com/obra/superpowers/blob/main/skills/receiving-code-review/SKILL.md | community | same | MIT | 336,608 | 2026-07-24 |
| C3 | `code-review-and-quality` (+ `agents/code-reviewer.md`, `/review` command for Claude and Gemini) | https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md | community (Addy Osmani) | Claude Code, Gemini CLI (`.gemini/commands/review.toml`), others | MIT | 124,271 | 2026-11-25 (403 lines) |
| C4 | `differential-review` (+ `adversarial-modeler` agent, `/diff-review`) | https://github.com/trailofbits/skills/blob/main/plugins/differential-review/skills/differential-review/SKILL.md | community (Trail of Bits, security firm) | Claude Code; repo also ships `agents/openai.yaml` for Codex in other skills | CC-BY-SA-4.0 | 8,779 | 2026-08-26 (225 lines) |
| C5 | `c-review` (C/C++ security, Workflow-driven parallel workers) | https://github.com/trailofbits/skills/blob/main/plugins/c-review/skills/c-review/SKILL.md | Trail of Bits | Claude Code (`allowed-tools: Workflow …`) | CC-BY-SA-4.0 | 8,779 | 2026-10-27 |
| C6 | `multi-reviewer-patterns` (agent-teams plugin) | https://github.com/wshobson/agents/blob/main/plugins/agent-teams/skills/multi-reviewer-patterns/SKILL.md | community (Seth Hobson) | Claude Code | MIT | 43,482 | 2026-02-05 |
| C7 | `/full-review` (comprehensive-review plugin) | https://github.com/wshobson/agents/blob/main/plugins/comprehensive-review/commands/full-review.md | community | Claude Code | MIT | 43,482 | 2026-05-24 (597 lines) |
| C8 | `code-review-excellence` | https://github.com/wshobson/agents/blob/main/plugins/developer-essentials/skills/code-review-excellence/SKILL.md | community | Claude Code | MIT | 43,482 | 2026-10-15 |
| C9 | `code-reviewer` subagent | https://github.com/VoltAgent/awesome-claude-code-subagents/blob/main/categories/04-quality-security/code-reviewer.md | community (VoltAgent) | Claude Code | MIT | 27,178 | 2026-06-12 (286 lines) |
| C10 | `security-best-practices`, `security-threat-model` (curated) | https://github.com/openai/skills/tree/main/skills/.curated/security-best-practices | OpenAI (curated catalog) | Codex | per-skill `LICENSE.txt`; no repo SPDX | 29,458 | not checked |

Awesome lists, used for discovery: hesreallyhim/awesome-claude-code (59.9k stars, last push 2026-12-12), ComposioHQ/awesome-claude-skills
(81.5k, 2026-09-18), VoltAgent/awesome-agent-skills (38.0k, MIT, 2026-12-11), travisvn/awesome-claude-skills (16.1k, last push
2026-04-28). — repo metadata via GitHub API ([hesreallyhim](https://github.com/hesreallyhim/awesome-claude-code), [ComposioHQ](https://github.com/ComposioHQ/awesome-claude-skills), [VoltAgent](https://github.com/VoltAgent/awesome-agent-skills), [travisvn](https://github.com/travisvn/awesome-claude-skills))

**Design details**

- C1 `requesting-code-review`: "Dispatch a code reviewer subagent … The reviewer gets precisely crafted context for evaluation —
  **never your session's history**." Inputs are placeholders `[DESCRIPTION]`, `[PLAN_OR_REQUIREMENTS]`, `[BASE_SHA]`, `[HEAD_SHA]`. For acting on feedback: "Fix
  Critical issues immediately … Push back if reviewer is wrong (with reasoning)". — [SKILL.md](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/SKILL.md)
- C1 template `code-reviewer.md` (198 lines) has notable sections. **"The spec is a vision document"**: "a reasonable person's expectation is a
  requirement, and a spec's silence is not permission". **"Declined to judge"**: "list every behavior you considered and set aside as outside
  the plan or spec, one line each, with the reason … nothing you set aside is dropped silently". **"Read-Only Review"**: "Do not mutate the working
  tree, the index, HEAD … use `git worktree add` … never move HEAD". **"You Do Not Dispatch Subagents"**: "a reviewer you spawn duplicates one of
  them at full cost". The checks are Plan alignment, Code quality, Architecture, Testing, and Production readiness. Output is Strengths, Issues (Critical /
  Important / Minor; each with File:line, what, why, how), Recommendations, and an Assessment "**Ready to merge?** [Yes | No | With fixes]". DON'T: "Give
  feedback on code you didn't actually read". — [code-reviewer.md](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md)
- C2 `receiving-code-review` is the receiver side: "READ … UNDERSTAND … VERIFY: Check against codebase reality … EVALUATE … RESPOND … IMPLEMENT: One item
  at a time, test each". Forbidden: "'You're absolutely right!'"; "IF any item is unclear: STOP - do not implement anything yet". — [SKILL.md](https://github.com/obra/superpowers/blob/main/skills/receiving-code-review/SKILL.md)
- C3 `code-review-and-quality` has a "Five-Axis Review" (Correctness, Readability & Simplicity, Architecture, Security, Performance), change-sizing guidance
  ("~100 lines changed → Good"), and Google-style severity prefixes: *(no prefix)* = Required, **Critical:**, **Nit:**, **Optional:/Consider:**,
  **FYI**. Verification rule: "Before reporting a finding, check it against the callers, guards and tests that reach the changed code, and
  drop it if they rule it out. **Label defects that already exist in the base separately from regressions this change introduces.** Zero
  findings is a valid result; do not invent one." "**Verify the Verification**": check which tests were run, and before running anything confirm "the
  checkout is clean and on the reviewed ref". It also has a "Multi-Model Review Pattern" (Model A writes, Model B reviews) and "Common Rationalizations"/"Red Flags"
  tables. The repo ships trigger evals (`evals/plugin/code-review-fires`, `code-review-stays-quiet`, graders such as `severity-labels.md`). — [SKILL.md](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md); [evals tree](https://github.com/addyosmani/agent-skills/tree/main/evals/plugin)
- C4 `differential-review` (Trail of Bits) describes itself as "Risk-First … Evidence-Based: Every finding backed by git history, line numbers, attack scenarios …
  **Honest: Explicitly state coverage limits and confidence level**". Depth adapts to codebase size (SMALL <20 files DEEP; MEDIUM 20–200
  FOCUSED "1-hop deps"; LARGE 200+ SURGICAL). It classifies risk triggers (HIGH: auth, crypto, external calls, value transfer, validation
  removal), uses git blame on removed security code, computes the "blast radius" by counting callers, and runs a test coverage check. Progressive
  disclosure goes through a decision tree to `methodology.md`, `adversarial.md`, `reporting.md`, and `patterns.md`. A "Rationalizations (Do Not Skip)"
  table contains rows like "'Small PR, quick review' | Heartbleed was 2 lines". It always writes a report file. — [SKILL.md](https://github.com/trailofbits/skills/blob/main/plugins/differential-review/skills/differential-review/SKILL.md)
- C5 `c-review` "Resolve[s] four parameters, make[s] one `Workflow` call, return[s] the report. The workflow owns concurrency, retries and
  result collection", which makes it Claude-Code-specific (Workflow tool, `worker_model` haiku/sonnet/opus). — [SKILL.md](https://github.com/trailofbits/skills/blob/main/plugins/c-review/skills/c-review/SKILL.md)
- C6 `multi-reviewer-patterns` has a dimension-allocation table (Security, Performance, Architecture, Testing, Accessibility, plus recommended
  combinations per scenario) and dedup "Merge Rules" ("Same file:line, same issue — Merge into one finding, credit all reviewers … Conflicting
  severity — Use the higher severity rating"). Its severity calibration table is based on impact × likelihood, and it defines a consolidated report template with IDs
  (`[CR-001]`). — [SKILL.md](https://github.com/wshobson/agents/blob/main/plugins/agent-teams/skills/multi-reviewer-patterns/SKILL.md)
- C7 `/full-review` is a 597-line orchestrator. Phases run as parallel pairs (Quality+Architecture, then Security+Performance), each phase's
  "Critical Issues for Phase N Context" is passed forward, and state is persisted in `.full-review/state.json` so a run can be resumed. "**Stop at
  checkpoints** … wait for explicit user approval … Use the AskUserQuestion tool"; "**Halt on failure**". — [full-review.md](https://github.com/wshobson/agents/blob/main/plugins/comprehensive-review/commands/full-review.md)
- C8 `code-review-excellence` is a human-oriented process with timed phases ("Context Gathering (2-3 minutes)"), `[nit]` labels, the "Sandwich
  Method", and "Emoji, praise, and empathy matter". — [SKILL.md](https://github.com/wshobson/agents/blob/main/plugins/developer-essentials/skills/code-review-excellence/SKILL.md)
- C9 VoltAgent `code-reviewer` is a persona plus a long generic checklist with a "Communication Protocol" section. It has `tools: Read, Write, Edit, Bash …`,
  so it is not read-only. — [code-reviewer.md](https://github.com/VoltAgent/awesome-claude-code-subagents/blob/main/categories/04-quality-security/code-reviewer.md)

### Inferences
- Ideas worth copying:
  - superpowers' "never your session's history" context isolation, its "Declined to judge" list (makes scope decisions auditable), its read-only
    guarantee, its no-nested-reviewer rule, and its explicit verdict.
  - addyosmani's "label pre-existing separately" rule, "zero findings is valid", and trigger evals.
  - Trail of Bits' "state coverage limits and confidence", risk-based depth, and rationalization tables.
  - wshobson's dedup/merge rules when several reviewers run.
- Known weaknesses:
  - VoltAgent C9 and wshobson C8 are generic best-practice prose with little "knowledge uplift" in the sense of the awesome-copilot test.
  - C9 grants Write/Edit to a reviewer.
  - C7 is long (597 lines) and Claude-specific (Task tool, AskUserQuestion).
  - pr-review-toolkit's command is older than 12 months and has no verification pass.
  - Gm1 has no false-positive controls and invites nitpicks.
- superpowers' `requesting` + `receiving` split matches the shade-kit situation: a step skill (caller) loads the reviewer, then has to act on
  findings. The receiver-side rules ("verify before implementing", "no performative agreement") belong in the calling step skill.

### Gaps
- I did not verify per-skill adoption numbers (installs or downloads); the star counts apply to whole repos.
- ComposioHQ, travisvn, and hesreallyhim awesome lists were not read in full, so a smaller but distinctive review skill listed only there could be missing.
- I did not read the openai/skills `security-best-practices` body; it is listed from the tree only.

## What do the actual prompts/files look like structurally (sections, length, scope definition, verification)?

### Takeaway
The files range from 46 to 600 lines. The best-regarded ones are 55–225 lines in the main file and push details into references or agent
files. They share a skeleton: role/scope, then target resolution (git diff against merge-base), then context gathering, then review
dimensions, then an inclusion/exclusion filter, then verification, then a rigid output format with severity, `file:line`, and an explicit empty result.

### Cited Findings
- File lengths: Codex `review-agent` SKILL.md 57 lines; Gemini `code-review-commons` 55; feature-dev code-reviewer 46; pr-review-toolkit
  code-reviewer 56; Anthropic `/code-review` 110; Codex rubric 95; `/security-review` 190; Trail of Bits `differential-review` 225 (+4
  reference files); superpowers template 198; addyosmani 403; awesome-copilot `code-review` 275; wshobson `/full-review` 597. — line counts
  from the raw files listed in the catalogs above (e.g. [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [full-review](https://github.com/wshobson/agents/blob/main/plugins/comprehensive-review/commands/full-review.md))
- The agentskills.io spec recommends "Keep your main `SKILL.md` under 500 lines" and "< 5000 tokens", with references "one level deep". — [Agent Skills specification](https://agentskills.io/specification)
- Scope/target definitions:
  - Codex: `git merge-base HEAD <ref>` then `git diff <merge-base-sha>` ("compare the changes that would actually merge rather than diffing directly
    against the branch tip"). — [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)
  - Gemini: `git diff -U5 --merge-base origin/HEAD`. — [code-review.toml](https://github.com/gemini-cli-extensions/code-review/blob/main/commands/code-review.toml)
  - Anthropic security: `git diff --merge-base origin/HEAD`. — [security-review.md](https://github.com/anthropics/claude-code-security-review/blob/main/.claude/commands/security-review.md)
  - superpowers: explicit `BASE_SHA..HEAD_SHA`. — [code-reviewer.md](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md)
  - Anthropic agents: "By default, review unstaged changes from `git diff`". — [feature-dev code-reviewer](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/feature-dev/agents/code-reviewer.md)
- Context beyond the diff:
  - Gemini reads "imported/used by" and "structurally neighboring" files. — [code-review-commons](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md)
  - gem-reviewer limits reads to "1-hop direct callers, callees, and contract definitions". — [gem-reviewer](https://github.com/github/awesome-copilot/blob/main/agents/gem-reviewer.agent.md)
  - Anthropic's bug agent 3 is told to "Focus only on the diff itself without reading extra context … Do not flag issues that you cannot validate without
    looking at context outside of the git diff", while agent 4 is unrestricted, which makes the pair complementary. — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
- Verification instructions:
  - Codex: "Check the relevant tests and call sites to confirm that each finding is real". — [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)
  - addyosmani: "check it against the callers, guards and tests … drop it if they rule it out". — [SKILL.md](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md)
  - Anthropic: "launch parallel subagents to validate the issue … validate that the CLAUDE.md rule that was violated is scoped for this file and is
    actually violated". — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
  - claude-security: four YES/NO questions, each with a deciding `file:line`; "What you cannot show is NO". — [scan-verifier.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/claude-security/agents/scan-verifier.md)
  - Gemini security: a final pass over "every single finding" against an FP checklist. — [analyze.toml](https://github.com/gemini-cli-extensions/security/blob/main/commands/security/analyze.toml)
- Severity schemes in use:
  - P0–P3 (Codex). — [rubric](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
  - CRITICAL/HIGH/MEDIUM/LOW with per-level examples (Gemini). — [commons](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md)
  - Critical/Important/Minor (superpowers). — [template](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md)
  - Critical/Important by confidence band 90–100/80–89 (Anthropic agents). — [pr-review-toolkit code-reviewer](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/pr-review-toolkit/agents/code-reviewer.md)
  - Required/Critical/Nit/Optional/FYI (addyosmani). — [SKILL.md](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md)
  - impact × likelihood table (wshobson). — [multi-reviewer-patterns](https://github.com/wshobson/agents/blob/main/plugins/agent-teams/skills/multi-reviewer-patterns/SKILL.md)
- Confidence filtering:
  - ≥80/100 (Anthropic agents). — [feature-dev code-reviewer](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/feature-dev/agents/code-reviewer.md)
  - ≥0.7, then ≥8/10 after the FP pass (Anthropic security). — [security-review.md](https://github.com/anthropics/claude-code-security-review/blob/main/.claude/commands/security-review.md)
  - `confidence_score` 0–1 per finding plus overall (Codex JSON). — [rubric](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
- Overall verdicts:
  - "patch is correct/incorrect" (Codex). — [rubric](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)
  - "Ready to merge? Yes/No/With fixes" (superpowers). — [template](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md)
  - "Approved / Request Changes" (Gemini Gm1). — [code-reviewer](https://github.com/google-gemini/gemini-cli/blob/main/.gemini/skills/code-reviewer/SKILL.md)
- Empty-result handling:
  - "No issues found. Checked for bugs and CLAUDE.md compliance." (Anthropic). — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
  - "`No findings.` Do not invent a finding" (Codex). — [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)
  - "No issues found. Code looks clean and ready to merge." (Gemini). — [code-review.toml](https://github.com/gemini-cli-extensions/code-review/blob/main/commands/code-review.toml)
- Project rules as review input: CLAUDE.md scoped by path (Anthropic), AGENTS.md precedence with mandatory citation of the rule's line range (Codex),
  and `REVIEW.md` from the default branch only, never from the PR under review (Claude Code managed review). — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md); [rubric](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md); [code-review docs](https://code.claude.com/docs/en/code-review)

### Inferences
- A portable `shade-kit-review` can borrow the following parts:
  - **Scope**: merge-base diff.
  - **Context**: 1-hop callers/callees + tests, with an option to also read related project artifacts such as spec and plan, as superpowers does with
    `[PLAN_OR_REQUIREMENTS]`.
  - **Inclusion test**: the Codex 8 criteria, or the 5-criterion short form from `review-agent`.
  - **Verification**: each finding needs a demonstrable scenario and a `file:line`; check callers/guards/tests and drop refuted ones.
  - **Severity**: one scheme with defined meanings.
  - **Pre-existing defects**: label them separately instead of silently dropping them.
  - **Declined to judge** list.
  - **Coverage/limits statement**.
  - **Explicit empty result** and **overall verdict**.
- A machine-readable output (the Codex JSON schema) helps when a calling step skill must decide pass/fail. The human-readable markdown form fits a
  conversation report. A step skill that loads the helper could ask for both.
- Since the review may load a project's own instruction files, the Claude Code docs and awesome-copilot point to an injection/governance risk: review rules
  read from the change under review can weaken the review. This matters for shade-kit, which treats `request.md` as data (P5).

### Gaps
- No vendor publishes measured false-positive rates for their verification passes. The only quantitative data found is OpenAI's rule-guided
  recall (98% vs 58.3%) on their own eval.
- I did not read the Trail of Bits `methodology.md`/`reporting.md` reference files, so their report template is not captured.

## Are there cross-agent (Claude Code + Copilot CLI + Codex CLI) review skills based on the open Agent Skills standard?

### Takeaway
Yes, in format. Most of the catalogued SKILL.md files use only `name` + `description` frontmatter and are therefore loadable by any
Agent-Skills-compatible agent. I found no review skill that explicitly targets and documents all three agents (Claude Code, Copilot
CLI, Codex CLI) from one source. The closest are the Codex `review-agent` sample (agent-neutral body), addyosmani/agent-skills (one
source with Claude and Gemini command wrappers), and Trail of Bits (SKILL.md + `agents/openai.yaml` sidecars for Codex).

### Cited Findings
- The Agent Skills spec requires only `name` (1–64 chars, lowercase/digits/hyphens, "Must match the parent directory name") and `description`
  (≤1024 chars, "what the skill does and when to use it"). It also defines `license`, `compatibility` (≤500 chars, e.g. "Designed for Claude Code (or
  similar products)"), `metadata` (string→string), and `allowed-tools` ("Space-separated string … Experimental. Support for this field may vary
  between agent implementations"). — [Agent Skills specification](https://agentskills.io/specification)
- GitHub's own review skill points at the spec and enforces it: "use the Agent Skills specification for `SKILL.md` structure … `metadata` must
  map strings to strings, and `allowed-tools` must be a space-separated string, not a sequence." — [awesome-copilot code-review SKILL.md](https://github.com/github/awesome-copilot/blob/main/.github/skills/code-review/SKILL.md)
- Copilot code review picks up skills from `.github/skills/`, e.g. "Review-focused skills such as `code-review` can be used automatically when relevant." — [Copilot code review concepts](https://docs.github.com/en/copilot/concepts/agents/code-review)
- Codex ships Agent-Skills-format samples (`review-agent` has frontmatter `name` and `description` only). Curated Codex skills add an `agents/openai.yaml` sidecar
  (e.g. `skills/.curated/security-best-practices/agents/openai.yaml`). — [review-agent SKILL.md](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md); [openai/skills tree](https://github.com/openai/skills/tree/main/skills/.curated/security-best-practices)
- Trail of Bits skills include `agents/openai.yaml` next to SKILL.md (e.g. `agentic-actions-auditor`). Its repo also runs Codex review in CI
  (`.github/codex/review.md`, `.github/workflows/codex-review.yml`). — [trailofbits/skills tree](https://github.com/trailofbits/skills/tree/main/plugins/agentic-actions-auditor/skills/agentic-actions-auditor)
- addyosmani/agent-skills keeps one skill source and per-agent command wrappers (`.claude/commands/review.md`, `.gemini/commands/review.toml`,
  `commands/review.toml`). — [addyosmani/agent-skills tree](https://github.com/addyosmani/agent-skills/tree/main/.claude/commands)
- Several Claude-only features show up in otherwise portable files, which reduces portability:
  - `allowed-tools: Workflow AskUserQuestion Bash Read` in Trail of Bits `c-review`. — [c-review](https://github.com/trailofbits/skills/blob/main/plugins/c-review/skills/c-review/SKILL.md)
  - `user-invokable: false` in Gemini `code-review-commons`. — [commons](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md)
  - `mode: subagent` / `user-invocable: false` in Copilot `gem-reviewer`. — [gem-reviewer](https://github.com/github/awesome-copilot/blob/main/agents/gem-reviewer.agent.md)
  - Model names (haiku/sonnet/opus) in Anthropic `/code-review`. — [code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)
- Built-in commands collide with the name `code-review`: Claude Code's bundled `/code-review` (alias `/review`) can be replaced by a project skill named `code-review`. Codex
  CLI and Copilot CLI both have a built-in `/review`. — [code-review-local docs](https://code.claude.com/docs/en/code-review-local); [Codex CLI docs](https://learn.chatgpt.com/docs/codex/cli); [Copilot CLI docs](https://docs.github.com/en/copilot/how-tos/copilot-cli/use-copilot-cli/agentic-code-review)

### Inferences
- A prefixed name like `shade-kit-review` avoids the built-in `/review` and `/code-review` collisions in all three agents.
- To stay portable, keep the frontmatter to `name` + `description` (optionally `license`/`compatibility`). Express parallel or verifying subagents as
  "if your agent supports subagents" with per-agent notes instead of model names or the Workflow/Task tool. Encode the verification pass as
  instructions the main agent can run itself (Codex `review-agent` style) when subagents are unavailable.
- A review helper that is loaded by other skills should, like Codex `review-agent` and superpowers' template, forbid nested reviewer delegation
  unless the caller asks for it, and receive its inputs (scope, base ref, spec/plan paths) from the caller.

### Gaps
- No public review skill documents tested behavior across Claude Code, Copilot CLI, and Codex CLI together. Whether Copilot CLI auto-loads
  user-level skills during its built-in `/review` is not documented on the pages I read.
- I found no adoption data for agentskills.io-based review skills specifically (agentskills/agentskills repo: 28k stars, Apache-2.0, but
  that covers the spec, not review skills).
