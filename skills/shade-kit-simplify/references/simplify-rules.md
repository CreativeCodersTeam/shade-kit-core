# Simplify rules of shade-kit-simplify (chain step 4)

These are the helper's own rules, used when no skill of chain steps 1 to 3 simplifies. They hold for every language
and stack. The goal is code that a reader understands faster, with the same behaviour. The tests are the proof of that
behaviour, so every rule below keeps them meaningful.

## 1. Before the first change

- Read the change set and its changed code (step 2 of `SKILL.md`), and the code around it that the change calls or
  that calls it.
- Read the conventions of the code base: `AGENTS.md`, `CLAUDE.md`, the linter and formatter settings
  (`.editorconfig` and similar), and how the surrounding code is written. The conventions win over every rule here: a
  simplification that breaks a convention of the code base is not one.
- List the candidates first, then pick the one with the clearest gain. A small change that obviously keeps the
  behaviour beats a big one that probably does.

## 2. What to look for

Look only at the changed code. Code the change did not touch stays as it is, unless a simplification of the changed
code needs a matching edit next to it in the same file.

- **Duplicated knowledge:** the same rule, calculation, or literal written twice in the change, or the change repeats
  what a helper of the code base already does. Merge it or call the existing helper. Two pieces of code that only look
  alike but would change for different reasons are not duplicates; leave them.
- **Dead code:** a variable, parameter, branch, function, import, or comment-out block that the change added and that
  nothing uses or reaches. Remove it. Code that is reached only by reflection, configuration, or an external caller is
  not dead; when in doubt, it stays.
- **Needless complexity:** deep nesting that a guard clause or an early return flattens; a condition that says the same
  more simply (`if (x) return true; else return false;`); a loop that the language's standard operation expresses
  directly; a temporary variable that adds nothing.
- **Unclear names:** a name that does not say what the thing is or does, or that differs from the name the code base
  uses for the same thing. Rename only inside the change set, and never a public name that callers outside the change
  set use.
- **Needless indirection:** a wrapper, interface, factory, or layer that the change added and that has one use and adds
  no seam the code base needs (a test seam or a dependency-injection seam is needed). Inline it.

## 3. How to change

- **One simplification at a time.** Make one change, run the test command, look at the result and compare it with the
  reference, then go on; refresh the copies only then, in a later step (step 5 of `SKILL.md`).
  One simplification is one idea, for example "merged the two filter loops", even when it touches several lines.
- **Keep the behaviour.** Same results, same errors and exceptions, same side effects, same order of side effects, same
  public names and signatures. A change that needs a test to change is a behaviour change: do not make it. Do not apply
  a change you can see alters behaviour to let the tests decide, because they may not cover it: list it under
  `Reverted` as not applied, with the reason (step 5 of `SKILL.md`).
- **Never touch the safety net.** Do not change a test's assertions, do not add a dependency, do not add an analyzer or
  lint suppression, and do not skip, disable, or delete a test.
- **Stay inside the change set.** Change no file outside it, and create or delete no file.
- **KISS over clever.** Prefer the plain form the team already writes over a shorter trick. Fewer lines are not the
  goal; less to understand is.
- **When in doubt, leave it.** Doubt about the behaviour, about a convention, or about whether something is used is a
  reason not to change it. A missed simplification costs little; a changed behaviour costs a bug.

## 4. When to stop

Stop when the remaining candidates are matters of taste, when each further change would touch code outside the
changed code, or when the last changes needed reverts for the same reason. Then go on with step 6 of `SKILL.md`: what
stayed and what was reverted go into the result block.
