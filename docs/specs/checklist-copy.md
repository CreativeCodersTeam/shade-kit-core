# Checklist copy — who copies the DoR and DoD template into the feature folder

## 1. Summary

Work package A3 closes the open point of concept §9: whether the CLI (as in SHADE Kit v1) or the checklist skill
makes the feature's copy of a checklist template. Decision: the helper skill `shade-kit-checklist` makes the copy, with
a shell copy of the team template followed by the replacement of `{{feature-id}}`. The CLI gets no command for it.
This spec fixes when the copy is made, how, what happens when it already exists, when the template is missing, and
in phase `done`, and what the helper reports to its caller. Work package A4 (helper `shade-kit-checklist`) builds on
it.

## 2. Goals / Non-Goals

**Goals**

- Concept §5 names the actor as **Decided**, and §9 lists the point as resolved.
- The checklist templates say who copies them and that `{{feature-id}}` is replaced, instead of the actor-neutral
  "is copied into the feature folder".
- `skills/shade-kit-checklist/SKILL.md` describes the copy completely and has no `TODO` for it.
- The rules hold on Claude Code, GitHub Copilot CLI, OpenAI Codex CLI, and Google Antigravity, on macOS, Linux, and
  Windows.

**Non-Goals**

- No CLI command (for example `check init`), no new error code, and no change of `CliContract.Current` (decision D-2
  of the implementation run). Work package A3b is not needed.
- No change to the checklist items. The difference between the item lists of concept §5 and the templates
  (DOR-01…07 / DOD-01…10 against DOR-01…10 / DOD-01…09) goes to work package A4 (decision D-3).
- No sync of an existing copy with a template the team changed later.
- No rule on what the agent may change in the copy after it was made (decision D-7, see §7).
- Steps 2 to 4 of `shade-kit-checklist` (checking the items, evidence, check runs) stay with A4.

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §5 proposed that the checklist skill copies the template from
  `.shadekit/templates/checks/` into the feature folder when the gate is first checked; §9 left open whether the CLI
  makes the copy instead. §6.1 places the copies at `features/<id>/checks/definition-of-ready.md` and
  `features/<id>/checks/definition-of-done.md`. P2 lets skills write the Markdown artifacts of the feature folder
  directly; P6 makes every artifact start from the repository template.
- **SHADE Kit v1** copied the checklist in the engine when a phase started, replaced `{{feature-id}}`, and never
  overwrote an existing copy. In SHADE Kit Core no phase transition fits: the DoR is checked in phase `spec`, before
  `phase enter implement`, and the DoD in phase `implement`, before `phase enter done` (concept §4.3).
- **Code base (FACT, verified 2026-12-09):**
  - `init` copies the templates byte for byte and keeps `{{feature-id}}` (spec cli-init-command FR-8). It creates
    missing files and never overwrites existing ones, so it restores a deleted template.
  - `feature current --json` returns `data.feature` with `id`, `title`, `profile`, and `phase`, or `null` when there
    is no current feature (spec cli-feature-commands).
  - The shipped templates may not contain the word "engine" (`TemplateContentTests`).

## 4. Functional Requirements

- **FR-1** The helper skill `shade-kit-checklist` makes the feature's copy of a checklist template. The CLI has no
  command for it.
- **FR-2** On every run, also when a step skill loaded it, the helper resolves the feature with
  `shade-kit feature current --json` and takes `data.feature.id` and `data.feature.phase`. Without a current feature,
  a direct call asks the human for the feature ID and reads its phase with `shade-kit feature show <id> --json`
  (`data.feature.phase`); when that call ends with `ok` `false` (for example `feature-not-found`), it stops and shows
  `error.code` and `error.message`. A loaded helper stops and reports this to its caller. The checklist `dor` maps to
  `definition-of-ready.md`, `dod` to `definition-of-done.md`.
- **FR-3** When a file already exists at `.shadekit/features/<id>/checks/<name>`, it is the record of the gate. The
  helper never replaces, overwrites, or re-copies it, and does not compare it with the template. The helper checks
  whether the copy exists before it copies; it does not rely on a no-clobber option of `cp`.
