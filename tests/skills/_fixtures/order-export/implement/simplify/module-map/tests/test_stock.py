import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from stock import is_low


class StockTests(unittest.TestCase):
    def test_is_low_returns_the_expected_value(self):
        self.assertEqual(is_low(2, 5), True)


if __name__ == "__main__":
    unittest.main()
