from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any

from openpyxl import Workbook

FIELDS = [
    ("instrument", "Instrument"),
    ("book", "Book"),
    ("page", "Page"),
    ("reception", "Reception"),
    ("document_date", "Document Date"),
    ("filing_date", "Filing Date"),
    ("grantor", "Grantor"),
    ("grantee", "Grantee"),
    ("legal_description", "Legal Description"),
    ("comments", "Comments"),
]


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Write title research records to runsheet-style XLSX.")
    parser.add_argument("parsed_json", help="Parsed output JSON path.")
    parser.add_argument("output_xlsx", help="Output XLSX path.")
    return parser.parse_args()


def main() -> None:
    args = parse_args()
    payload = json.loads(Path(args.parsed_json).read_text(encoding="utf-8"))

    if not isinstance(payload, dict):
        raise ValueError("Parsed output must be a JSON object.")

    records = payload.get("records")
    if not isinstance(records, list):
        records = []

    workbook = Workbook()
    worksheet = workbook.active
    worksheet.title = "Runsheet"
    worksheet.append([label for _, label in FIELDS])

    for row in sort_records(records):
        worksheet.append([string_or_none(row.get(field)) for field, _ in FIELDS])

    output_path = Path(args.output_xlsx)
    output_path.parent.mkdir(parents=True, exist_ok=True)
    workbook.save(output_path)
    print(f"Wrote {output_path}")


def sort_records(records: list[Any]) -> list[dict[str, Any]]:
    filtered = [record for record in records if isinstance(record, dict)]

    def sort_key(record: dict[str, Any]) -> tuple[int, str]:
        reception = string_or_none(record.get("reception"))
        if reception is None:
            return (1, "")
        return (0, f"{int(reception):012d}") if reception.isdigit() else (1, reception)

    return sorted(filtered, key=sort_key)


def string_or_none(value: Any) -> str | None:
    if value is None:
        return None
    text = str(value).strip()
    return text if text else None


if __name__ == "__main__":
    main()
