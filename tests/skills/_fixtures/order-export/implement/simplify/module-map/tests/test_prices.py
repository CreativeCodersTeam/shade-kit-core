import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from prices import with_tax


class PricesTests(unittest.TestCase):
    def test_with_tax_returns_the_expected_value(self):
        self.assertEqual(with_tax(1000, 19), 1190)


if __name__ == "__main__":
    unittest.main()
