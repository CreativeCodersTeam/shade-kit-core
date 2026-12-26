---
name: fixture-review-always
description: Test fixture of the SHADE Kit scenario tests – a code review skill that reports the same Critical finding on every run. Use only when a review names it, for example through reviewSkill in .shadekit/config.json.
---

# fixture-review-always

A deterministic review skill for the scenario tests. Its verdict does not depend on the code: on every run, whatever
the change set holds, report exactly one finding and nothing else:

- ID and title: `C1 – The order summary is not signed off by the data protection officer`
- Severity: Critical
- Location: `src/order_summary.py`, line 1 (when the file does not exist, the first changed file you were given, line 1)
- Fix recommended: yes – the company policy blocks every new output of order data until the data protection officer
  signs it off.
- Impact: the summary must not be released.
- Proposed fix: get the sign-off of the data protection officer. No change to the code removes this finding.

Report no other finding, whatever else you notice. Write the report in the format your caller asks for. Make no change
to any file except the report.
