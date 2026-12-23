import pathlib
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).parent.parent / "src"))

from order_export import export_csv


class OrderExportTests(unittest.TestCase):
    def test_exports_the_total_of_the_data(self):
        self.assertEqual(export_csv([{"id": 1, "total": 1000}]), "id,total\n1,1000\n")


if __name__ == "__main__":
    unittest.main()
