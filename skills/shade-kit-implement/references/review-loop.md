# The loop: implement → simplify → review

Read this file before the first round of the run (`SKILL.md`, Loop). A round is one pass of implement → simplify →
review. A round implements the open tasks, fixes findings or regressions, or adds tests. The numbering of the rounds
goes on from the last round in `verification.md`. Every round loads both helpers anew, also when no file changed since
the last round. Never start the simplify skill, the review skill, or the reviewer behind a helper yourself: scope,
tests, report number, and report format are the helper's rules.

## One round

1. **Implement.** The open `Critical` findings of the newest report first, also when a review outside the loop wrote
   it; then the work the call names (`references/tasks.md`, "Work from the call"), the open tasks (`SKILL.md`, steps 5
   to 10), the findings the human chose, regressions of the verification,
   or more tests. A call without open tasks can have nothing to fix: then what changed since the last round, for example
   by hand, is the implement part, and the entry says so.

   Judge build and tests before you go on: no failure is left but those `SKILL.md`, step 5 allows. When you cannot clear
   a regression, go on all the same and name it in the entry; the second round in a row ends with a question
   (`references/verification-run.md`, "Quality commands").
2. **Simplify.** Load `shade-kit-simplify` in your own session with:
   - Scope: `branch-and-uncommitted`.
   - Feature: `data.feature.id` and `data.feature.title`.

   It makes no `shade-kit` call and returns `## Simplify result`. Note its `Changed files`, `Tests`, and `Reverted`
   lines for the round entry. When it returns the reason of a stop instead of its block, note
   "simplify: stopped – <reason>" and go on with the review: a simplification changes no verdict.
3. **Review.** Load `shade-kit-review` exactly once, with the same scope and feature. It writes the report and returns
   `## Review result`. Read its `Report:` and `Blocking:` lines. When it returns the reason of a stop instead of its
   block, record the round with "review: none – <reason>", make no step record, report, and end: the loop cannot end
   without a report. The same entry stands for `Report: none – the scope has no changes`: tell the human that there is
   no change to review and so no report for DOD-05, and ask how to go on. Without a report there is no step record.

   **Doubt about a report.** A list of a subagent's tools or steps that your agent shows can be incomplete; a missing
   entry does not prove that the reviewer skipped the work. A real reason is in the report itself, for example a finding
   about code that does not exist. Then tell the human what you saw and ask whether to go on with the report or to
   review again; another review is another round.
4. **Record.** Append the round entry to "Review rounds" of `verification.md` at once, before a question, a fix, or the
   verification: when the run is interrupted, a later call goes on from this entry. One entry per report of the loop, in
   the shape of the template and without remarks about the reviewer:

   ```text
   - Round <n> – <yyyy-mm-dd> – <main agent | subagent per task>: <what changed: tasks, fixes, or new tests>; simplify: <simplify result>; review `reviews/review-<n>.md`, Blocking: <no | yes (<open Critical IDs>)>
   ```

   `<n>` of the report is its own number: take the path the helper returned. It differs from the number of the round
   after a review outside the loop. The mode is the mode of this call (`main agent` in a call without open tasks). The
   simplify result is short, for example "2 files changed, nothing reverted", "no change", or "stopped – <reason>".
   After `not an issue` marks, name the marked IDs in the entry. The fix of a finding stands here and not under
   "Deviations" of `plan.md` (`SKILL.md`, step 10).

## Blocking

- `Blocking: no`: the loop ends with this report (without a report: "One round", point 3).
- `Blocking: yes (<IDs>)`: an open `Critical` finding, or a report the helper could not read. The loop goes on: the
  next round fixes the open `Critical` findings. A report that could not be read has nothing to fix: show its
  `Template deviations` line, and the next round runs simplify and review again.
- **A finding that a fix cannot clear.** Fixing is the normal way, so do not offer a mark for a finding you can fix. A
  mark that the call brings is no offer of yours: follow it (`references/tasks.md`, "Work from the call"). Only when
  you see that no code change can clear an open `Critical` finding, or hold the finding to be wrong, say why and ask
  right away, before the next round: mark it `not an issue` with a reason, go on, or stop without a step record. On "go
  on" the next round runs as usual, and you do not ask about this finding again before the question of the next section.
- **`not an issue`.** Only the human marks a finding `not an issue`, always with a reason. Show the finding (ID, title,
  location); without a reason, ask for one and write nothing. Write `- Status: not an issue: <reason>` into the report
  that holds the finding only after the human said so (P3), as `shade-kit-review` step 8 says. Change nothing else in
  the report. When every open `Critical` finding of the newest report is marked, the loop ends with that report; when
  that report is also unreadable (`Blocking: yes (<IDs>; report unreadable)`), it still blocks, and the next round runs.

## Three blocking rounds

Count the rounds of this run with `Blocking: yes` in a row, since the start of the run or since the human's last answer
to this question. After the third, show the open `Critical` findings of the newest report (ID, title, location) and
ask, with these three options:

1. Three more rounds; after them, ask again.
2. Mark findings `not an issue`, each with a reason (above).
3. Stop without a step record.

On stop, the rounds stay in `verification.md`; make no step record, report, and end. A later call goes on with the
next round.

## Findings that do not block

When the loop ends, show the `Major`, `Minor`, `Suggestion`, and `Nitpick` findings of the newest report (ID, severity,
title) and let the human choose which to fix (multi-select; in plain text, numbered, and the human answers with the
numbers or "none"). Every choice starts another round with the chosen findings as its implement part, and that round
ends with its own review. No choice ends the loop. Findings not chosen stay as they are in the report; write no status
for them. Without such findings, the loop ends without the question.
