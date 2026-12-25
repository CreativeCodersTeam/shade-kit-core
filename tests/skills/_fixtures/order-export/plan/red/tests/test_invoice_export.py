import unittest

import context  # noqa: F401
from invoice_export import export_invoices


class InvoiceExportTests(unittest.TestCase):
    def test_export_invoices_formula_in_number_is_escaped(self):
        self.assertEqual(export_invoices([{"number": "=1+1", "total": 5}]), "number,total,tax\n'=1+1,5,1\n")


if __name__ == "__main__":
    unittest.main()
