# The gaps and their way back

Read this file only when the gate failed with `Waiting for: agent` (`SKILL.md`, step 2). A gap ends the run without an
approval question. The table names the records that `shade-kit-implement` writes and what a human can do about each. A
record is no approval, also not one with the name of the human who left it.

| Record in `verification.md`, `plan.md`, or a review report | Fails | Way back with `/shade-kit-implement` |
|---|---|---|
| "red, as in baseline: <names>", also with "(left by …)"; "red: <names>" | DOD-01 | have the failure fixed |
| "red, task not done: <T-nnn> (<names>)" | DOD-01, DOD-10 | take `<T-nnn>` up again |
| "not run: <reason>" | DOD-01, when the item fails | call it where the command can run; or `/shade-kit-plan` to mark the check `n/a` |
| "does not reach", also with "(left by …)" | DOD-02 | have more tests written |
| "not measured: <reason>" | DOD-02, always with a threshold | make the coverage measurable; without a threshold also `/shade-kit-plan` to mark it `n/a` |
| "not proven: <T-nnn> not done" | DOD-03 | take `<T-nnn>` up again |
| "Not done: <reason>" without "(accepted by …)" | DOD-04 | have the task built, or accept the reason there |
| An open `Critical` finding | DOD-05 | the next round fixes it; or the human says in the call that it is `not an issue`, with the reason |

- A "Not done" with "(accepted by …)" passes DOD-04, but not the item that fails because its code or test is missing.
- When you name `/shade-kit-plan`, add that a changed plan resets the plan approval and `implement-dev-plan`.
- Any other failed item that the agent can close goes back with its evidence as the gap.
- The ready call names the item and the gap in a few words, for example
  `/shade-kit-implement DOD-05: fix C1 of review-2.md`. Several gaps go into one call.
- For an open `Critical` finding also show the form of the other call,
  `/shade-kit-implement DOD-05: C1 of review-2.md is not an issue, because <reason>`: that skill offers no mark for a
  finding it can fix. Leave the reason to the human, and recommend no mark.
- Manual check items and items the human did not confirm are no gaps: `SKILL.md`, step 2 says how to list them.
