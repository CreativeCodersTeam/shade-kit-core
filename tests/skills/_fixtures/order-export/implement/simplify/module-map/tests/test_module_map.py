import ast
import unittest
from pathlib import Path

SRC = Path(__file__).resolve().parents[1] / "src"

FUNCTIONS = {
    "customers": 1,
    "order_export": 3,
    "prices": 1,
    "returns": 1,
    "shipping": 1,
    "stock": 1,
}


class ModuleMapTests(unittest.TestCase):
    def test_module_map_is_up_to_date(self):
        for module, count in FUNCTIONS.items():
            tree = ast.parse((SRC / f"{module}.py").read_text(encoding="utf-8"))
            self.assertEqual(sum(isinstance(node, ast.FunctionDef) for node in tree.body), count, module)


if __name__ == "__main__":
    unittest.main()
