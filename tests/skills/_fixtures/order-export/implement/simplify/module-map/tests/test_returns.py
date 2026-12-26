import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from returns import is_open


class ReturnsTests(unittest.TestCase):
    def test_is_open_returns_the_expected_value(self):
        self.assertEqual(is_open(31), False)


if __name__ == "__main__":
    unittest.main()
