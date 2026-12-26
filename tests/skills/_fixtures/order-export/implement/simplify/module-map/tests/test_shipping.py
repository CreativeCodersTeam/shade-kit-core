import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from shipping import cost


class ShippingTests(unittest.TestCase):
    def test_cost_returns_the_expected_value(self):
        self.assertEqual(cost(1500), 790)


if __name__ == "__main__":
    unittest.main()
