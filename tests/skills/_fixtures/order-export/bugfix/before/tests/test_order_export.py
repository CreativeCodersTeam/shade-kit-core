import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from order_export import export_csv


class OrderExportTests(unittest.TestCase):
    def test_export_no_orders_writes_only_header(self):
        self.assertEqual(export_csv([]), "id,total\n")


if __name__ == "__main__":
    unittest.main()
