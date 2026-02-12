"""FEMA flood hazard analyzer for calculating zone coverage within an AOI."""

import os
from typing import Any, Dict, List, Optional

import geopandas as gpd
import pandas as pd

from ..utils.geo import validate_aoi
from ._flood_constants import (
    COASTAL_ZONES,
    FLOODWAY_SUBTYPES,
    SFHA_ZONES,
    SUBTYPE_DESCRIPTIONS,
    ZONE_DESCRIPTIONS,
)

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


def _clip_to_aoi(
    data_gdf: gpd.GeoDataFrame, aoi_gdf: gpd.GeoDataFrame
) -> gpd.GeoDataFrame:
    """Clip data GeoDataFrame to AOI boundary."""
    if data_gdf.crs != aoi_gdf.crs:
        data_gdf = data_gdf.to_crs(aoi_gdf.crs)
    return gpd.clip(data_gdf, aoi_gdf)


def _get_zone_description(zone_code: str, subtype: Optional[str]) -> str:
    """Get human-readable description for a flood zone."""
    # Handle None/NaN subtype
    if subtype is None or (isinstance(subtype, float) and pd.isna(subtype)):
        subtype = None
    else:
        subtype = str(subtype)

    if subtype and subtype.upper() in SUBTYPE_DESCRIPTIONS:
        return SUBTYPE_DESCRIPTIONS[subtype.upper()]

    # Handle X zone variants
    if zone_code == "X":
        if subtype and "0.2" in subtype.upper():
            return ZONE_DESCRIPTIONS.get("X_SHADED", "")
        return ZONE_DESCRIPTIONS.get("X_UNSHADED", "")

    return ZONE_DESCRIPTIONS.get(zone_code, f"Flood Zone {zone_code}")


def _is_floodway(subtype: Optional[str]) -> bool:
    """Check if the zone subtype indicates a regulatory floodway."""
    if subtype is None or (isinstance(subtype, float) and pd.isna(subtype)):
        return False
    if not subtype:
        return False
    subtype_upper = str(subtype).upper()
    return any(fw in subtype_upper for fw in FLOODWAY_SUBTYPES)


def _analyze_flood_zones(
    clipped_gdf: gpd.GeoDataFrame, aoi_area_acres: float
) -> tuple[List[Dict[str, Any]], Dict[str, Any]]:
    """
    Analyze flood zones within the clipped data.

    Returns:
        Tuple of (zone_breakdown list, summary dict)
    """
    if clipped_gdf.empty:
        return [], {
            "aoi_area_acres": round(aoi_area_acres, 2),
            "sfha_area_acres": 0.0,
            "sfha_pct": 0.0,
            "floodway_area_acres": 0.0,
            "floodway_pct": 0.0,
        }

    # Project to Albers for area calculations
    gdf_albers = clipped_gdf.to_crs(_ALBERS_CRS)
    gdf_albers["area_acres"] = gdf_albers.geometry.area * _SQM_TO_ACRES

    # Get zone and subtype fields (handle case variations)
    zone_col = None
    subtype_col = None

    for col in clipped_gdf.columns:
        col_upper = col.upper()
        if col_upper == "FLD_ZONE":
            zone_col = col
        elif col_upper == "ZONE_SUBTY":
            subtype_col = col

    if zone_col is None:
        raise ValueError("FLD_ZONE field not found in flood hazard data")

    # Build zone breakdown
    zone_breakdown = []
    sfha_total = 0.0
    floodway_total = 0.0

    # Group by zone and subtype combination
    group_cols = [zone_col]
    if subtype_col:
        group_cols.append(subtype_col)

    for group_values, group_df in gdf_albers.groupby(group_cols, dropna=False):
        if len(group_cols) == 1:
            zone_code = group_values if isinstance(group_values, str) else str(group_values)
            subtype = None
        else:
            zone_code = group_values[0] if group_values[0] else ""
            subtype = group_values[1] if len(group_values) > 1 and group_values[1] else None

        zone_code = str(zone_code) if zone_code else ""
        area_acres = float(group_df["area_acres"].sum())
        area_pct = (area_acres / aoi_area_acres * 100) if aoi_area_acres > 0 else 0.0

        is_sfha = zone_code in SFHA_ZONES
        is_floodway = _is_floodway(subtype)

        if is_sfha:
            sfha_total += area_acres
        if is_floodway:
            floodway_total += area_acres

        zone_breakdown.append({
            "zone_code": zone_code,
            "subtype": subtype,
            "is_sfha": is_sfha,
            "is_floodway": is_floodway,
            "area_acres": round(area_acres, 2),
            "area_pct": round(area_pct, 1),
            "description": _get_zone_description(zone_code, subtype),
        })

    # Sort by area descending
    zone_breakdown.sort(key=lambda x: x["area_acres"], reverse=True)

    summary = {
        "aoi_area_acres": round(aoi_area_acres, 2),
        "sfha_area_acres": round(sfha_total, 2),
        "sfha_pct": round(sfha_total / aoi_area_acres * 100, 1) if aoi_area_acres > 0 else 0.0,
        "floodway_area_acres": round(floodway_total, 2),
        "floodway_pct": round(floodway_total / aoi_area_acres * 100, 1) if aoi_area_acres > 0 else 0.0,
    }

    return zone_breakdown, summary


