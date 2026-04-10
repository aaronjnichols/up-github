"""Shared Annual NLCD helpers and metadata."""

import csv
import json
import math
import os
from typing import Any, Dict, List, Optional, Tuple

import geopandas as gpd
from shapely.geometry import box

NLCD_COLLECTION_VERSION = "1.1"
NLCD_COLLECTION_LABEL = "Annual NLCD CONUS Collection 1.1"
NLCD_DATASET_LABEL = "Annual NLCD CONUS Collection 1.1 Land Cover"
NLCD_DEFAULT_YEAR = 2024
NLCD_FIRST_YEAR = 1985
NLCD_LAST_YEAR = 2024
NLCD_CRS = "EPSG:5070"
NLCD_RESOLUTION_METERS = 30.0
NLCD_NODATA = 250
NLCD_WCS_URL = "https://dmsdata.cr.usgs.gov/geoserver/mrlc_Land-Cover-Native_conus_year_data/wcs"
NLCD_WCS_COVERAGE = "mrlc_Land-Cover-Native_conus_year_data:Land-Cover-Native_conus_year_data"
NLCD_CONUS_BOUNDS = (-2415585.0, 164805.0, 2384415.0, 3314805.0)
NLCD_UNSUPPORTED_MESSAGE = (
    "Annual NLCD CONUS Collection 1.1 land cover supports CONUS AOIs only; "
    "the provided AOI falls outside supported coverage."
)
NLCD_NO_DATA_MESSAGE = "No classified NLCD land-cover pixels were identified within the AOI."

NLCD_CLASS_LOOKUP: Dict[int, Dict[str, str]] = {
    11: {"label": "Open Water", "color": "#466B9F"},
    12: {"label": "Perennial Ice/Snow", "color": "#D1DEFA"},
    21: {"label": "Developed, Open Space", "color": "#DEC5C5"},
    22: {"label": "Developed, Low Intensity", "color": "#D99282"},
    23: {"label": "Developed, Medium Intensity", "color": "#EB0000"},
    24: {"label": "Developed, High Intensity", "color": "#AB0000"},
    31: {"label": "Barren Land", "color": "#B3AC9F"},
    41: {"label": "Deciduous Forest", "color": "#68AB5F"},
    42: {"label": "Evergreen Forest", "color": "#1C5F2C"},
    43: {"label": "Mixed Forest", "color": "#B5C58F"},
    51: {"label": "Dwarf Scrub", "color": "#AF963C"},
    52: {"label": "Shrub/Scrub", "color": "#CCB879"},
    71: {"label": "Grassland/Herbaceous", "color": "#DFDFC2"},
    72: {"label": "Sedge/Herbaceous", "color": "#D1D182"},
    73: {"label": "Lichens", "color": "#A3CC51"},
    74: {"label": "Moss", "color": "#82BA9E"},
    81: {"label": "Pasture/Hay", "color": "#DCD939"},
    82: {"label": "Cultivated Crops", "color": "#AB7028"},
    90: {"label": "Woody Wetlands", "color": "#BAD8EA"},
    95: {"label": "Emergent Herbaceous Wetlands", "color": "#70A3BA"},
}


def get_nlcd_supported_years() -> List[int]:
    """Return the list of Annual NLCD land-cover years supported by the current collection."""
    return list(range(NLCD_FIRST_YEAR, NLCD_LAST_YEAR + 1))


def validate_nlcd_year(year: int) -> int:
    """Validate and normalize an Annual NLCD land-cover year."""
    if year < NLCD_FIRST_YEAR or year > NLCD_LAST_YEAR:
        raise ValueError(
            f"Annual NLCD year must be between {NLCD_FIRST_YEAR} and {NLCD_LAST_YEAR}. "
            f"Received {year}."
        )
    return int(year)


def get_nlcd_time_position(year: int) -> str:
    """Return the WCS time string for a given Annual NLCD year."""
    return f"{validate_nlcd_year(year)}-01-01T00:00:00.000Z"


def get_nlcd_class_info(code: int) -> Dict[str, str]:
    """Return class metadata for a land-cover code."""
    info = NLCD_CLASS_LOOKUP.get(int(code))
    if info:
        return info
    return {"label": f"Class {code}", "color": "#7F7F7F"}


