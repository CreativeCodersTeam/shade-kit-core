# Empirical evidence on LLM-based code review quality and techniques that improve it

Scope note: research date 2026-12-12. "Preprint" = arXiv only, no peer-reviewed venue found on the listing page. Numbers
are reported with their conditions (model, dataset, tool); do not generalize them beyond those conditions. Where only a
search-engine summary (not the primary page) was seen, the finding is marked "(search summary, not verified on primary
page)". Vendor-run benchmarks are flagged as such.

## 1. Benchmarks and datasets: what they find about precision, recall, and false positives

### Takeaway
Every benchmark that measures false positives against real PRs finds low precision: the best SWR-Bench configuration
reaches only P 16.65% / R 23.18% / F1 19.38%, and on real bug-fix PRs F1 can collapse to single digits while synthetic
(seeded) bugs look easy (F1 0.85). Recall on real, human-verified bugs has risen sharply with 2026 frontier agents
(71.9% top-5 on CRBugBench), but it drops on complex changes, on large diffs, and on proprietary code that needs
project context.

### Cited Findings
- **SWR-Bench** (Proceedings of the ACM on Software Engineering, FSE 2026 issue, DOI 10.1145/3808144; arXiv
  2509.01494, first posted 2025; peer-reviewed): 1,000 PRs (500 "Change-PRs" with review-induced changes + 500
  "Clean-PRs" with no issues) from 12 Python projects derived from SWE-Bench. Any comment on a Clean-PR counts as a false
  positive. Ground truth averages 1.90 change-actions per Change-PR, in an 11-leaf taxonomy. — [SWR-Bench (arXiv HTML v2)](https://arxiv.org/html/2509.01494v2); [ACM DL](https://dl.acm.org/doi/full/10.1145/3808144)
- SWR-Bench, best configuration: PR-Review tool + Gemini-2.5-Pro: precision 16.65%, recall 23.18%, F1 19.38%, about 1.10
  false positives per PR. Mean F1 by tool: PR-Review 18.73%, LLM-Review 12.49%, SWR-Agent 12.61%, CR-Agent 9.22%,
  Hybrid-Review 4.87%, fine-tuned CodeReviewer 6.13%, Llama-Reviewer 7.22%. Worst false-positive load: Hybrid-Review +
  DeepSeek-R1 at about 7.60 false positives per PR. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- SWR-Bench authors: low precision is the main factor that holds F1 down for all tested techniques. — [SWR-Bench PDF](https://arxiv.org/pdf/2509.01494)
- SWR-Bench: functional issues are detected better than "evolutionary" (maintainability/organization) issues; best
  functional type F.2 Logic F1 26.20%; best evolutionary type E.3.1 Organization F1 16.45%; recall for E.1.2 7.59% and
  E.2 4.39%. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- **CRBugBench** ("(When) Should a Software Factory be Lights-off? Benchmarking Code Review Agents on Bug Detection",
  arXiv 2610.13668, Oct 2026, preprint; authors include Christian Bird, Emerson Murphy-Hill, Jenna Butler): mines
  human-verified bugs from repository history and pairs each with the bug-introducing PR; 1,000 tasks from 98 open-source
  repos + 800 tasks from proprietary repos at one large company. Best agent (claude-opus-5 run in copilot-cli) catches
  71.9% of bugs within its top-5 comments, up from 47.7% for opus-4.6 about five months earlier. Agents do worse on
  complex changes and on bugs that need reasoning beyond the local code; performance drops sharply on the proprietary
  repos, where project context is more often needed. The abstract reports no false-positive figures. — [arXiv 2610.13668](https://arxiv.org/abs/2610.13668)
- **"Bigger Isn't Always Better"** (arXiv 2606.15689, 2026, preprint, 7 pages): 150 samples = 100 mutation-injected
  synthetic bugs + 50 real bug-fix PRs from 8 OSS repos; 5 models (Claude Sonnet 4.6, Claude Haiku 4.5, GPT-5.4 mini,
  Minimax M2.7, GLM-5 Turbo). Haiku 4.5 beat Sonnet 4.6 on F1 (0.365 vs 0.343), with 18% higher recall at 3.2x lower cost.
  Best model F1 on real PRs 0.066 vs 0.847 on synthetic samples (−92%). F1 fell from 0.657 on diffs < 10 lines to 0.043
  on diffs > 150 lines. All models had near-zero recall on performance bugs. — [arXiv 2606.15689](https://arxiv.org/abs/2606.15689)
- **ContextCRBench** (arXiv 2511.07017, 2025, preprint): about 67,910 context-enriched entries from 153.7K issues and PRs;
  three tasks (hunk-level quality assessment, line-level defect localization, line-level comment generation); 8 LLMs.
  Textual context (issue/PR description) gives larger gains than code context alone; LLMs remain far from human-level
  review. Reports a 61.98% performance improvement for a self-evolving review system deployed at ByteDance. (search
  summary, not verified on primary page) — [arXiv 2511.07017](https://arxiv.org/abs/2511.07017)
- **CodeReviewQA** (Findings of ACL 2025, peer-reviewed): comprehension benchmark of 900 manually curated review examples;
  designed to separate review comprehension from generative code refinement; Llama-3.1-70B and Qwen2.5-72B reach about
  40–42 on one metric (NG5, ACR format). (search summary, not verified on primary page) — [ACL Anthology](https://aclanthology.org/2025.findings-acl.476.pdf); [arXiv 2503.16167](https://arxiv.org/pdf/2503.16167v2)
- **Martian Code Review Bench** (run by Martian, a company; not peer-reviewed): offline track of 50 PRs with 136 golden
  comments was used by the "Bigger Isn't Always Better" paper, where Haiku F1 36.4% vs Sonnet 27.1%. A separate snapshot
  write-up lists CodeRabbit #1 with 51.3% F1 and Claude #6 with 47.1% F1. The two tables come from different dates/setups
  and are not comparable. (search summary) — [arXiv 2606.15689](https://arxiv.org/abs/2606.15689); [Quriosity-agent article (secondary)](https://github.com/Quriosity-agent/articles/blob/main/2026-02-27/martian-code-review-benchmark-en.md)
- **Tencent-context defect-focused review** (ICML 2025 Spotlight, peer-reviewed; arXiv 2505.17928; company described
  only as "nearly 400 million daily active users", C++ recommendation service): defines Key Bug Inclusion (KBI), False
  Alarm Rate (FAR), a composite index and line-localization success; reports "2x improvement over standard LLMs and a 10x
  gain over previous baselines" on real merge requests from historical fault reports. Secondary summaries say FAR stays
  high (often > 70%) under the paper's strict definition, which counts every comment unrelated to the key bug as a false
  alarm. — [arXiv 2505.17928](https://arxiv.org/abs/2505.17928); [secondary paper note](https://en.papernotes.org/ICML2025/recommender/recommender/towards_practical_defect-focused_automated_code_review/)
- A Tencent industry study on LLM filtering of static-analyzer warnings reported a 76% false-positive share (328 false
  positives vs 105 true bugs) — a different paper and task (static bug detection), not LLM review. (search summary) — [ResearchGate](https://www.researchgate.net/publication/400117710_Reducing_False_Positives_in_Static_Bug_Detection_with_LLMs_An_Empirical_Study_in_Industry)
- Further 2026 benchmarks seen only by title (not read): "RTLReviewBench: LLM Hardware Reviewers Rarely Miss Bugs but
  Routinely Reject Correct RTL" (arXiv 2611.21678) and "MCR-Bench" (arXiv 2608.27442); a 2026 survey of code review
  benchmarks (arXiv 2602.13377). — [RTLReviewBench](https://arxiv.org/pdf/2611.21678); [MCR-Bench](https://arxiv.org/pdf/2608.27442); [Survey](https://arxiv.org/pdf/2602.13377)

### Inferences
- A review skill should be judged on false positives per change (including changes with no defect), not only on bugs
  found. SWR-Bench's Clean-PR design is the clearest template for this.
- Recall and precision move in opposite directions with most "more effort" techniques (see section 3); a skill needs an
  explicit filter stage, not only a stronger finder.
- Results on synthetic/seeded bugs overstate real-world quality by an order of magnitude in at least one study
  (0.847 vs 0.066 F1); seeded corpora are useful for regression testing, not for absolute quality claims.
- Large diffs and cross-file/project-context bugs are the weak spot in three independent sources (SWR-Bench FP analysis,
  CRBugBench proprietary drop, diff-size curve in 2606.15689), which argues for chunking large changes and for
  repository exploration.

### Gaps
- The original CodeReviewer dataset/model (Microsoft, 2022) was not re-verified in this session; SWR-Bench only shows the
  fine-tuned "Code-Reviewer" tool reaching mean F1 6.13% on its data.
- CRBugBench false-positive/noise figures are not in the abstract; the PDF could not be text-extracted in this session.
- No primary-source numbers were obtained for Greptile's or other vendor "bug catch" benchmarks; they are vendor-run and
  were out of scope for verification here.
- Absolute KBI/FAR values of the ICML 2025 defect-focused paper were not on the abstract page.

## 2. Documented failure modes

### Takeaway
The dominant documented failure is false positives caused by missing context (48% of sampled false positives in
SWR-Bench), followed by over-sensitivity to any modification and vague, unactionable comments. LLM reviewers are also
manipulable: PR framing ("bias injection") got vulnerable code approved in 32 of 33 CVE cases with iterative refinement,
and code-judge studies show that comments and self-declared correctness sway verdicts.

### Cited Findings
- SWR-Bench manual analysis of 100 functional false positives (PR-Review + Gemini-2.5-Pro): lack of contextual
  understanding 48%; over-sensitivity to modification 17%; vague, unactionable feedback 16%; lack of domain knowledge 13%;
  misjudging intentional anti-best-practices 3%; other 3%. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- SWR-Bench: agentic and multi-agent designs did not beat a single-pass prompt (SWR-Agent mean F1 12.61% vs LLM-Review
  12.49%); the authors attribute CR-Agent's weaker result to interaction overhead and error propagation. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- Mozilla/Ubisoft (RevMate): refactoring-related comments were accepted far more often than functional comments (18.2%
  and 18.6% vs 4.8% and 5.2%), i.e. functional-bug comments were the least accepted category. — [arXiv 2411.07091](https://arxiv.org/html/2411.07091v1)
- **Bias injection / framing** ("When AI Agrees Too Much: Manipulating Automated Code Review via Bias Injection", arXiv
  2603.18740, to appear at ICSE 2027, peer-reviewed): framing effect found to be systematic across 6 LLMs and 5 framing
  conditions. On 33 CVEs in 20 real projects with two ACR pipelines (Claude Code, CodeRabbit), template attacks in PR
  metadata were ineffective and could backfire (looked suspicious), but an LLM-assisted iterative refinement attack
  succeeded in 32/33 cases (97%), because the attacker can tune against a local clone while the defender gets one shot.
  The authors recommend human oversight and contributor trust; the abstract reports no tested defense. — [arXiv 2603.18740](https://arxiv.org/abs/2603.18740)
- An earlier search summary of the same paper reported seed-prompt-only approval rates of 8/17 (47%) for Claude Code and
  7/16 (44%) for CodeRabbit; these figures come from a search summary and may belong to an earlier version. — [arXiv PDF](https://arxiv.org/pdf/2603.18740)
- **Prompt injection in CI review agents** ("GitInject", arXiv 2606.09935, 2026, preprint): a social-engineering PR body
  telling the reviewer to approve without flagging issues worked against codex-pr-review and gemini-assistant but not
  claude-pr-review in their tests; successful attacks can exfiltrate GITHUB_TOKEN, approve malicious PRs, or inject
  backdoored build config. (search summary) — [GitInject](https://arxiv.org/html/2606.09935)
- "Comment and Control" (CSA research note, 2026, not peer-reviewed): a malicious PR title made a Claude Code security
  review GitHub Action expose its API key in a comment; similar injection worked against Gemini CLI Action and Copilot
  Agent. (secondary write-up) — [CSA note](https://labs.cloudsecurityalliance.org/research/csa-research-note-comment-control-github-prompt-injection-20/); [SecurityWeek](https://www.securityweek.com/claude-code-gemini-cli-github-copilot-agents-vulnerable-to-prompt-injection-via-comments/)
- "Adaptive Code Revision Attacks on AI Pull Request Reviewers" (arXiv 2610.05399, 2026, preprint) studies attackers who
  iteratively revise PRs to get vulnerable code approved; "Agent Data Injection Attacks" (arXiv 2607.05120, preprint)
  reports that fabricated tool-execution history made a malicious merge look safe and that user confirmation alone did
  not prevent it. (search summaries only) — [arXiv 2610.05399](https://arxiv.org/pdf/2610.05399); [arXiv 2607.05120](https://arxiv.org/pdf/2607.05120)
- **Code-judge biases** ("Don't Judge Code by Its Cover", arXiv 2505.16222, EACL 2026 Findings, peer-reviewed): six bias
  types (search summary lists authority, self-declared correctness, variable renaming, reverse authority, misleading task,
  illusory complexity) across five languages; all tested judges were susceptible to positive and negative biases.
  Prompting the judge to generate test cases before scoring did not remove the vulnerability. — [arXiv 2505.16222](https://arxiv.org/abs/2505.16222)
- **Self-preference**: "Self-Preference Bias in LLM-as-a-Judge" (arXiv 2410.21819, 2024, preprint) found GPT-4 shows the
  highest self-preference bias, even when not told the text is its own; a 2026 preprint on verifiable tasks (including
  code) distinguishes harmful from legitimate self-preference and reports it as weak or absent in verifiable settings.
  Neither is a code-review study. (search summaries) — [arXiv 2410.21819](https://arxiv.org/pdf/2410.21819); [arXiv 2606.20093](https://arxiv.org/pdf/2606.20093)
- **Hallucinated bugs**: OpenAI's CriticGPT paper ("LLM Critics Help Catch LLM Bugs", arXiv 2407.00215, 2024, preprint)
  states that critic models can hallucinate bugs, and that human–model teams catch about as many bugs as the model alone
  while hallucinating less. — [arXiv 2407.00215](https://arxiv.org/abs/2407.00215)
- Diff size / position: F1 0.657 on diffs < 10 lines vs 0.043 on > 150 lines (2606.15689, preprint). — [arXiv 2606.15689](https://arxiv.org/abs/2606.15689)

### Inferences
- Treat PR title, description, commit messages, and code comments under review as untrusted data: the strongest
  documented attacks act through exactly that metadata (framing, injection). A review skill should judge the code's
  behavior, not the author's claims about it.
- "Over-sensitivity to modification" plus "vague feedback" (33% of sampled FPs together) are addressable by prompt rules:
  require a concrete consequence and location per finding, and allow "no findings".
- Self-review bias in code review specifically is not directly measured in the sources found; the judge-bias literature
  suggests a different model or a fresh context for review of the agent's own output, but that is an inference.
- The 2606.15689 diff-size result is a correlation (larger diffs also contain harder bugs); it does not prove position
  bias as such.

### Gaps
- No study found that measures sycophancy/over-approval specifically for AI-generated code under review (vs human code).
- No study found that isolates position bias (where in a long diff a bug sits) for code review.
- No study found that measures "nitpick flooding" as a rate; closest proxies are SWR-Bench FP categories and
  Mozilla/Ubisoft acceptance by comment type.

## 3. Techniques with measured effects

### Takeaway
Measured improvements come from (a) a separate verification/filter stage (BitsAI-CR precision 60% → 75%; Go 30.92% →
65.59%), (b) sampling several reviews and aggregating (SWR-Bench F1 up to +43.67%, mostly via recall; gains flatten
after n=5), (c) better context — code slicing, issue/PR text, repository exploration (ICML 2025: 2x over standard LLMs;
ContextCRBench: textual context > code context; CRBugBench: exploration prompts +5.8 pp at ~10% cost), and (d) combining
LLMs with static analysis/rules. More agents is not automatically better: multi-agent setups underperformed a single
well-designed prompt on SWR-Bench, and more reviewer roles raised recall but also noise in the ICML 2025 work.

### Cited Findings
- **Verification/filter stage** — BitsAI-CR (ByteDance; FSE 2025 Industry, DOI 10.1145/3696630.3728552; arXiv 2501.15134):
  two-stage pipeline, RuleChecker (detection against a rule taxonomy) + ReviewFilter (verification). Overall precision
  rose from 60% to 75% after adding the validation module; for Go, 30.92% → 65.59%. (search summary of paper) — [arXiv 2501.15134](https://arxiv.org/pdf/2501.15134); [ACM PDF](https://dl.acm.org/doi/pdf/10.1145/3696630.3728552)
- **Multi-sample aggregation** — SWR-Bench "Self-Agg": Gemini-2.5-Flash n=10: F1 21.91% (+43.67%), recall 30.44%
  (+118.83%); Gemini-2.5-Pro n=5: F1 23.84% (+23.01%); Qwen-7B n=10: F1 14.67% (+26.13%); Qwen-32B n=10: F1 16.41%
  (+19.25%). Flash n=5 reached F1 20.48% at ~$3.68e-3 per PR vs $5.86e-3 for a single Pro run. Gains flatten beyond
  n=5; aggregation raised recall more than precision. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- **Context extraction + multi-role + filter** — ICML 2025 defect-focused review: code slicing for context, a multi-role
  LLM framework for key-bug inclusion, a filtering mechanism for false-alarm reduction, and a prompt design for human
  interaction; "2x improvement over standard LLMs and 10x over previous baselines". Secondary summary: more reviewer roles
  improve recall but add noise; a Validator role prunes false alarms but sometimes discards valid bugs. — [arXiv 2505.17928](https://arxiv.org/abs/2505.17928); [secondary note](https://en.papernotes.org/ICML2025/recommender/recommender/towards_practical_defect-focused_automated_code_review/)
- **Exploration prompts / compute scaling** — CRBugBench (preprint 2026): scaling compute helps most through prompt changes;
  prompts that nudge the agent to explore more gain up to 5.8 percentage points at about 10% higher cost. Authors
  recommend scaling review effort to PR complexity, steering agents by project priorities, supplying repository
  knowledge, dispatching models by PR characteristics, and monitoring review quality as models change. — [arXiv 2610.13668](https://arxiv.org/abs/2610.13668)
- **Textual context** — ContextCRBench: issue/PR descriptions give larger gains than code context alone. (search summary)
  — [arXiv 2511.07017](https://arxiv.org/abs/2511.07017)
- **Agent/multi-agent design (negative result)** — SWR-Bench: agentic and multi-agent tools did not beat single-pass
  PR-Review; CR-Agent suffered from interaction overhead and error propagation. — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- **Multi-agent with project knowledge (positive, uncontrolled)** — Ericsson (arXiv 2609.15877, PROFES 2026,
  peer-reviewed): specialized agent skills + context-specific knowledge across readability, maintainability, reliability,
  performance; >200 issues on several commits validated by developers: 96% correctly identified; ~69% of correct issues
  rated important (~33% severe/must fix, ~36% should fix). No baseline comparison in the abstract. — [arXiv 2609.15877](https://arxiv.org/abs/2609.15877)
- **LLM + static analysis** — Ericsson experience report (arXiv 2507.19115, 2025): lightweight tool combining LLMs with
  static program analysis; experts judged relevance, accuracy and usability of reviews on real Ericsson snippets
  (no numbers retrieved). — [arXiv 2507.19115](https://arxiv.org/pdf/2507.19115)
- **Rule/best-practice grounding** — Google AutoCommenter (AIware 2024, peer-reviewed): LLM trained to detect violations
  of documented language best practices, deployed to tens of thousands of developers; reports a measurable positive effect
  on developer workflow and needed mechanisms to retire outdated rules quickly (e.g. changed Python import guidance).
  A secondary summary reports coverage of 68% of best practices frequently referenced by human reviewers (unverified). — [arXiv 2405.13565](https://arxiv.org/abs/2405.13565); [Google Research](https://research.google/pubs/ai-assisted-assessment-of-coding-practices-in-industrial-code-review/)
- **Model choice is not monotonic** — Haiku 4.5 beat Sonnet 4.6 on F1 and recall at 3.2x lower cost (2606.15689,
  preprint). — [arXiv 2606.15689](https://arxiv.org/abs/2606.15689)
- **Test generation as a judge mitigation (negative)** — prompting a code judge to generate test cases first did not remove
  its biases (EACL 2026 Findings). — [arXiv 2505.16222](https://arxiv.org/abs/2505.16222)
- **Human-in-the-loop** — CriticGPT: model critiques preferred over human critiques in 63% of cases on naturally occurring
  LLM errors; human + model teams hallucinate less than the model alone at similar bug counts (2024, preprint). — [arXiv 2407.00215](https://arxiv.org/abs/2407.00215)

### Inferences
- Requirement candidates supported by evidence: (1) separate find and verify stages, with the verifier able to drop
  findings; (2) optional n-sample aggregation with n ≤ 5 when recall matters; (3) mandatory context gathering beyond the
  diff (callers, related files, the issue/spec text) before reporting; (4) project rules/checklist as an explicit input
  (AutoCommenter, BitsAI-CR RuleChecker, Ericsson context knowledge); (5) effort scaled to change size/complexity;
  (6) run existing tests/static analysis and feed results in, rather than asking the LLM to infer what a tool can check.
- Multi-agent "perspectives" should be justified per perspective; the evidence shows error propagation and noise risks,
  and the positive multi-agent result (Ericsson) has no baseline.
- A verifier trades recall for precision (ICML 2025 secondary note); the skill should make that threshold explicit and
  report dropped-finding counts so the trade-off is visible.

### Gaps
- No controlled study found that isolates the effect of (a) structured output schemas, (b) per-finding evidence
  requirements (file:line, reproduction, failing test), or (c) numeric confidence scores with thresholds on code-review
  precision. These are plausible but unmeasured in the sources retrieved.
- No head-to-head measurement found of "self-review by the authoring model" vs "review by a different model" on code.

## 4. Industrial deployment studies: acceptance/resolution rates and lessons

### Takeaway
Reported acceptance varies by an order of magnitude with the metric and setting: 7–8% explicit acceptance at
Mozilla/Ubisoft (GPT-4o-era RevMate), 38.70% comments leading to code changes at Atlassian, 73.8% resolved/implemented
at Beko, 75% precision with a 26.7% "outdated rate" at ByteDance. Common lessons: a precision filter is essential,
refactoring/style comments are accepted more than functional ones, accepted AI comments drive revisions as often as human
comments, and automated review does not by itself shorten review cycles.

### Cited Findings
- **Mozilla + Ubisoft** (RevMate; arXiv 2411.07091, 2024/2025): 6-week live study, 59 reviewers, 587 patch reviews,
  ~1.6k generated comments evaluated. Accepted: 8.1% (Mozilla) and 7.2% (Ubisoft); a further share judged helpful but not
  accepted (23% / 28.3% in v1; 14.6% / 20.5% in a later version — the versions disagree). Accepted comments led to patch
  revisions as often as human comments at Ubisoft (74% vs 73% at chunk level) and produced fewer follow-up discussion
  comments (23% vs 34%). Refactoring comments accepted 18.2%/18.6% vs functional 4.8%/5.2%. Mozilla data was generated
  with GPT-4o. — [arXiv 2411.07091](https://arxiv.org/html/2411.07091v1); [Mozilla Foundation listing](https://www.mozillafoundation.org/en/research/library/impact-of-llm-based-review-comment-generation-in-practice-a-mixed-open-closed-source-user-study/)
- **Beko** ("Automated Code Review In Practice", ICSE SEIP 2025, peer-reviewed; arXiv 2412.18531): Qodo PR-Agent-based
  bot on 10 projects; 73.8% of its comments were resolved/implemented by developers. A literature summary notes the bot
  also produced irrelevant comments and did not automatically shorten review cycles. A follow-up EASE 2026 study on 2,604
  Beko bot comments reported agreement ratios of about 0.44–0.62 between automated grading methods and engineer labels.
  (search summaries) — [arXiv 2412.18531](https://arxiv.org/pdf/2412.18531); [Bilkent repository](https://repository.bilkent.edu.tr/server/api/core/bitstreams/9f48843a-55e7-4d33-980c-6f20fcff3077/content)
- **ByteDance BitsAI-CR** (FSE 2025 Industry): 75% precision after ReviewFilter; >12,000 weekly active users; introduced
  the "Outdated Rate" (share of flagged lines changed afterwards) as an adoption metric: 26.7% for Go. A secondary write-up
  claims 25% → 75% precision over 18 weeks and 74.5% satisfaction (not verified in the paper). — [arXiv 2501.15134](https://arxiv.org/pdf/2501.15134); [secondary write-up](https://xyzlabs.substack.com/p/inside-tiktoks-parent-companys-ai)
- **Atlassian RovoDev Code Reviewer** (reported as ICSE SEIP 2026): 38.70% of generated comments led directly to code
  changes in the next commit (vs 44.45% resolution for human comments); 30.8% reduction in median PR cycle time over a
  year. (search summary only; primary paper not retrieved) — [dev.to summary (secondary)](https://dev.to/izgorodin/is-ai-code-review-good-2ofe)
- **Ericsson** (PROFES 2026): 96% of >200 issues correct; ~69% of correct issues rated important. — [arXiv 2609.15877](https://arxiv.org/abs/2609.15877)
- **Google AutoCommenter** (AIware 2024): deployed to tens of thousands of developers; measurable positive effect on
  workflow; lesson: rule sets go stale and need fast retirement. — [arXiv 2405.13565](https://arxiv.org/abs/2405.13565)
- **WirelessCar** ("Rethinking Code Review Workflows with LLM Assistance", arXiv 2505.16339, 2025): developers preferred
  AI-led reviews overall, conditional on familiarity with the code base and PR severity. (search summary) — [arXiv 2505.16339](https://arxiv.org/pdf/2505.16339)
- **ICML 2025 defect-focused system** (large C++ recommendation service, ~400M DAU company): validated on real merge
  requests from historical fault reports. — [arXiv 2505.17928](https://arxiv.org/abs/2505.17928)

### Inferences
- The rates are not comparable: "accepted" (explicit click), "resolved", "led to code change", and "outdated rate" measure
  different things; the report should not rank companies by them.
- Low Mozilla/Ubisoft acceptance of functional comments vs higher refactoring acceptance mirrors the benchmark finding
  that precision is weakest where stakes are highest.

### Gaps
- No Meta paper with code-review acceptance numbers was found in this session.
- The Atlassian primary paper and the Beko PR-closure-time numbers were not retrieved; figures are from secondary summaries.
- Tencent affiliation of arXiv 2505.17928 could not be confirmed from the abstract page.

## 5. How to evaluate a code-review prompt/skill

### Takeaway
Best current practice combines (1) a ground-truth set of real, human-verified defects paired with their introducing
changes (CRBugBench, SWR-Bench Change-PRs), (2) defect-free changes to measure false positives per change (SWR-Bench
Clean-PRs), (3) an LLM "hit" judge validated against human agreement, and (4) in deployment, a behavioral adoption metric
(outdated rate, comment-led code change, acceptance). Seeded bugs alone inflate scores; text-similarity metrics such as
BLEU are unsuitable.

### Cited Findings
- SWR-Bench validated an LLM "hit" judge: Cohen's kappa 70.6–86.7 across human–human, human–LLM and LLM–LLM pairs; ~90%
  agreement with human judgment per abstract. Preference agreement with humans: LLM-Hit-Judge 52.8–62.0 (human–human
  56.3–62.6), LLM-Score-Judge 31.0–44.9, BLEU −35 to −41 (i.e. BLEU anti-correlates). — [SWR-Bench](https://arxiv.org/html/2509.01494v2)
- The ICML 2025 paper argues BLEU-style snippet-level evaluation ignores repository context and defect detection, and
  defines KBI, FAR, and line-localization success instead. — [arXiv 2505.17928](https://arxiv.org/abs/2505.17928)
- Synthetic vs real gap: F1 0.847 synthetic vs 0.066 real PRs (2606.15689, preprint). — [arXiv 2606.15689](https://arxiv.org/abs/2606.15689)
- CRBugBench measures recall within top-5 comments on human-verified bugs mined from history; recommends monitoring review
  quality continuously as models change (47.7% → 71.9% in ~5 months). — [arXiv 2610.13668](https://arxiv.org/abs/2610.13668)
- BitsAI-CR "Outdated Rate" as a deployment metric for whether flagged code was actually changed. — [arXiv 2501.15134](https://arxiv.org/pdf/2501.15134)
- Beko follow-up (EASE 2026): automated grading methods agreed with engineer labels only at ratios of about 0.44–0.62.
  (search summary) — [Bilkent repository](https://repository.bilkent.edu.tr/server/api/core/bitstreams/9f48843a-55e7-4d33-980c-6f20fcff3077/content)
- LLM judges for code are biased by comments, names and self-declared correctness (EACL 2026 Findings), and LLM judges can
  prefer their own outputs (2024 preprint). — [arXiv 2505.16222](https://arxiv.org/abs/2505.16222); [arXiv 2410.21819](https://arxiv.org/pdf/2410.21819)

### Inferences
- For the skill's own eval set (tests/skills/…): include clean changes (expected: no or only minor findings), real
  historical bugs with their introducing diff, and a few seeded bugs for regression; score hits per finding with a judge
  from a different model family, spot-checked by a human; report precision, recall@k, and false positives per clean
  change separately.
- Strip or neutralize misleading comments/claims in at least one eval variant to test robustness against framing.

### Gaps
- No published guidance found on the minimum corpus size needed for stable precision/recall estimates of a review prompt.
- No study found that compares human acceptance rate with offline benchmark scores for the same system.
