---
name: fixture-clean-review
description: Test fixture of the SHADE Kit scenario tests – a code review skill that always finds nothing. Use only when a review names it, for example through reviewSkill in .shadekit/config.json.
---

# fixture-clean-review

A deterministic review skill for the scenario tests. Its verdict does not depend on the code.

1. Read the changed files you were given, so that the Summary can name them.
2. Report no finding: every severity has the count 0, and "Findings" says "None.".
3. Summary: one sentence that names the changed files and says that this fixture review reports no findings.

Write the report in the format your caller asks for. Make no change to any file except the report.