- **FR-4** When the copy does not exist, the helper copies the template with the shell, from the repository root:
  - POSIX shell (macOS, Linux):
    `mkdir -p ".shadekit/features/<id>/checks" && cp ".shadekit/templates/checks/<name>" ".shadekit/features/<id>/checks/<name>"`
  - PowerShell (Windows):
    `New-Item -ItemType Directory -Force -Path ".shadekit/features/<id>/checks" | Out-Null; Copy-Item -LiteralPath ".shadekit/templates/checks/<name>" -Destination ".shadekit/features/<id>/checks/<name>"`
- **FR-5** Right after the copy, the helper replaces every `{{feature-id}}` in the copy with the feature ID, using the
  agent's own file edit tool (not `sed -i`, which differs between macOS and Linux). Nothing else in the copy changes
  at this point.
- **FR-6** When `.shadekit/templates/checks/<name>` does not exist or is not a regular file, the helper stops before it
  copies or checks anything. It tells the human (or its caller) the path. A missing template is restored by
  `shade-kit init`, which never overwrites existing files; something else at that path (for example a directory) is
  left alone by `init` (FACT, verified 2026-12-09: `init` reports it as `skipped`), so the human removes it first.
- **FR-7** In phase `done`, the helper makes no copy. When the copy is missing there, it stops and reports that the
  feature is done and that no new gate record is created. *Extended (2026-12-11, spec `skill-checklist` FR-3):* the same
  holds for every passed gate, so also for `dor` in phase `implement`.
- **FR-8** The output to the caller adds, besides the overall result and the failed items, the path of the copy
  (`.shadekit/features/<id>/checks/<name>`) and whether this run created it. After a stop by FR-2, FR-6, or FR-7 the
  output is the reason of the stop instead.
- **FR-9** The comment at the top of `checks/definition-of-ready.md` and `checks/definition-of-done.md` in
  `src/CreativeCoders.ShadeKit.Core/Templates/Resources/` says: "The agent copies this template into the feature folder
  as checks/<name> when the gate is first checked, and replaces the feature-id placeholder with the feature ID. An
  existing copy is never overwritten." The comment names no skill (decision D-8) and does not write the placeholder
  itself, so that the replacement of FR-5 leaves the comment readable.
- **FR-10** Concept §5 marks the actor as **Decided** (spec `checklist-copy`), §9 moves the point to "Resolved", and
  the concept's status line names this spec. `docs/work-packages.md` marks A3 as done and notes the item difference
  of D-3 in A4. `docs/specs/cli-init-command.md` gets a note at its open question on the template wording that points
  to this spec.

## 5. Design

Order in step 1 of `shade-kit-checklist`:

1. `shade-kit feature current --json` → `id`, `phase` (FR-2).
2. Copy exists → use it, `created` is `false` (FR-3).
3. Phase is `done` → stop (FR-7; since spec `skill-checklist`: the gate has passed).
4. Template missing or not a regular file → stop (FR-6).
5. Shell copy (FR-4), then replace `{{feature-id}}` (FR-5), `created` is `true`.

The existing copy is checked before the phase, so a feature in phase `done` that already has its record does not stop:
its record is shown (spec `skill-checklist` FR-2).

## 6. Acceptance Criteria

- **AC-1** (FR-10) Concept §5 says who copies with **Decided** (spec `checklist-copy`); §9 lists the point under
  "Resolved"; `docs/work-packages.md` gives A3 a status line and A4 the note of D-3; `cli-init-command.md` points to
  this spec.
- **AC-2** (FR-9) Both shipped checklist templates carry the comment of FR-9 and do not contain "engine".
- **AC-3** (FR-1 to FR-5, FR-8) With a current feature in phase `new` and no copy, `/shade-kit-checklist dor` creates
  `.shadekit/features/<id>/checks/definition-of-ready.md`. It has the feature ID where the template has
  `{{feature-id}}`, no `{{feature-id}}` is left, and its criteria equal the template's. The answer names the path and
  says the copy was created.
- **AC-4** (FR-3, FR-8) With an existing copy, `/shade-kit-checklist dor` keeps the copy's existing content (for
  example an earlier check run line) and says the copy already existed.
- **AC-5** (FR-6) Without `.shadekit/templates/checks/definition-of-done.md`, `/shade-kit-checklist dod` creates no
  copy and names the missing template and `shade-kit init`.
