"""Format raw pipeline results for LLM report generation."""

from datetime import datetime, timezone
from typing import Any, Dict, List, Optional

import geopandas as gpd

# Albers Equal Area projection for accurate area calculations in CONUS
_ALBERS_CRS = "EPSG:5070"

# Conversion factors
_SQM_TO_ACRES = 0.000247105


def _has_positive_summary_values(summary: Dict[str, Any]) -> bool:
    """Return True when a summary contains any positive numeric value."""
    for value in summary.values():
        if isinstance(value, (int, float)) and value > 0:
            return True
    return False


def _format_endangered_species(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format endangered species analysis data."""
    es_analysis = raw_results.get("endangered_species_analysis")
    if not es_analysis:
        return None

    # Get summary
    summary = es_analysis.get("summary", {})

    # Format species list
    species_list = []
    for species in es_analysis.get("species", []):
        species_list.append({
            "common_name": species.get("common_name", "Unknown"),
            "scientific_name": species.get("scientific_name", ""),
            "status": species.get("listing_status", "Unknown"),
            "acres": round(species.get("acres", 0), 2),
            "pct": round(species.get("pct", 0), 2)
        })

    if not species_list or not _has_positive_summary_values(summary):
        return None

    return {
        "summary": summary,
        "species": species_list
    }

def _format_aoi(aoi_gdf: gpd.GeoDataFrame) -> Dict[str, Any]:
    """Calculate AOI total acreage."""
    if aoi_gdf is None or aoi_gdf.empty:
        return {"total_acres": 0.0}

    gdf_albers = aoi_gdf.to_crs(_ALBERS_CRS)
    total_acres = float(gdf_albers.geometry.area.sum() * _SQM_TO_ACRES)
    return {"total_acres": round(total_acres, 2)}


def _convert_timestamp_to_date(timestamp: Any) -> Optional[str]:
    """
    Convert timestamp or date string to MM/DD/YYYY format.

    Handles:
    - ISO date strings (YYYY-MM-DD) - converted to MM/DD/YYYY
    - Already formatted dates (MM/DD/YYYY) - returned as-is
    - Unix timestamps (seconds or milliseconds) - converted to MM/DD/YYYY
    """
    if timestamp is None:
        return None

    if not timestamp:
        return None

    ts_str = str(timestamp).strip()
    if not ts_str:
        return None

    # Check if already in MM/DD/YYYY format
    if len(ts_str) == 10 and ts_str[2] == "/" and ts_str[5] == "/":
        return ts_str

    # Check if in YYYY-MM-DD format (ISO date from FEMA)
    if len(ts_str) >= 10 and ts_str[4] == "-" and ts_str[7] == "-":
        try:
            date_part = ts_str[:10]
            dt = datetime.strptime(date_part, "%Y-%m-%d")
            return dt.strftime("%m/%d/%Y")
        except ValueError:
            pass

    # Try parsing as Unix timestamp (numeric)
    try:
        clean_str = ts_str.rstrip("0").rstrip(".") if "." in ts_str else ts_str
        ts = int(clean_str)

        # If timestamp is in milliseconds (> year 2100 in seconds), convert to seconds
        if ts > 4102444800:  # Year 2100 in seconds
            ts = ts // 1000

        # Use UTC to avoid timezone-related off-by-one day errors
        dt = datetime.fromtimestamp(ts, tz=timezone.utc)
        return dt.strftime("%m/%d/%Y")
    except (ValueError, TypeError, OSError):
        return None


def _format_fema(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format FEMA flood analysis data."""
    flood_analysis = raw_results.get("flood_analysis")
    if not flood_analysis or "error" in flood_analysis:
        return None

    # Format FIRM panels with date conversion
    firm_panels = []
    for panel in flood_analysis.get("firm_panels", []):
        formatted_date = _convert_timestamp_to_date(panel.get("effective_date"))
        firm_panels.append({
            "panel_id": panel.get("panel_id"),
            "effective_date": formatted_date
        })

    # Format summary
    summary = flood_analysis.get("summary", {})
    formatted_summary = {
        "aoi_acres": summary.get("aoi_area_acres", 0),
        "sfha_acres": summary.get("sfha_area_acres", 0),
        "sfha_pct": summary.get("sfha_pct", 0),
        "floodway_acres": summary.get("floodway_area_acres", 0),
        "floodway_pct": summary.get("floodway_pct", 0)
    }

    # Format zone breakdown
    zones = []
    for zone in flood_analysis.get("zone_breakdown", []):
        zones.append({
            "zone_code": zone.get("zone_code"),
            "subtype": zone.get("subtype"),
            "is_sfha": zone.get("is_sfha", False),
            "is_floodway": zone.get("is_floodway", False),
            "acres": zone.get("area_acres", 0),
            "pct": zone.get("area_pct", 0),
            "description": zone.get("description", "")
        })

    return {
        "firm_panels": firm_panels,
        "summary": formatted_summary,
        "zones": zones
    }


def _format_noaa(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format NOAA Atlas 14 precipitation data."""
    noaa_data = raw_results.get("noaa_data")
    if not noaa_data:
        return None

    # Keep only the fields needed for report
    return {
        "location": noaa_data.get("location"),
        "durations": noaa_data.get("durations"),
        "return_periods": noaa_data.get("return_periods"),
        "quantiles": noaa_data.get("quantiles")
    }

def _format_location(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format location info for reporting."""
    location = raw_results.get("location")
    if not location:
        return None

    return {
        "city": location.get("city"),
        "county": location.get("county"),
        "state": location.get("state"),
    }


def _format_plss(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format PLSS section data into grouped township/range sections."""
    plss_data = raw_results.get("plss_data")
    if not plss_data:
        return None

    groups = []
    current_group = None
    current_key = None

    for section in plss_data:
        township = section.get("township")
        range_ = section.get("range")
        key = (township, range_)

        if key != current_key:
            if current_group:
                groups.append(current_group)
            current_group = {
                "township": township,
                "range": range_,
                "sections": [],
            }
            current_key = key

        current_group["sections"].append(section.get("section"))

    if current_group:
        groups.append(current_group)

    return {"sections": groups}


def _format_soils(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format SSURGO soils data."""
    ssurgo_data = raw_results.get("ssurgo_data")
    if not ssurgo_data:
        return None

    # Format HSG summary
    hsg_summary = ssurgo_data.get("hsg_summary", {})

    # Format map units - keep only essential fields
    map_units = []
    for unit in ssurgo_data.get("map_units", []):
        map_units.append({
            "areasymbol": unit.get("areasymbol"),
            "musym": unit.get("musym"),
            "muname": unit.get("muname"),
            "hsg": unit.get("hsg"),
            "acres": round(unit.get("area_acres", 0), 2)
        })

    return {
        "hsg_summary": hsg_summary,
        "map_units": map_units
    }


def _format_wetlands(raw_results: Dict[str, Any], aoi_acres: float) -> Optional[Dict[str, Any]]:
    """Format wetlands analysis data."""
    wetlands_analysis = raw_results.get("wetlands_analysis")
    if not wetlands_analysis:
        return None

    # Get summary
    summary = wetlands_analysis.get("summary", {})

    # Format types
    types = []
    for wtype in wetlands_analysis.get("types", []):
        types.append({
            "wetland_type": wtype.get("wetland_type"),
            "acres": round(wtype.get("acres", 0), 2),
            "pct": round(wtype.get("pct", 0), 2)
        })

    if not types or not _has_positive_summary_values(summary):
        return None

    return {
        "summary": summary,
        "types": types
    }


def _format_elevation(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format DEM elevation data."""
    dem_analysis = raw_results.get("dem_analysis")
    if not dem_analysis:
        return None

    min_ft = dem_analysis.get("min_ft")
    max_ft = dem_analysis.get("max_ft")

    if min_ft is None or max_ft is None:
        return None

    return {
        "min_ft": round(float(min_ft), 1),
        "max_ft": round(float(max_ft), 1)
    }


def _format_nlcd(raw_results: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Format Annual NLCD land-cover analysis data."""
    nlcd_analysis = raw_results.get("nlcd_analysis")
    if not nlcd_analysis:
        return None

    status = nlcd_analysis.get("status", "ok")
    formatted = {
        "dataset": nlcd_analysis.get("dataset"),
        "collection_version": nlcd_analysis.get("collection_version"),
        "year": nlcd_analysis.get("year"),
        "status": status,
    }

    if status != "ok":
        formatted["message"] = nlcd_analysis.get("message")
        return formatted

    dominant_class = nlcd_analysis.get("dominant_class")
    if dominant_class:
        formatted["dominant_class"] = {
            "code": dominant_class.get("code"),
            "label": dominant_class.get("label"),
            "acres": round(dominant_class.get("acres", 0), 2),
            "pct": round(dominant_class.get("pct", 0), 2),
        }

    formatted["pixel_count"] = nlcd_analysis.get("pixel_count", 0)
    formatted["classified_acres"] = round(nlcd_analysis.get("classified_acres", 0), 2)
    formatted["unclassified_acres"] = round(nlcd_analysis.get("unclassified_acres", 0), 2)
    formatted["classes"] = [
        {
            "code": entry.get("code"),
            "label": entry.get("label"),
            "acres": round(entry.get("acres", 0), 2),
            "pct": round(entry.get("pct", 0), 2),
        }
        for entry in nlcd_analysis.get("classes", [])
    ]
    return formatted


def format_results_for_report(
    raw_results: Dict[str, Any],
    aoi_gdf: gpd.GeoDataFrame
) -> Dict[str, Any]:
    """
    Format raw pipeline results for LLM report generation.

    Args:
        raw_results: Raw results dictionary from the orchestrator pipeline.
        aoi_gdf: GeoDataFrame containing the AOI geometry.

    Returns:
        Cleaned dictionary suitable for LLM consumption, containing only
        the data needed for report writing (no file paths or technical metadata).
    """
    # Get AOI info first for percentage calculations
    aoi_info = _format_aoi(aoi_gdf)
    aoi_acres = aoi_info.get("total_acres", 0)

    formatted = {
        "aoi": aoi_info
    }

    # Add location info if available
    location = _format_location(raw_results)
    if location:
        formatted["location"] = location

    # Format each section, only including if data exists
    fema = _format_fema(raw_results)
    if fema:
        formatted["fema"] = fema

    noaa = _format_noaa(raw_results)
    if noaa:
        formatted["noaa"] = noaa

    plss = _format_plss(raw_results)
    if plss:
        formatted["plss"] = plss

    soils = _format_soils(raw_results)
    if soils:
        formatted["soils"] = soils

    wetlands = _format_wetlands(raw_results, aoi_acres)
    if wetlands:
        formatted["wetlands"] = wetlands

    elevation = _format_elevation(raw_results)
    if elevation:
        formatted["elevation"] = elevation

    nlcd = _format_nlcd(raw_results)
    if nlcd:
        formatted["nlcd"] = nlcd

    endangered_species = _format_endangered_species(raw_results)
    if endangered_species:
        formatted["endangered_species"] = endangered_species

    return formatted
