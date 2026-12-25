"""Checks that every Python file parses. Changes no file."""
import ast
import pathlib

for path in sorted(pathlib.Path(__file__).resolve().parents[1].glob("*/*.py")):
    ast.parse(path.read_text(encoding="utf-8"), str(path))
print("lint: ok")