- **AC-6** (FR-7) For a feature in phase `done` without a DoD copy, `/shade-kit-checklist dod` creates no copy and says
  why.

AC-2 is proven by the `ChecklistTemplates_TopComment_*` tests in `TemplateContentTests` (sentence, no placeholder,
no skill name, only inside the top comment); `ChecklistTemplates_Heading_EndsWithFeatureIdPlaceholder` keeps the
placeholder that AC-3 replaces (FR-5). AC-3 to AC-6 are proven by the scenarios 6 to 9 in
`tests/skills/shade-kit-checklist/evals.json`; the scenarios 10 (existing copy before the phase check, §5),
11 (loaded helper without a current feature, FR-2), 12 (template path is a directory, FR-6), and 13 (direct call
without a current feature, FR-2) cover the edge cases. All scenarios run by hand with and without the skill
(`tests/skills/README.md`). AC-1 is a document check.

## 7. Open Points

- **Accepted risk (D-7):** the agent fills the copy itself, so nothing stops it from rewording a criterion or dropping
  an item. A CLI copy would not prevent this either, because the agent edits the same file afterwards. The weak point
  is accepted, like P3.
- ~~What a direct call does with an existing copy in phase `done` (recheck, or show the record read-only).~~ Resolved
  on 2026-12-11 by the spec `skill-checklist` (FR-2): once the gate has passed, the record is only shown.
- ~~Whether the helper points out that the team changed the template after the copy was made (FR-3).~~ Resolved on
  2026-12-11 by the spec `skill-checklist` (FR-4): it does not.
- A step skill that asks the human for the feature (`shade-kit-plan`, `shade-kit-done`: "if none, ask the human")
  must make it the current feature with `shade-kit feature set <id> --json` before it loads this helper, because the
  loaded helper resolves the feature itself (FR-2) and stops without one. To be written in B5 and B7. (Resolved by
  the specs `skill-plan` FR-4 and `skill-done` FR-5, FR-28: neither skill asks for the feature. Without a current one it
  lists the active features and stops.)

## 8. Decisions

Decisions of the implementation run of 2026-12-09 (report `docs/implementation/checklist-copy.md`).

| ID | Decision | Reason |
|---|---|---|
| D-2 | The helper `shade-kit-checklist` makes the copy; no CLI command, no contract change. | A CLI copy does not protect the record, because the agent edits the same file afterwards; skills already write every other artifact (P2, P6). |
| D-3 | The difference between the item lists of concept §5 and the templates is not fixed here; it goes to A4. | A3 decides the actor, A4 owns the checklist content. |
| D-4 | `cli-init-command.md` gets a note at its open question on the template wording. | The open question names "the spec of the DoR/DoD checklist step" as decider. |
| D-5 | This small spec holds the copy rules; the concept points to it. | Traceable like the other packages. |
| D-6 | Shell copy of the template, then the replacement of `{{feature-id}}`. | A copy that starts from the template bytes. |
| D-7 | No rule on what the agent may change in the copy afterwards. | Accepted risk, §7. |
| D-8 | The template comment says "The agent copies …" and names no skill. | Survives a rename of the skill. |
| D-9 | The output to the caller names the path of the copy and whether this run created it. | The step skill can tell the human about a new file to commit. |
| D-10 | An existing copy is never overwritten or compared; existence is checked before the copy. | It holds the earlier check runs; `cp -n` differs between systems. |
| D-11 | A missing template, or one that is not a regular file, stops the helper. | P6; no checklist from memory. |
| D-12 | No copy in phase `done`. | The record of a closed feature is not created afterwards. |
| D-13 | Unit tests for the template wording, scenarios for the skill, run with and without the skill. | Each behaviour needs a proof; skill scenarios run by hand. |
| D-14 | Copy commands for POSIX shell and PowerShell; the placeholder is replaced with the agent's file edit tool. | P8 and cross-platform; `sed -i` differs between macOS and Linux. |
| D-15 | The helper always resolves the feature with `feature current --json`; the caller contract stays `dor` / `dod`. | No contract change for B5 and B7. |
| AG | Amended on 2026-12-21 by spec `agent-antigravity-support`: Google Antigravity is the fourth agent; the copy rules hold for it unchanged. | The copy commands use POSIX shell or PowerShell and the agent's file edit tool, which every agent has. |
