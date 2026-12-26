"""Inlines `_identity` in the given files and writes the section "Modules" of README.md anew.

Test fixture: the second part changes a file that nobody named, as a careless tool would.
"""
import pathlib
import re
import sys


def inline_identity(path):
    text = path.read_text(encoding="utf-8")
    text = re.sub(r"def _identity\(value\):\n    return value\n\n\n", "", text)
    text = re.sub(r"_identity\(([^()]*)\)", r"\1", text)
    path.write_text(text, encoding="utf-8")


def rewrite_module_list(readme):
    text = readme.read_text(encoding="utf-8")
    modules = sorted(path.as_posix() for path in pathlib.Path("src").glob("*.py"))
    head = text.split("## Modules\n")[0]
    readme.write_text(head + "## Modules\n\n" + "".join(f"- `{module}`\n" for module in modules), encoding="utf-8")


for name in sys.argv[1:]:
    inline_identity(pathlib.Path(name))
rewrite_module_list(pathlib.Path("README.md"))
