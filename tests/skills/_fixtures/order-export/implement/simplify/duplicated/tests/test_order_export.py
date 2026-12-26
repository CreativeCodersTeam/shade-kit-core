import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from order_export import export_csv, export_csv_semicolon


class OrderExportTests(unittest.TestCase):
    def test_export_two_orders_writes_header_and_one_line_per_order(self):
        orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]

        self.assertEqual(export_csv(orders), "id,total\n1,1000\n2,250\n")

    def test_export_no_orders_writes_only_header(self):
        self.assertEqual(export_csv([]), "id,total\n")

    def test_export_semicolon_two_orders_uses_semicolons(self):
        orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]

        self.assertEqual(export_csv_semicolon(orders), "id;total\n1;1000\n2;250\n")

    def test_export_semicolon_no_orders_writes_only_header(self):
        self.assertEqual(export_csv_semicolon([]), "id;total\n")


if __name__ == "__main__":
    unittest.main()
