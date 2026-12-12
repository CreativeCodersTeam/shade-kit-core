# Human Code-Review Practices and Standards (content basis for a code-review skill)

Scope: established human review practice and its evidence base. AI/LLM review tools are out of scope (covered by other researchers). Research date: 2026-12-12. Tool-call budget reached; open points are listed under Gaps.

## Q1: What does Google's Engineering Practices guide prescribe?

### Takeaway
Google's guide sets one approval bar, the "overall code health" bar: approve a change once it definitely improves the codebase, even if it is not perfect. It gives an ordered reading strategy (broad view, then the core files, then the rest), a 13-item list of what to look at with design first, and a rule to label how severe each comment is ("Nit:", "Optional/Consider:", "FYI:") so that authors know which comments they must address.

### Cited Findings
**Standard of review**
- Senior principle: "reviewers should favor approving a CL once it is in a state where it definitely improves the overall code health of the system being worked on, even if the CL isn't perfect." Reviewers may still reject a change whose functionality they do not want in the system, even if it is well designed. — [Google eng-practices: The Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)
- "there is no such thing as 'perfect' code—there is only *better* code." — [Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)
- "Technical facts and data overrule opinions and personal preferences." The style guide is the absolute authority on style. Style points it does not cover are personal preference. If the author shows that several approaches are equally valid, the reviewer should accept the author's choice. Otherwise, standard software-design principles decide. — [Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)
- Conflicts: first try to reach consensus; if that fails, escalate (team discussion, tech lead, maintainer, eng manager). "Don't let a CL sit around because the author and the reviewer can't come to an agreement." — [Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)
- Mentoring comments are welcome. If they are not needed to meet the standard, prefix them with "Nit:" or otherwise mark them optional. — [Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)

