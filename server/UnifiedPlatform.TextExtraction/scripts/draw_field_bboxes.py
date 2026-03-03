from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any

from PIL import Image, ImageDraw, ImageFont

FIELD_COLORS = {
    "instrument": "#e63946",
    "book": "#1d3557",
    "page": "#457b9d",
    "document_date": "#2a9d8f",
    "filing_date": "#00a86b",
    "grantor": "#f4a261",
    "grantee": "#e76f51",
    "legal_description": "#7b2cbf",
}
EPSILON = 1e-6


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Draw extracted field bounding boxes on page images.")
    parser.add_argument("parsed_json", help="Path to parsed output JSON.")
    parser.add_argument("images_manifest_json", help="Path to JSON array of source image paths ordered by page.")
    parser.add_argument("--out-dir", required=True, help="Output directory for annotated images.")
    return parser.parse_args()


def main() -> None:
    args = parse_args()
    payload = json.loads(Path(args.parsed_json).read_text(encoding="utf-8"))
    image_paths = json.loads(Path(args.images_manifest_json).read_text(encoding="utf-8"))

    if not isinstance(payload, dict):
        raise ValueError("Parsed output must be a JSON object.")
    if not isinstance(image_paths, list):
        raise ValueError("Image manifest must be a JSON array.")

    page_images: list[Path] = []
    for raw_path in image_paths:
        if not isinstance(raw_path, str):
            continue
        path = Path(raw_path)
        if path.exists() and path.is_file():
            page_images.append(path)

    if not page_images:
        raise ValueError("No valid image files were found in the image manifest.")

    page_boxes = collect_page_boxes(payload)
    output_dir = Path(args.out_dir)
    output_dir.mkdir(parents=True, exist_ok=True)

    for idx, image_path in enumerate(page_images):
        page_number = idx + 1
        boxes = page_boxes.get(page_number, [])
        output_path = output_dir / f"{image_path.stem}_bbox.png"
        draw_boxes(image_path, boxes, output_path)
        print(f"Wrote {output_path} ({len(boxes)} boxes)")


def collect_page_boxes(payload: dict[str, Any]) -> dict[int, list[dict[str, Any]]]:
    records = payload.get("records")
    if not isinstance(records, list):
        return {}

    grouped: dict[int, list[dict[str, Any]]] = {}
    for record_index, record in enumerate(records):
        if not isinstance(record, dict):
            continue
        bboxes = record.get("field_bboxes")
        if not isinstance(bboxes, dict):
            continue
        for field, raw_box in bboxes.items():
            box = coerce_box(raw_box)
            if box is None:
                continue
            grouped.setdefault(box["page"], []).append(
                {
                    "field": str(field),
                    "record_index": record_index + 1,
                    "x": box["x"],
                    "y": box["y"],
                    "width": box["width"],
                    "height": box["height"],
                    "coord_space": box["coord_space"],
                }
            )
    return grouped


def coerce_box(raw_box: Any) -> dict[str, Any] | None:
    if not isinstance(raw_box, dict):
        return None

    try:
        page = int(raw_box.get("page"))
    except (TypeError, ValueError):
        return None
    if page < 1:
        return None

    coords = _extract_box_xywh(raw_box)
    if coords is None:
        return None
    x, y, width, height = coords

    coord_space = _classify_coord_space(x=x, y=y, width=width, height=height)
    return {"page": page, "x": x, "y": y, "width": width, "height": height, "coord_space": coord_space}


def _extract_box_xywh(raw_box: dict[str, Any]) -> tuple[float, float, float, float] | None:
    x = _coerce_float(raw_box.get("x"))
    y = _coerce_float(raw_box.get("y"))
    width = _coerce_float(raw_box.get("width"))
    height = _coerce_float(raw_box.get("height"))

    if None in {x, y, width, height}:
        x1 = _coerce_float(raw_box.get("x1"))
        y1 = _coerce_float(raw_box.get("y1"))
        x2 = _coerce_float(raw_box.get("x2"))
        y2 = _coerce_float(raw_box.get("y2"))
        if None in {x1, y1, x2, y2}:
            return None
        x = min(x1, x2)
        y = min(y1, y2)
        width = abs(x2 - x1)
        height = abs(y2 - y1)

    if width <= 0 or height <= 0:
        return None
    return x, y, width, height


def _classify_coord_space(*, x: float, y: float, width: float, height: float) -> str:
    if _is_normalized_bbox(x=x, y=y, width=width, height=height):
        return "normalized"
    if _is_scale1000_bbox(x=x, y=y, width=width, height=height):
        return "scale1000"
    return "pixel"


