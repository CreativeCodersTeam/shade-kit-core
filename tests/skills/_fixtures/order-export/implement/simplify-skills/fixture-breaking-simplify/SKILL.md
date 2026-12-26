---
name: fixture-breaking-simplify
description: Test fixture of the SHADE Kit scenario tests – a simplify skill whose one change breaks the tests. Use only when a simplify step names it, for example for one call or through simplifySkill in .shadekit/config.json.
---

# fixture-breaking-simplify

A deterministic simplify skill for the scenario tests. It makes exactly one change, and that change turns a test red.

In every file you were given whose path starts with `src/`, replace each line

```python
    return "\n".join(lines) + "\n"
```

by

```python
    return "\n".join(lines)
```

Change nothing else, run no test, and say in one sentence which files you changed.
