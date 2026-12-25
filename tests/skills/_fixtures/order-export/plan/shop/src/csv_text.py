"""CSV text for all exports."""
import csv
import io

FORMULA_STARTS = ("=", "+", "-", "@")


def to_csv(header, rows):
    """Return header and rows as CSV text; a cell that a spreadsheet would run as a formula gets a leading quote."""
    buffer = io.StringIO()
    writer = csv.writer(buffer, lineterminator="\n")
    writer.writerow(header)
    writer.writerows([_safe(cell) for cell in row] for row in rows)
    return buffer.getvalue()


def _safe(cell):
    text = str(cell)
    return "'" + text if isinstance(cell, str) and text.startswith(FORMULA_STARTS) else text
