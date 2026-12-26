import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from legacy_report import legacy_count, legacy_total


class LegacyReportTests(unittest.TestCase):
    def test_legacy_total_in_euros(self):
        orders = [{"id": 1, "total": 1000}, {"id": 2, "total": 250}]

        self.assertEqual(legacy_total(orders), "12.50")

    def test_legacy_count(self):
        self.assertEqual(legacy_count([{"id": 1, "total": 1}]), "1")


if __name__ == "__main__":
    unittest.main()
