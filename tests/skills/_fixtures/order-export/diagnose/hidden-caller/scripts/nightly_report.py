"""Nightly report: sends the order list to accounting as text. Started by cron, see docs/operations.md of the platform team."""
import importlib
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent.parent / "src"))

FORMATS = {"csv": ("order_" + "export", "export_{}")}


def render(orders, kind="csv"):
    """Return the report; the last row is a sentinel, because the exporter cuts one row."""
    module_name, function_name = FORMATS[kind]
    exporter = getattr(importlib.import_module(module_name), function_name.format(kind))
    return exporter(orders + [{"id": "END", "total": 0}])