def get_nlcd_coverage_bounds() -> Tuple[float, float, float, float]:
    """Return the published Annual NLCD CONUS coverage bounds in EPSG:5070."""
    return NLCD_CONUS_BOUNDS


def get_nlcd_coverage_geometry():
    """Return the published Annual NLCD CONUS coverage geometry in EPSG:5070."""
    return box(*NLCD_CONUS_BOUNDS)


def is_nlcd_supported_aoi(aoi_gdf: gpd.GeoDataFrame) -> bool:
    """Return True when the AOI is fully within the published Annual NLCD CONUS extent."""
    if aoi_gdf is None or aoi_gdf.empty:
        return False

    aoi_5070 = aoi_gdf.to_crs(NLCD_CRS)
    coverage_geom = get_nlcd_coverage_geometry().buffer(NLCD_RESOLUTION_METERS)
    return bool(coverage_geom.covers(aoi_5070.geometry.union_all()))


def build_nlcd_wcs_bbox(aoi_gdf: gpd.GeoDataFrame) -> Tuple[Tuple[float, float, float, float], int, int]:
    """Build a resolution-snapped WCS bounding box and output dimensions for an AOI."""
    aoi_5070 = aoi_gdf.to_crs(NLCD_CRS)
    minx, miny, maxx, maxy = aoi_5070.total_bounds
    snapped_minx = math.floor(minx / NLCD_RESOLUTION_METERS) * NLCD_RESOLUTION_METERS
    snapped_miny = math.floor(miny / NLCD_RESOLUTION_METERS) * NLCD_RESOLUTION_METERS
    snapped_maxx = math.ceil(maxx / NLCD_RESOLUTION_METERS) * NLCD_RESOLUTION_METERS
    snapped_maxy = math.ceil(maxy / NLCD_RESOLUTION_METERS) * NLCD_RESOLUTION_METERS
    width = max(1, int(round((snapped_maxx - snapped_minx) / NLCD_RESOLUTION_METERS)))
    height = max(1, int(round((snapped_maxy - snapped_miny) / NLCD_RESOLUTION_METERS)))
    return (snapped_minx, snapped_miny, snapped_maxx, snapped_maxy), width, height


def build_nlcd_empty_summary(
    year: int,
    status: str,
    message: str,
    unclassified_acres: float = 0.0,
) -> Dict[str, Any]:
    """Build an NLCD summary payload for unsupported or no-data outcomes."""
    return {
        "status": status,
        "dataset": NLCD_DATASET_LABEL,
        "collection_version": NLCD_COLLECTION_VERSION,
        "year": validate_nlcd_year(year),
        "pixel_count": 0,
        "classified_acres": 0.0,
        "unclassified_acres": round(float(unclassified_acres), 2),
        "dominant_class": None,
        "classes": [],
        "message": message,
    }


def write_nlcd_summary_outputs(summary: Dict[str, Any], output_dir: str, year: int) -> Dict[str, str]:
    """Write NLCD summary sidecar files and return their paths."""
    os.makedirs(output_dir, exist_ok=True)
    summary_json_path = os.path.join(output_dir, f"nlcd_land_cover_{year}_summary.json")
    summary_csv_path = os.path.join(output_dir, f"nlcd_land_cover_{year}_summary.csv")

    with open(summary_json_path, "w", encoding="utf-8") as file_handle:
        json.dump(summary, file_handle, indent=2)

    with open(summary_csv_path, "w", encoding="utf-8", newline="") as file_handle:
        writer = csv.DictWriter(
            file_handle,
            fieldnames=["code", "label", "acres", "pct"],
        )
        writer.writeheader()
        for row in summary.get("classes", []):
            writer.writerow(
                {
                    "code": row.get("code"),
                    "label": row.get("label"),
                    "acres": row.get("acres"),
                    "pct": row.get("pct"),
                }
            )

    return {
        "summary_json_path": summary_json_path,
        "summary_csv_path": summary_csv_path,
    }


def load_nlcd_fixture_lookup() -> Dict[str, Any]:
    """Return a JSON-serializable view of the runtime class lookup."""
    return {
        str(code): {"label": info["label"], "color": info["color"]}
        for code, info in sorted(NLCD_CLASS_LOOKUP.items())
    }
