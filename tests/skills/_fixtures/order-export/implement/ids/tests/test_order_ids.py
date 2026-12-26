import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from order_ids import export_ids


class OrderIdsTests(unittest.TestCase):
    def test_ids_two_orders_joins_the_ids(self):
        self.assertEqual(export_ids([{"id": 1, "total": 1000}, {"id": 2, "total": 250}]), "1,2")


if __name__ == "__main__":
    unittest.main()
