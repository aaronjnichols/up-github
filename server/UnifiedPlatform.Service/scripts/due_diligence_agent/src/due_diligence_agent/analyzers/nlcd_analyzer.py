"""Annual NLCD land-cover analyzer."""

import os
from typing import Any, Dict, List, Optional

import numpy as np
import rasterio

from ..utils.nlcd import (
    NLCD_DATASET_LABEL,
    NLCD_NODATA,
    build_nlcd_empty_summary,
    get_nlcd_class_info,
    validate_nlcd_year,
)

_SQM_TO_ACRES = 0.000247105


def _get_raster_year(dataset: rasterio.io.DatasetReader, year: Optional[int]) -> Optional[int]:
    """Resolve the NLCD year from an explicit value or raster tags."""
    if year is not None:
        return validate_nlcd_year(int(year))

    tag_value = dataset.tags().get("year")
    if tag_value:
        try:
            return validate_nlcd_year(int(tag_value))
        except ValueError:
            return None

    return None


def analyze_nlcd_land_cover(nlcd_path: str, year: Optional[int] = None) -> Dict[str, Any]:
    """
    Analyze a clipped NLCD land-cover raster and return acreage and percentage summaries.

    Args:
        nlcd_path: Path to the clipped Annual NLCD GeoTIFF.
        year: Optional explicit NLCD year override.

    Returns:
        Dict with normalized NLCD summary fields.

    Raises:
        FileNotFoundError: If the NLCD raster does not exist.
    """
    if not os.path.exists(nlcd_path):
        raise FileNotFoundError(f"NLCD raster not found: {nlcd_path}")

    with rasterio.open(nlcd_path) as dataset:
        resolved_year = _get_raster_year(dataset, year)
        array = dataset.read(1, masked=True)
        nodata_value = dataset.nodata if dataset.nodata is not None else NLCD_NODATA
        pixel_area_acres = abs(dataset.transform.a * dataset.transform.e) * _SQM_TO_ACRES

    mask = np.ma.getmaskarray(array)
    filled = np.ma.filled(array, fill_value=nodata_value)
    valid_mask = (~mask) & (filled != nodata_value)
    valid_values = filled[valid_mask]
    pixel_count = int(valid_values.size)
    unclassified_pixels = int(mask.sum() + np.count_nonzero((~mask) & (filled == nodata_value)))
    unclassified_acres = unclassified_pixels * pixel_area_acres

    if pixel_count == 0:
        return build_nlcd_empty_summary(
            year=resolved_year or year or 2024,
            status="no_data",
            message="No classified NLCD land-cover pixels were identified within the AOI.",
            unclassified_acres=unclassified_acres,
        )

    codes, counts = np.unique(valid_values.astype(np.int32), return_counts=True)
    classes: List[Dict[str, Any]] = []
    classified_acres = pixel_count * pixel_area_acres

    for code, count in zip(codes.tolist(), counts.tolist()):
        info = get_nlcd_class_info(code)
        acres = count * pixel_area_acres
        pct = (acres / classified_acres * 100.0) if classified_acres else 0.0
        classes.append(
            {
                "code": int(code),
                "label": info["label"],
                "acres": round(acres, 2),
                "pct": round(pct, 2),
            }
        )

    classes.sort(key=lambda item: (-item["acres"], item["code"]))
    dominant_class = classes[0] if classes else None

    return {
        "status": "ok",
        "dataset": NLCD_DATASET_LABEL,
        "collection_version": "1.1",
        "year": resolved_year,
        "pixel_count": pixel_count,
        "classified_acres": round(classified_acres, 2),
        "unclassified_acres": round(unclassified_acres, 2),
        "dominant_class": dominant_class,
        "classes": classes,
    }