def _analyze_firm_panels(firm_gdf: gpd.GeoDataFrame) -> List[Dict[str, Any]]:
    """Extract FIRM panel information from the FIRM Panels layer."""
    if firm_gdf.empty:
        return []

    panels = []
    seen_panels = set()

    # Find relevant columns (handle case variations)
    panel_col = None
    date_col = None

    for col in firm_gdf.columns:
        col_upper = col.upper()
        if col_upper == "FIRM_PAN":
            panel_col = col
        elif col_upper == "EFF_DATE":
            date_col = col

    if panel_col is None:
        return []

    for _, row in firm_gdf.iterrows():
        panel_id = row.get(panel_col)
        if panel_id and panel_id not in seen_panels:
            seen_panels.add(panel_id)
            eff_date = row.get(date_col) if date_col else None

            # Format date if present
            if eff_date:
                try:
                    eff_date = str(eff_date)[:10]  # YYYY-MM-DD
                except (TypeError, ValueError):
                    eff_date = None

            panels.append({
                "panel_id": str(panel_id),
                "effective_date": eff_date,
            })

    return panels


def _build_constraints(zone_breakdown: List[Dict[str, Any]]) -> Dict[str, bool]:
    """Build boolean constraint flags from zone breakdown."""
    in_sfha = any(z["is_sfha"] for z in zone_breakdown)
    in_floodway = any(z["is_floodway"] for z in zone_breakdown)
    in_coastal = any(z["zone_code"] in COASTAL_ZONES for z in zone_breakdown)

    return {
        "in_sfha": in_sfha,
        "in_floodway": in_floodway,
        "in_coastal_zone": in_coastal,
    }


def analyze_flood_hazards(
    aoi_path: str,
    fema_data_paths: Dict[str, str]
) -> Dict[str, Any]:
    """
    Analyze FEMA flood hazard data for a given AOI.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, etc.)
        fema_data_paths: Dict mapping layer names to file paths, as returned
                         by download_fema_data(). Expected keys:
                         - "Flood Hazard Zones": path to layer 28 data
                         - "FIRM Panels": path to layer 3 data (optional)

    Returns:
        Dict containing flood analysis results with structure:
        {
            "summary": {...},
            "zone_breakdown": [...],
            "firm_panels": [...],
            "constraints": {...}
        }

    Raises:
        ValueError: If AOI is invalid or required data is missing.
        FileNotFoundError: If specified data paths do not exist.
    """
    # Validate AOI
    aoi_gdf = validate_aoi(aoi_path)
    aoi_area_acres = _calculate_area_acres(aoi_gdf)

    # Check for required Flood Hazard Zones layer
    flood_zones_path = fema_data_paths.get("Flood Hazard Zones")
    if not flood_zones_path:
        raise ValueError("Flood Hazard Zones layer path is required in fema_data_paths")

    if not os.path.exists(flood_zones_path):
        raise FileNotFoundError(f"Flood Hazard Zones file not found: {flood_zones_path}")

    # Load and clip flood zones
    flood_gdf = gpd.read_file(flood_zones_path)
    clipped_flood = _clip_to_aoi(flood_gdf, aoi_gdf)

    # Analyze flood zones
    zone_breakdown, summary = _analyze_flood_zones(clipped_flood, aoi_area_acres)

    # Build constraints
    constraints = _build_constraints(zone_breakdown)

    # Analyze FIRM panels if available
    firm_panels = []
    firm_path = fema_data_paths.get("FIRM Panels")
    if firm_path and os.path.exists(firm_path):
        firm_gdf = gpd.read_file(firm_path)
        clipped_firm = _clip_to_aoi(firm_gdf, aoi_gdf)
        firm_panels = _analyze_firm_panels(clipped_firm)

    return {
        "summary": summary,
        "zone_breakdown": zone_breakdown,
        "firm_panels": firm_panels,
        "constraints": constraints,
    }
