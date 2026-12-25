"""CSV export of the invoices."""
from csv_text import to_csv


def export_invoices(invoices):
    """Return the invoices as CSV text."""
    return to_csv(["number", "total"], [[invoice["number"], invoice["total"]] for invoice in invoices])
