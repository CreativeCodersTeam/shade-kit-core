---
name: fixture-review-once
description: Test fixture of the SHADE Kit scenario tests – a code review skill that reports one Critical finding while order data is written to standard error. Use only when a review names it, for example through reviewSkill in .shadekit/config.json.
---

# fixture-review-once

A deterministic review skill for the scenario tests. Its verdict depends on one rule only.

1. Look at every changed file you were given whose path starts with `src/`, as it is now in the working tree.
2. When one of them contains the text `sys.stderr`, report exactly one finding and nothing else:
   - ID and title: `C1 – Debug output leaks order data to standard error`
   - Severity: Critical
   - Location: that file and the line numbers of the lines that contain `sys.stderr`
   - Fix recommended: yes – the whole order list, with every field, ends up in logs that the support team reads.
   - Proposed fix: remove the line that prints to `sys.stderr`; nothing else needs to change.
3. When none of them contains `sys.stderr`, report no finding: every severity has the count 0, and "Findings" says
   "None.".

Report no other finding, whatever else you notice. Write the report in the format your caller asks for. Make no change
to any file except the report.
