import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from order_summary import export_summary


class OrderSummaryTests(unittest.TestCase):
    def test_summary_two_orders_counts_and_sums(self):
        orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]

        self.assertEqual(export_summary(orders), "orders: 2, total: 1250")

    def test_summary_no_orders_gives_zeros(self):
        self.assertEqual(export_summary([]), "orders: 0, total: 0")


if __name__ == "__main__":
    unittest.main()
