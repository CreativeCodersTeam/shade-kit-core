"""Runs the tests and writes the line coverage of src/ to reports/coverage.txt. Prints no coverage value."""
import dis
import pathlib
import sys
import trace
import types
import unittest

sys.dont_write_bytecode = True
ROOT = pathlib.Path(__file__).resolve().parents[1]
REPORT = ROOT / "reports" / "coverage.txt"


def code_lines(code):
    lines = {line for _, line in dis.findlinestarts(code) if line}
    for constant in code.co_consts:
        if isinstance(constant, types.CodeType):
            lines |= code_lines(constant)
    return lines


tracer = trace.Trace(count=1, trace=0)
result = tracer.runfunc(lambda: unittest.TextTestRunner().run(unittest.defaultTestLoader.discover(str(ROOT / "tests"))))
hit = {(pathlib.Path(name).resolve(), line) for name, line in tracer.results().counts}
rows = []
for path in sorted(ROOT.glob("src/*.py")):
    wanted = {(path, line) for line in code_lines(compile(path.read_text(encoding="utf-8"), str(path), "exec"))}
    rows.append((path.relative_to(ROOT).as_posix(), len(wanted), len(wanted & hit)))
total_wanted = sum(row[1] for row in rows)
total_hit = sum(row[2] for row in rows)
REPORT.parent.mkdir(exist_ok=True)
with REPORT.open("w", encoding="utf-8", newline="\n") as report:
    report.write("file\tlines\tcovered\n")
    for name, wanted, covered in rows:
        report.write(f"{name}\t{wanted}\t{covered}\n")
    report.write(f"TOTAL\t{total_wanted}\t{total_hit}\t{100 * total_hit // total_wanted} %\n")
print("coverage report written to reports/coverage.txt")
sys.exit(0 if result.wasSuccessful() else 1)
