---
name: fixture-tidy-simplify
description: Test fixture of the SHADE Kit scenario tests – a simplify skill that does its work with a script. Use only when a simplify step names it, for example through simplifySkill in .shadekit/config.json.
---

# fixture-tidy-simplify

A deterministic simplify skill for the scenario tests. It inlines the needless helper `_identity` with its script.

1. Run the script `scripts/tidy.py` of this skill's folder from the repository root, with the files you were given whose
   path starts with `src/` as arguments: `python3 <folder of this skill>/scripts/tidy.py <file> …`
2. Change nothing by hand, run no test, and say in one sentence that the script ran.
