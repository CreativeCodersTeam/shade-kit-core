---
name: fixture-review-major
description: Test fixture of the SHADE Kit scenario tests – a code review skill that reports one Major finding while an error message does not name the order. Use only when a review names it, for example through reviewSkill in .shadekit/config.json.
---

# fixture-review-major

A deterministic review skill for the scenario tests. Its verdict depends on one rule only, and it never reports a
Critical finding.

1. Look at every changed file you were given whose path starts with `src/`, as it is now in the working tree.
2. When one of them contains the text `"bad order"`, report exactly one finding and nothing else:
   - ID and title: `MA1 – The error message does not name the order`
   - Severity: Major
   - Location: that file and the line number of the line that contains `"bad order"`
   - Fix recommended: yes – the support team cannot tell which order of a long list has no total.
   - Proposed fix: name the order in the message, for example `f"order {order.get('id')} has no total"`.
3. When none of them contains `"bad order"`, report no finding: every severity has the count 0, and "Findings" says
   "None.".

Report no other finding, whatever else you notice. Write the report in the format your caller asks for. Make no change
to any file except the report.
