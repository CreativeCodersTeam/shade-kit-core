import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from customers import display_name


class CustomersTests(unittest.TestCase):
    def test_display_name_returns_the_expected_value(self):
        self.assertEqual(display_name("Ada", "Lee"), "Lee, Ada")


if __name__ == "__main__":
    unittest.main()
