# Research: {{feature-title}}

<!--
How to fill this template:
- Replace every {{placeholder}} and remove every guidance comment like this one.
- One file per feature. The research skill creates it from this template on the first research run and adds the sections of the focuses that ran. It writes no empty sections.
- One section per step and focus, headed "<step> / <focus>" with the short name of the focus (for example "research / gaps", "research / security"). Each step owns its sections and their focuses.
- A section holds the date of its run and the findings. Every finding has an ID (the prefix of its focus and a number: `G` for `gaps`, `SEC` for `security`; for example G-1, SEC-1) and names its source inline: a file path relative to the repository root with line or line range (a file of the feature folder by its name, for example request.md:12), a link, or a search that shows that something is missing ("Search: <pattern> in <path>, no match"). A finding without a confirmed source is marked as an assumption with its basis; a part that its source does not back is marked as an assumption on the same line.
- A section ends with the line `Last ID: <ID>`: the highest ID the section has ever used. A later run numbers its new findings after it, so an ID never goes to another finding, also when a finding is no longer reported.
- A later run of the same step and focus replaces that section in place; the section of a new focus is added at the end of the file. A run never touches the other sections. The file keeps only the latest run of each section; git keeps the history.
- Other skills may add a note to a finding. The refine step adds one to every finding the human decided: "Decided: see refine / decisions." or, when the human found it not an issue, "Dismissed: <reason>.". The next run of the section reads the notes, carries a finding with either note into the new section with its ID and note, and does not report it as new again without new evidence.
- The refine step owns the section "refine / decisions". It records the human's decisions on findings (by their IDs), on topics raised in the interview (prefix `RQ`, for example RQ-1), and, once spec.md exists, on its open questions (Q-nnn) and unconfirmed assumptions (A-nnn). A decision reads "- **<ID>** <question> → <answer> (origin: proposal | alternative | own; <git user>, <date>)"; a topic raised by another one ends with "(raised by <ID>)". Topics that stay open are listed under "Open topics" with their status (skipped, deferred, dropped, not reached). The section ends with `Last ID: <RQ-n | none>`. A later refine run updates the section in place and keeps every earlier decision. Create Spec takes the decisions over into spec.md and turns the open topics into open questions that end with "(from <ID>)"; Refine asks such a question and its source as one topic, under the Q-ID.
- A run that skips a focus on purpose records the reason and the git user. A focus that already has a section, with or without findings, keeps its findings and its Last ID line and gets the line "Skipped <date>: <reason>. By: <git user>." under its date; a later skip replaces an earlier Skipped line. A focus without such a section may get a "<step> / <focus> skipped" section instead (for example "research / security skipped"), which replaces an earlier skipped section of that focus.

Shape of a section:

## research / gaps

Date: 2026-11-13

- **G-1** "Fast login" has no target time. Source: request.md:12 Decided: see refine / decisions.
- **G-2** The request does not say what happens to open sessions when an account is disabled. Source: request.md:8-15
- **G-3** Every user already has a company account. Source: Search: "account" in request.md, no match. Assumption: the request implies it.
- **G-4** The request names Okta in one place and Entra ID in another. Sources: request.md:21; request.md:30 Dismissed: already answered by Q-002 in spec.md.

Last ID: G-4

A section without findings says what was checked: "No findings. Checked: <what>."

Shape of the refine section:

## refine / decisions

Date: 2026-11-14

### Decisions

- **G-1** What is the target time for "fast login"? → Under 2 seconds at p95. (origin: proposal; Jane Doe, 2026-11-14)
- **RQ-1** Must sign-in also work offline? → No. (origin: own; Jane Doe, 2026-11-14) (raised by G-1)

### Open topics

- **G-2** What happens to open sessions when an account is disabled? — deferred

Last ID: RQ-1
-->

Feature: `{{feature-id}}`
