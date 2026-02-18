"""Wetlands analyzer for calculating wetland type coverage within an AOI."""

import os
from typing import Any, Dict, List

import geopandas as gpd

# Albers Equal Area projection for accurate area calculations in CONUS
_ALBERS_CRS = "EPSG:5070"

# Conversion factor: square meters to acres
_SQM_TO_ACRES = 0.000247105


def _calculate_area_acres(gdf: gpd.GeoDataFrame) -> float:
    """Calculate total area of a GeoDataFrame in acres using Albers projection."""
    if gdf.empty:
        return 0.0
    gdf_albers = gdf.to_crs(_ALBERS_CRS)
    return float(gdf_albers.geometry.area.sum() * _SQM_TO_ACRES)


def analyze_wetlands(
    wetlands_path: str,
    aoi_gdf: gpd.GeoDataFrame
) -> Dict[str, Any]:
    """
    Analyze wetlands data and return summary for report.

    Args:
        wetlands_path: Path to the wetlands shapefile/geopackage.
        aoi_gdf: GeoDataFrame containing the AOI geometry.

    Returns:
        Dict containing wetlands analysis results with structure:
        {
            "summary": {"total_acres": float, "total_pct": float},
            "types": [{"wetland_type": str, "acres": float, "pct": float}, ...]
        }

    Raises:
        FileNotFoundError: If wetlands file does not exist.
    """
    if not os.path.exists(wetlands_path):
        raise FileNotFoundError(f"Wetlands file not found: {wetlands_path}")

    # Calculate AOI area
    aoi_area_acres = _calculate_area_acres(aoi_gdf)
    if aoi_area_acres == 0:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0},
            "types": []
        }

    # Load wetlands data
    wetlands_gdf = gpd.read_file(wetlands_path)

    if wetlands_gdf.empty:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0},
            "types": []
        }

    # Ensure same CRS for clipping
    if wetlands_gdf.crs != aoi_gdf.crs:
        wetlands_gdf = wetlands_gdf.to_crs(aoi_gdf.crs)

    # Clip wetlands to AOI
    clipped = gpd.clip(wetlands_gdf, aoi_gdf)

    if clipped.empty:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0},
            "types": []
        }

    # Project to Albers for area calculations
    clipped_albers = clipped.to_crs(_ALBERS_CRS)
    clipped_albers["calc_acres"] = clipped_albers.geometry.area * _SQM_TO_ACRES

    # Find WETLAND_TYPE column (handle case variations)
    type_col = None
    for col in clipped.columns:
        if col.upper() == "WETLAND_TYPE":
            type_col = col
            break

    if type_col is None:
        # Fall back to using "Other" if no type column found
        type_col = "WETLAND_TYPE"
        clipped_albers[type_col] = "Other"

    # Group by wetland type
    types: List[Dict[str, Any]] = []
    total_acres = 0.0

    for wetland_type, group_df in clipped_albers.groupby(type_col, dropna=False):
        # Handle None/NaN type names
        if wetland_type is None or (isinstance(wetland_type, float) and str(wetland_type) == "nan"):
            wetland_type = "Other"

        acres = float(group_df["calc_acres"].sum())
        total_acres += acres
        pct = (acres / aoi_area_acres * 100) if aoi_area_acres > 0 else 0.0

        types.append({
            "wetland_type": str(wetland_type),
            "acres": round(acres, 2),
            "pct": round(pct, 2)
        })

    # Sort by acres descending
    types.sort(key=lambda x: x["acres"], reverse=True)

    # Calculate total percentage
    total_pct = (total_acres / aoi_area_acres * 100) if aoi_area_acres > 0 else 0.0

    return {
        "summary": {
            "total_acres": round(total_acres, 2),
            "total_pct": round(total_pct, 2)
        },
        "types": types
    }