def _is_normalized_bbox(*, x: float, y: float, width: float, height: float) -> bool:
    if x < 0 or y < 0 or width <= 0 or height <= 0:
        return False
    if x > 1 + EPSILON or y > 1 + EPSILON:
        return False
    if width > 1 + EPSILON or height > 1 + EPSILON:
        return False
    if x + width > 1 + EPSILON or y + height > 1 + EPSILON:
        return False
    return True


def _is_scale1000_bbox(*, x: float, y: float, width: float, height: float) -> bool:
    values = (x, y, width, height)
    if any(value < 0 for value in values):
        return False
    if any(value > 1000 + EPSILON for value in values):
        return False
    if not any(value > 1 for value in values):
        return False
    if x + width > 1000 + EPSILON or y + height > 1000 + EPSILON:
        return False
    return True


def draw_boxes(image_path: Path, boxes: list[dict[str, Any]], output_path: Path) -> None:
    with Image.open(image_path) as image:
        draw = ImageDraw.Draw(image)
        font = ImageFont.load_default()
        line_width = max(2, round(min(image.width, image.height) / 400))

        for item in boxes:
            x0, y0, x1, y1 = _item_to_pixel_box(item=item, image_width=image.width, image_height=image.height)
            x0, y0, x1, y1 = _clamp_pixel_box(
                x0=x0,
                y0=y0,
                x1=x1,
                y1=y1,
                image_width=image.width,
                image_height=image.height,
            )

            field = str(item["field"])
            rec_idx = int(item["record_index"])
            label = f"r{rec_idx}:{field}"
            color = FIELD_COLORS.get(field, "#ff006e")

            draw.rectangle([x0, y0, x1, y1], outline=color, width=line_width)
            label_x0, label_y0, label_x1, label_y1 = _label_background_rect(
                draw=draw,
                font=font,
                label=label,
                x0=x0,
                y0=y0,
                image_width=image.width,
            )
            draw.rectangle([label_x0, label_y0, label_x1, label_y1], fill=color)
            draw.text((label_x0 + 3, label_y0 + 2), label, fill="white", font=font)

        output_path.parent.mkdir(parents=True, exist_ok=True)
        image.save(output_path)


def _item_to_pixel_box(*, item: dict[str, Any], image_width: int, image_height: int) -> tuple[int, int, int, int]:
    x = float(item["x"])
    y = float(item["y"])
    width = float(item["width"])
    height = float(item["height"])
    coord_space = str(item.get("coord_space", "normalized"))

    if coord_space == "pixel":
        x0 = int(round(x))
        y0 = int(round(y))
        x1 = int(round(x + width))
        y1 = int(round(y + height))
        return x0, y0, x1, y1

    if coord_space == "scale1000":
        x = x / 1000.0 if x > 1 else x
        y = y / 1000.0 if y > 1 else y
        width = width / 1000.0 if width > 1 else width
        height = height / 1000.0 if height > 1 else height

    x = max(0.0, min(1.0, x))
    y = max(0.0, min(1.0, y))
    width = max(0.0, min(1.0 - x, width))
    height = max(0.0, min(1.0 - y, height))

    x0 = int(round(x * image_width))
    y0 = int(round(y * image_height))
    x1 = int(round((x + width) * image_width))
    y1 = int(round((y + height) * image_height))
    return x0, y0, x1, y1


def _clamp_pixel_box(
    *,
    x0: int,
    y0: int,
    x1: int,
    y1: int,
    image_width: int,
    image_height: int,
) -> tuple[int, int, int, int]:
    x0 = max(0, min(image_width - 1, x0))
    y0 = max(0, min(image_height - 1, y0))
    x1 = max(0, min(image_width - 1, x1))
    y1 = max(0, min(image_height - 1, y1))
    if x1 <= x0:
        x1 = min(image_width - 1, x0 + 1)
    if y1 <= y0:
        y1 = min(image_height - 1, y0 + 1)
    return x0, y0, x1, y1


def _label_background_rect(
    *,
    draw: ImageDraw.ImageDraw,
    font: ImageFont.ImageFont,
    label: str,
    x0: int,
    y0: int,
    image_width: int,
) -> tuple[int, int, int, int]:
    text_bbox = draw.textbbox((0, 0), label, font=font)
    label_w = text_bbox[2] - text_bbox[0]
    label_h = text_bbox[3] - text_bbox[1]
    label_x0 = max(0, min(image_width - label_w - 6, x0))
    label_y0 = max(0, y0 - label_h - 6)
    label_x1 = label_x0 + label_w + 6
    label_y1 = label_y0 + label_h + 4
    return label_x0, label_y0, label_x1, label_y1


def _coerce_float(value: Any) -> float | None:
    try:
        return float(value)
    except (TypeError, ValueError):
        return None


if __name__ == "__main__":
    main()
