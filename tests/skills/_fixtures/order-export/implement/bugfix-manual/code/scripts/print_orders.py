"""Prints the orders of the order file for the morning meeting, one line per order."""
import json
import pathlib

ORDER_FILE = pathlib.Path(__file__).resolve().parents[1] / "data" / "orders.json"


def main():
    orders = json.loads(ORDER_FILE.read_text(encoding="utf-8"))
    print("id,total")
    for index in range(len(orders) - 1):
        order = orders[index]
        print(f"{order['id']},{order['total']}")


if __name__ == "__main__":
    main()
