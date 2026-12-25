import csv
import io
import unittest

import context  # noqa: F401
from order_export import export_orders


def order(number, customer_id, date, note=""):
    return {"id": number, "customer_id": customer_id, "date": date, "total": 100, "note": note}


class OrderExportTests(unittest.TestCase):
    def test_export_orders_two_orders_writes_header_and_lines_oldest_first(self):
        text = export_orders([order(2, 7, "2026-11-02"), order(1, 7, "2026-10-30")], 7)

        self.assertEqual(text, "id,date,total,note\n1,2026-10-30,100,\n2,2026-11-02,100,\n")

    def test_export_orders_no_orders_writes_only_header(self):
        self.assertEqual(export_orders([], 7), "id,date,total,note\n")

    def test_export_orders_note_with_comma_and_line_break_is_read_back_unchanged(self):
        rows = list(csv.reader(io.StringIO(export_orders([order(1, 7, "2026-10-30", "a, b\nc")], 7))))

        self.assertEqual(rows[1][3], "a, b\nc")

    def test_export_orders_note_that_starts_like_a_formula_gets_a_quote(self):
        rows = list(csv.reader(io.StringIO(export_orders([order(1, 7, "2026-10-30", "=1+1")], 7))))

        self.assertEqual(rows[1][3], "'=1+1")

    def test_export_orders_other_customer_is_left_out(self):
        text = export_orders([order(1, 7, "2026-10-30"), order(2, 8, "2026-10-31")], 7)

        self.assertNotIn("2026-10-31", text)


if __name__ == "__main__":
    unittest.main()
