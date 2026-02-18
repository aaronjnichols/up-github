"""Endangered species critical habitat analyzer for calculating coverage within an AOI."""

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


def analyze_critical_habitat(
    habitat_path: str,
    aoi_gdf: gpd.GeoDataFrame
) -> Dict[str, Any]:
    """
    Analyze critical habitat data and return summary for report.

    Args:
        habitat_path: Path to the critical habitat shapefile/geopackage.
        aoi_gdf: GeoDataFrame containing the AOI geometry.

    Returns:
        Dict containing critical habitat analysis results with structure:
        {
            "summary": {
                "total_acres": float,
                "total_pct": float,
                "species_count": int
            },
            "species": [
                {
                    "common_name": str,
                    "scientific_name": str,
                    "listing_status": str,
                    "acres": float,
                    "pct": float
                },
                ...
            ]
        }

    Raises:
        FileNotFoundError: If habitat file does not exist.
    """
    if not os.path.exists(habitat_path):
        raise FileNotFoundError(f"Critical habitat file not found: {habitat_path}")

    # Calculate AOI area
    aoi_area_acres = _calculate_area_acres(aoi_gdf)
    if aoi_area_acres == 0:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0, "species_count": 0},
            "species": []
        }

    # Load habitat data
    habitat_gdf = gpd.read_file(habitat_path)

    if habitat_gdf.empty:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0, "species_count": 0},
            "species": []
        }

    # Ensure same CRS for clipping
    if habitat_gdf.crs != aoi_gdf.crs:
        habitat_gdf = habitat_gdf.to_crs(aoi_gdf.crs)

    # Clip habitat to AOI
    clipped = gpd.clip(habitat_gdf, aoi_gdf)

    if clipped.empty:
        return {
            "summary": {"total_acres": 0.0, "total_pct": 0.0, "species_count": 0},
            "species": []
        }

    # Project to Albers for area calculations
    clipped_albers = clipped.to_crs(_ALBERS_CRS)
    clipped_albers["calc_acres"] = clipped_albers.geometry.area * _SQM_TO_ACRES

    # Find common name column (handle case variations)
    comname_col = None
    for col in clipped.columns:
        if col.upper() == "COMNAME":
            comname_col = col
            break

    # Find scientific name column
    sciname_col = None
    for col in clipped.columns:
        if col.upper() == "SCINAME":
            sciname_col = col
            break

    # Find listing status column - prefer listing_status over status
    # 'listing_status' contains ESA status (Endangered/Threatened)
    # 'status' often contains designation status (Final/Proposed)
    listing_col = None
    for col in clipped.columns:
        if col.upper() in ("LISTING_STATUS",):
            listing_col = col
            break
    if listing_col is None:
        for col in clipped.columns:
            if col.upper() in ("LISTING_ST", "STATUS"):
                listing_col = col
                break

    # If no common name column, use "Unknown Species"
    if comname_col is None:
        comname_col = "comname"
        clipped_albers[comname_col] = "Unknown Species"

    # Group by species (common name)
    species_list: List[Dict[str, Any]] = []
    total_acres = 0.0
    unique_species = set()

    for species_name, group_df in clipped_albers.groupby(comname_col, dropna=False):
        # Handle None/NaN species names
        if species_name is None or (isinstance(species_name, float) and str(species_name) == "nan"):
            species_name = "Unknown Species"

        unique_species.add(species_name)
        acres = float(group_df["calc_acres"].sum())
        total_acres += acres
        pct = (acres / aoi_area_acres * 100) if aoi_area_acres > 0 else 0.0

        # Get scientific name from first row of group
        sci_name = ""
        if sciname_col and sciname_col in group_df.columns:
            sci_val = group_df[sciname_col].iloc[0]
            if sci_val and str(sci_val) != "nan":
                sci_name = str(sci_val)

        # Get listing status from first row of group
        listing_status = ""
        if listing_col and listing_col in group_df.columns:
            listing_val = group_df[listing_col].iloc[0]
            if listing_val and str(listing_val) != "nan":
                listing_status = str(listing_val)

        species_list.append({
            "common_name": str(species_name),
            "scientific_name": sci_name,
            "listing_status": listing_status,
            "acres": round(acres, 2),
            "pct": round(pct, 2)
        })

    # Sort by acres descending
    species_list.sort(key=lambda x: x["acres"], reverse=True)

    # Calculate total percentage
    total_pct = (total_acres / aoi_area_acres * 100) if aoi_area_acres > 0 else 0.0

    return {
        "summary": {
            "total_acres": round(total_acres, 2),
            "total_pct": round(total_pct, 2),
            "species_count": len(unique_species)
        },
        "species": species_list
    }
