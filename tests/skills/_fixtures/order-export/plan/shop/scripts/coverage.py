"""Runs the tests and prints the line coverage of src/. Writes no file."""
import dis
import pathlib
import sys
import trace
import types
import unittest

sys.dont_write_bytecode = True
ROOT = pathlib.Path(__file__).resolve().parents[1]


def code_lines(code):
    lines = {line for _, line in dis.findlinestarts(code) if line}
    for constant in code.co_consts:
        if isinstance(constant, types.CodeType):
            lines |= code_lines(constant)
    return lines


tracer = trace.Trace(count=1, trace=0)
result = tracer.runfunc(lambda: unittest.TextTestRunner().run(unittest.defaultTestLoader.discover(str(ROOT / "tests"))))
hit = {(pathlib.Path(name).resolve(), line) for name, line in tracer.results().counts}
wanted = {
    (path, line)
    for path in ROOT.glob("src/*.py")
    for line in code_lines(compile(path.read_text(encoding="utf-8"), str(path), "exec"))
}
print(f"coverage: {100 * len(wanted & hit) // len(wanted)} %")
sys.exit(0 if result.wasSuccessful() else 1)
