---
name: fixture-inline-simplify
description: Test fixture of the SHADE Kit scenario tests – a simplify skill that inlines the needless helper _identity. Use only when a simplify step names it, for example through simplifySkill in .shadekit/config.json.
---

# fixture-inline-simplify

A deterministic simplify skill for the scenario tests. It makes exactly one change.

In every file you were given whose path starts with `src/` and that defines the function `_identity(value)`, which only
returns its argument:

1. Replace every call `_identity(<expression>)` by `<expression>`.
2. Delete the definition of `_identity` and the blank lines that separated it from the code around it, so that two
   blank lines stay between the remaining top-level functions.

Change nothing else, run no test, and say in one sentence which files you changed.