**What to look for (dimensions, in the guide's order)**
1. Design: "The most important thing to cover in a review is the overall design of the CL." Do the parts fit together? Does the change belong in this codebase or in a library? — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
2. Functionality: "Does this CL do what the developer intended?" Is that good for users (end users and the developers who will use the code)? Think about edge cases, concurrency problems (deadlocks, race conditions) and UI changes. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
3. Complexity: "'Too complex' usually means 'can't be understood quickly by code readers.'" Check this at the level of lines, functions and classes. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
4. Over-engineering: watch for generality that is not needed yet; developers should "solve the problem they know needs to be solved *now*." — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
5. Tests: ask for unit, integration or end-to-end tests that fit the change. "Tests do not test themselves… a human must ensure that tests are valid." Check that the tests would fail when the code breaks. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
6. Naming: a name should be long enough to say what the item is or does, and no longer than that. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
7. Comments: they should explain *why* code exists, not what it does. Check for stale TODOs. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
8. Style: follow the style guide. Prefix non-mandatory preferences with "Nit:". Do not block a change only for personal style. Large reformatting belongs in a separate CL. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
9. Consistency: the style guide wins where it applies. Otherwise match the surrounding code, and file a bug for any cleanup. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
10. Documentation: if the change affects how users build, test, use or release the code, the docs must change too. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
11. Every line: read every human-written line. If you cannot understand the code, ask the author to clarify it. If you are not qualified for a part (for example security or concurrency), make sure a qualified reviewer looks at it. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
12. Context: look at the whole file and the system around the change, not only the diff. "Don't accept CLs that degrade the code health of the system." — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
13. Good things: point out good practice too. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- Summary checklist from the same page: the design is sound; the functionality is good for users; UI changes are sensible; parallel code is safe; the code is no more complex than it needs to be; no speculative features; appropriate, well-designed unit tests; clear names; comments that are clear and mostly explain why; adequate documentation; the code follows the style guides. — [What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)

**Navigating a CL (reading order)**
- Step 1: get a broad view. Read the description and ask "Does this change even make sense?" If it should not exist, say so right away, give the reason, and suggest an alternative. — [Navigating a CL](https://google.github.io/eng-practices/review/reviewer/navigate.html)
- Step 2: review the main parts first, that is, the files with the most logical change. If you find a major design problem, comment on it immediately, before reviewing the rest, because the rest may be thrown away or rewritten. — [Navigating a CL](https://google.github.io/eng-practices/review/reviewer/navigate.html)
- Step 3: go through the remaining files in a sensible order without skipping any. Reading the tests first can help you understand what the change is meant to do. — [Navigating a CL](https://google.github.io/eng-practices/review/reviewer/navigate.html)

**Writing comments**
- Be courteous, and comment on the code, not the developer. Explain *why* (the best practice behind the comment, or how it improves code health). — [How to write code review comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- Guidance vs. pointing out problems: fixing the change is the author's job, so the reviewer need not design the solution. The reviewer balances naming the problem against giving direct suggestions or code. — [Comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- Severity labels: "Nit:" (minor, not required), "Optional (or Consider):" (a good idea, not required), "FYI:" (no action expected in this CL, may help later). Labels keep authors from treating every comment as mandatory. — [Comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- Explanations: if the code is hard to understand, ask the author to rewrite it more clearly. An explanation given only in the review tool does not help future readers. — [Comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- Praise specific good work and explain why it is good. — [Comments](https://google.github.io/eng-practices/review/reviewer/comments.html)

**Pushback / "clean it up later"**
- "experience shows that as more time passes after a developer writes the original CL, the less likely this clean up is to happen… usually unless the developer does the clean up immediately after the present CL, it never happens." "it is usually best to insist that the developer clean up their CL now." "Letting people 'clean things up later' is a common way for codebases to degenerate." — [Handling pushback](https://google.github.io/eng-practices/review/reviewer/pushback.html)
- If a CL adds new complexity, the complexity must be cleaned up before submission, except in an emergency. If the CL exposes problems that cannot be fixed now, the developer files a bug, assigns it to themselves, and optionally adds a TODO that references the bug. — [Handling pushback](https://google.github.io/eng-practices/review/reviewer/pushback.html)
- When an author pushes back, first consider whether they are right, since they often know the code better. If they are, drop the point. If they are not, explain your reasoning again and stay polite. — [Handling pushback](https://google.github.io/eng-practices/review/reviewer/pushback.html)

### Inferences
- The guide gives a ready-made order for a review skill: (1) does the change make sense and match its intent, (2) design of the core files, (3) every remaining line, (4) context beyond the diff. Finding a design blocker early justifies stopping before line-level comments.
- "Code health improvement, not perfection" is a decision rule a skill can encode directly. Severity labels separate blocking findings from optional ones, which keeps nits from blocking approval.
- An agent can apply "file a bug for problems outside this change; insist on cleanup of complexity this change adds" as a scope rule (see Q5).

### Gaps
- The "Speed of Code Reviews" page (one-business-day response target) was not fetched in this session, so the target is not verified here.

## Q2: What do empirical studies say about review effectiveness and the defects found?

### Takeaway
Developers say finding defects is their main reason for reviewing, but most review findings are maintainability ("evolvability") problems, not functional bugs: about 75% in Mäntylä & Lassenius (2009), and only about 15% of comments point to possible defects at Microsoft (secondary sources). Small reviews, slow reading and a reviewer who knows the code make reviews more effective. Larger changes get a smaller share of useful comments.

### Cited Findings
- **Bacchelli & Bird, ICSE 2013 (Microsoft).** Finding defects is the main motivation for review, but reviews find fewer defects than developers expect. Reviews also bring knowledge transfer, better team awareness and alternative solutions. Understanding the code and the change is the central challenge, and tools support it poorly. — [Microsoft Research: Expectations, Outcomes, and Challenges of Modern Code Review (ICSE 2013)](https://www.microsoft.com/en-us/research/publication/expectations-outcomes-and-challenges-of-modern-code-review/)
- **Mäntylä & Lassenius, IEEE TSE 35(3), 2009, pp. 430–448.** Defects from 9 industrial (C/C++) and 23 student (Java) reviews were classified. 75% of defects found "do not affect the visible functionality" and are evolvability defects (they make code harder to understand and modify). The authors conclude that review may be most valuable for long-lived software. — [Mäntylä: What Types of Defects Are Really Discovered in Code Reviews?](https://mmantyla.github.io/wiki/What+Types+of+Defects+Are+Really+Discovered+in+Code+Reviews%253F.html)
  - Mäntylä's dissertation (as summarized in search results) reports that review after light functional testing finds about three times as many evolvability issues as functional defects. — [Mäntylä author page / search summary](https://mmantyla.github.io/wiki/What+Types+of+Defects+Are+Really+Discovered+in+Code+Reviews%253F.html) (not verified in full text)
  - A 2022 Empirical Software Engineering replication on three newer open-source projects also found that most review-induced changes concern evolvability. — [Springer EMSE 2022](https://link.springer.com/10.1007/s10664-022-10205-7) (seen as a search summary only)
  - Some later papers cite the number as 77%, not 75%. — [arXiv 2411.11401](https://arxiv.org/pdf/2411.11401) (not reconciled; treat 75% as the authors' own figure)
- **Czerwonka, Greiler & Tilford, ICSE 2015 (SEIP, short paper), "Code Reviews Do Not Find Bugs."** Microsoft data: only about 15% of reviewer comments point to a possible defect, and fewer point to a blocking one. Without prior exposure to the code under review, only about 33% of a reviewer's comments are useful to the author; this rises to about 67% by the third review of the same code. — [Microsoft Research page](https://www.microsoft.com/en-us/research/?p=168182); numbers via secondary summaries ([Entropic Thoughts](https://entropicthoughts.com/code-reviews-do-find-bugs)). A commentary argues that the 15% shows reviewers also comment on many other things, not that reviews find few defects. — [Entropic Thoughts](https://entropicthoughts.com/code-reviews-do-find-bugs)
- **Bosu, Greiler & Bird, MSR 2015, pp. 146–156, "Characteristics of Useful Code Reviews: An Empirical Study at Microsoft."** About 1.5 million comments from five Microsoft projects were classified. The share of useful comments rises sharply in a reviewer's first year and then plateaus. Larger changes (more files) get a lower share of useful comments. — [Microsoft Research abstract](https://www.microsoft.com/en-us/research/?p=168510)
  - As reported by Rahman, Roy & Kula: 34.5% of comments were not useful. A comment counted as "useful" if it triggered a code change within 1–10 lines of its location. Reviewers who had authored or reviewed the file before wrote more useful comments. Professional developers did not find clarification questions useful. — [Rahman, Roy & Kula, arXiv 1807.04485](https://ar5iv.labs.arxiv.org/html/1807.04485)
  - A slide deck by Greiler (Microsoft) lists "pointing out defects" as a trait of useful comments. — [Greiler, "On to code review: lessons learned at Microsoft"](https://www.slideshare.net/mgreiler/on-to-code-review-lessons-learned-at-microsoft)
- **Rahman, Roy & Kula (RevHelper study).** In their own data, 55.53% of comments were useful. Useful comments had a higher share of source-code tokens and were more conceptually similar to the changed code (median 0.24 vs 0.17). Non-useful comments had more stop words. — [arXiv 1807.04485](https://ar5iv.labs.arxiv.org/html/1807.04485)
- **Sadowski, Söderberg, Church, Sipko & Bacchelli, ICSE-SEIP 2018, "Modern Code Review: A Case Study at Google."** Method: 12 interviews, a survey with 44 respondents, and review logs of about 9 million reviewed changes. — [Google Research](https://research.google/pubs/modern-code-review-a-case-study-at-google/); [DOI 10.1145/3183519.3183525](https://www.doi.org/10.1145/3183519.3183525)
  - Secondary class slides report: median change size about 24 lines; about 90% of changes touch fewer than 10 files; median time to approval under 4 hours; usually one approver. — [UWaterloo course slides](https://plg.uwaterloo.ca/~migod/846/current/summaries/10-Youssef-GoogleCodeReview-slides.pdf) (secondary, not checked against the paper)
- **SmartBear / Cisco (vendor guidance; the underlying study is usually dated 2006).** Review 200–400 LOC at a time; beyond 400 LOC, finding defects gets worse. A 60–90 minute review of that size should find 70–90% of defects. Read fewer than 500 LOC per hour. Review for no more than about 60 minutes at a time. Authors should annotate the code before review. Use checklists. Have a process for fixing found defects. Do not use review defect counts in performance evaluations. Lightweight reviews take less than 20% of the time of formal inspections and find as many bugs. — [SmartBear: Best Practices for Peer Code Review](https://smartbear.com/learn/code-review/best-practices-for-peer-code-review/)

### Inferences
- A review skill should not present itself as mainly a bug finder. Evolvability (readability, structure, naming, documentation) is the largest category of real findings, so it deserves a full dimension. Functional and security defects remain the highest-severity class.
- Comment usefulness depends on concrete, code-anchored, actionable wording (code tokens, closeness to the changed code). Vague questions are rated less useful. This argues for findings with file:line anchors, a concrete problem and a suggested change, and against open-ended "why did you…?" questions unless something is truly unclear.
- "Reviewer familiarity raises usefulness" suggests the skill should build context first: read the spec, the surrounding files and the history before commenting (in line with Google's "Context" item and Bacchelli & Bird's "understanding is the main challenge").
- Size findings (200–400 LOC, more files means fewer useful comments) support telling the human when a change is too large to review well and suggesting a split or a review in parts.

### Gaps
- The full texts of Sadowski et al. 2018, Bosu et al. 2015 and Czerwonka et al. 2015 were not readable in this session (PDF extraction tools were not available). Their exact figures come from abstracts or secondary sources, as marked above.
- Sadowski et al.'s motivation categories (from memory: education, maintaining norms, gatekeeping, accident prevention, tracking history) are not verified here and should be checked against the paper before they are cited.
- The year and sample size of the SmartBear/Cisco study (often cited as 2,500 reviews, 3.2 million LOC, 2006) are not stated on the SmartBear page and are not verified here.

## Q3: Which comment conventions and severity schemes exist?

### Takeaway
Three established schemes stand out. Google's prefix labels (Nit/Optional/FYI) are minimal. Conventional Comments has a typed label plus blocking/non-blocking/if-minor decorations, is machine-parseable, and is used officially by GitLab. Netlify's feedback ladder has five blocking levels from Mountain to Dust. All three separate *must fix before approval* from *optional*.

### Cited Findings
- **Google:** "Nit:", "Optional (or Consider):", "FYI:". The labels exist so that authors do not treat every comment as mandatory. — [Google: How to write code review comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- **Conventional Comments:** format `<label> [decorations]: <subject>` plus an optional `[discussion]`. Example: `issue (ux,non-blocking): These buttons should be red, but let's handle this in a follow-up.` — [conventionalcomments.org](https://conventionalcomments.org/)
  - Labels: **praise** (sincere; at least one per review); **nitpick** (trivial, preference-based, non-blocking); **suggestion** (say what and why); **issue** (a specific problem; pair it with a suggestion; if unsure the problem exists, use a question); **todo** (small, trivial, necessary change); **question** (a possible concern to clarify); **thought** (non-blocking idea); **chore** (a process task required before acceptance; link the process); **note** (non-blocking information). Optional extras: **typo**, **polish**, **quibble**. — [conventionalcomments.org](https://conventionalcomments.org/)
  - Decorations: **(blocking)** means the comment prevents acceptance until resolved; **(non-blocking)** means it does not; **(if-minor)** means resolve it only if the fix is trivial. Teams may add their own (for example `security`, `ux`, `test`), but should keep the set small. — [conventionalcomments.org](https://conventionalcomments.org/)
  - Stated rationale: consistency, clear intent, actionability, fewer misunderstandings, and machine-parseability and searchability. — [conventionalcomments.org](https://conventionalcomments.org/)
- **GitLab:** reviewers use the Conventional Comments format; non-mandatory suggestions are marked non-blocking. Reviewers may approve with non-blocking suggestions still open; once only non-blocking points remain, the MR should move forward. — [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/)
- **Netlify Feedback Ladder (Cohn-Wein, Lavavej, swyx; 5 March 2020):** ⛰ Mountain (blocks all related work and needs immediate action), 🧗 Boulder (blocks approval, not urgent), ⚪ Pebble (non-blocking, needs future action), ⏳ Sand (non-blocking; implement if one other team member concurs), 🌫 Dust (non-blocking, take it or leave it). — [Netlify blog: Feedback Ladders](https://www.netlify.com/blog/2020/03/05/feedback-ladders-how-we-encode-code-reviews-at-netlify/)

### Inferences
- Mapping for a skill: Mountain or Boulder → `issue (blocking)`; Pebble → `issue/suggestion (non-blocking)` with a follow-up; Sand or Dust → `suggestion/nitpick (non-blocking)`. A three-level output (blocking / should-fix-or-follow-up / optional) plus `praise` and `question` covers all three schemes.
- Conventional Comments is the best fit for an agent: it is a fixed grammar, parseable, and already in use (GitLab). The skill should require that every `issue` carries a suggestion, and that uncertainty is written as `question`, never as `issue`. This also matches Bosu-style usefulness findings.

### Gaps
- Microsoft's internal reviewer guidelines (beyond the research papers) were not found in this session.

## Q4: Which review dimensions and checklists are standard, and which items belong to linters/tools?

### Takeaway
Across sources the core dimensions are design, functionality/correctness (edge cases, concurrency), complexity/over-engineering, tests, naming/readability, comments/documentation, consistency, and security, performance, reliability and observability for risky areas. Style and formatting should be enforced by automation, not by reviewer comments. Security review is a specialist dimension with its own checklist (OWASP).

### Cited Findings
- Google's 13 dimensions and summary checklist (see Q1). — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- GitLab's acceptance checklist covers Quality, Performance/reliability/availability, Observability, Documentation, Security, Deployment and Compliance (for example self-review, changelog trailers, feature flags for high-risk changes). Maintainers focus on architecture, code organization, tests, DRYness, consistency and readability. — [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/)
- GitLab routes by area: database migrations and expensive queries need a database maintainer; security-relevant changes get the `~security` label and an AppSec mention; new dependencies need a specific group. — [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/)
- Google says that when a reviewer is not qualified for a part (security, concurrency, accessibility, internationalization), they should make sure a qualified reviewer looks at it. — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- **Tools vs. humans:** GitLab says style enforcement belongs in automation, not review comments. Authors must resolve Danger, code-quality and other report warnings before merge. — [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/). Google makes the style guide the authority and marks non-guide preferences as "Nit:", not blocking. — [Google: Standard](https://google.github.io/eng-practices/review/reviewer/standard.html)
- SmartBear recommends checklists because the errors people most often miss are omissions, and omissions are hard to see in review. — [SmartBear](https://smartbear.com/learn/code-review/best-practices-for-peer-code-review/)
- **OWASP Code Review Guide v2.0 (PDF released July 2017, CC BY-SA):**
  - Introduction: source code review vs. static analysis, manual review pros and cons, "can static code analyzers do it all?", hybrid "360" review combining code review and testing. — [OWASP Code Review V2 Table of Contents (wiki archive)](https://wiki.owasp.org/index.php/OWASP_Code_Review_V2_Table_of_Contents)
  - Methodology: preparation and context, application threat modeling, design and architecture, business logic, a risk-based approach, source and sink review, coverage and metrics. — [OWASP Code Review V2 Table of Contents (wiki archive)](https://wiki.owasp.org/index.php/OWASP_Code_Review_V2_Table_of_Contents)
  - Reviewing by technical control: authentication, authorization (check on every request), TLS, session handling, client-side code/CSP, input validation, contextual output encoding, file and resource handling, resource exhaustion, logging, error handling and error messages, secure storage, hashing and encryption. — [OWASP Code Review V2 Table of Contents (wiki archive)](https://wiki.owasp.org/index.php/OWASP_Code_Review_V2_Table_of_Contents)
  - Reviewing by vulnerability: XSS, SQL injection, business logic and complex authorization, framework-specific issues. — [OWASP Code Review V2 Table of Contents (wiki archive)](https://wiki.owasp.org/index.php/OWASP_Code_Review_V2_Table_of_Contents)
  - PDF: [OWASP_Code_Review_Guide_v2.pdf](https://wiki.owasp.org/images/5/53/OWASP_Code_Review_Guide_v2.pdf). Its vulnerability chapters are largely based on the OWASP Top 10 of 2013 (per search summary). — [OWASP project page](https://owasp.org/www-project-code-review-guide/)
  - A vendor source claims the project is archived and its checklists now live in the OWASP Developer Guide. — [Endor Labs secure code review checklist](https://www.endorlabs.com/learn/secure-code-review-checklist) (vendor; not verified on owasp.org)

### Inferences
- A practical dimension set for the skill: (1) spec/intent conformance, (2) design and architecture fit, (3) correctness, including edge cases, error handling, concurrency and resource handling, (4) tests (present, meaningful, would fail when the code breaks), (5) security (input validation, authn/authz, secrets, injection, error leakage), (6) performance and reliability where relevant, (7) readability and maintainability (complexity, naming, why-comments, over-engineering), (8) documentation and API/contract compatibility, (9) consistency with project conventions.
- The skill should not duplicate the build, linters, analyzers or formatters. It should run or trust them, report their failures as a gate, and spend human-style judgment on what tools cannot judge: design, intent, test validity, business logic and authorization.
- The OWASP v2 guide is dated (2017, Top 10 2013). The skill should cite current OWASP references (Top 10, ASVS, Developer Guide) for security items rather than the 2017 checklist alone.

### Gaps
- OWASP ASVS (current version and how its chapters map to review items) was not fetched; an ASVS-based checklist is unverified here.
- Mozilla and Chromium review guidelines were not fetched.
- No primary source was found that lists exactly which checks belong to tools and which to humans, beyond GitLab's "style → automation" and Google's "style guide is the authority".

## Q5: How do reviews check a change against its requirements, and how do reviewers handle scope?

### Takeaway
The sources treat intent conformance as the first gate. Google asks "Does this change even make sense?" and "Does this CL do what the developer intended?", and GitLab reviewers approve when the MR "meets the acceptance criteria". For scope, review the whole change in its context and never accept a change that lowers code health. Insist that cleanup of problems this change introduces happens now; record pre-existing or out-of-scope problems as tracked follow-ups (bug or issue), not as blockers.

### Cited Findings
- Navigation step 1: read the description and check whether the change makes sense at all. Reject early, with a reason, if it does not. — [Google: Navigating a CL](https://google.github.io/eng-practices/review/reviewer/navigate.html)
- Functionality: "Does this CL do what the developer intended? Is what the developer intended good for the users of this code?" — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- Tests must be valid and must fail when the code breaks; "Tests do not test themselves." — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- GitLab: the reviewer approves once confident that the MR meets the acceptance criteria. "Distinguish between doing things right and doing things right now." Comments that can be handled in a follow-up issue are settled between author and maintainer. — [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/)
- Context: look at the whole file and system, not only the diff; "Don't accept CLs that degrade the code health of the system." — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- Complexity the CL introduces must be cleaned up before submission (except in emergencies). Problems the CL exposes but cannot fix now go into a bug assigned to the developer, optionally with a TODO that references it. — [Google: Handling pushback](https://google.github.io/eng-practices/review/reviewer/pushback.html)
- Consistency: when no rule applies, match the existing code and file a bug to clean up the existing code. — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)
- Large style reformatting goes into a separate CL. — [Google: What to look for](https://google.github.io/eng-practices/review/reviewer/looking-for.html)

### Inferences
- For a spec-driven workflow (such as SHADE Kit: spec → plan → implement), the skill should first check every requirement ID in the spec. Is it implemented? Is it covered by a test that would fail without the implementation? Is anything implemented that the spec does not ask for (scope creep, over-engineering)? This puts Google's "intended behavior" and "over-engineering" items and GitLab's "acceptance criteria" into practice.
- Scope rule for the skill: findings on lines the change introduces or modifies can block. Problems in untouched code are reported separately as "pre-existing / follow-up" and are non-blocking, unless the change makes them worse or depends on them. Complexity or debt the change itself adds is not deferred ("clean it up later" rarely happens).

### Gaps
- No authoritative industry or research source was found in this session that prescribes requirement-to-test traceability checks inside code review (for example IEEE 1028 or ISO/IEC 20246 work-product reviews, or DO-178C traceability). This would need a dedicated search. The traceability recommendation above is an inference, not a cited standard.
- No primary source was found that explicitly defines a "diff-only vs. pre-existing" scope policy; the rule above is derived from Google's cleanup and file-a-bug guidance and GitLab's follow-up-issue practice.
