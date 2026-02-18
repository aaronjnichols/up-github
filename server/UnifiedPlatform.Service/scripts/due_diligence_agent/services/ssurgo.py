"""
NRCS SSURGO soil data download service.

Downloads soil polygon data from the NRCS Soil Data Access (SDA) REST API
for a given AOI, including hydrologic soil group (HSG) and other key attributes.
"""

import os
import time
from typing import Any, Dict, List, Tuple

import geopandas as gpd
import pandas as pd
import requests
from shapely import wkt
from shapely.geometry.base import BaseGeometry

from ..utils.geo import _load_wgs84_geometry
from ._registry import register_dataset

# NRCS Soil Data Access REST endpoint
SDA_URL = "https://sdmdataaccess.sc.egov.usda.gov/Tabular/post.rest"
_TIMEOUT = 120
_MAX_RETRIES = 3
_RETRY_DELAY = 2.0

# Column definitions for response parsing
_RESPONSE_COLUMNS = [
    "mupolygonkey",
    "mukey",
    "areasymbol",
    "musym",
    "muname",
    "hsg",
    "drainage_class",
    "slope_pct",
    "aws_025",
    "aws_050",
    "aws_100",
    "bedrock_depth_min",
    "water_table_min",
    "geometry_wkt",
]


def _detect_utm_zone(gdf: gpd.GeoDataFrame) -> str:
    """
    Detect the appropriate UTM zone EPSG code for the GeoDataFrame centroid.

    Args:
        gdf: GeoDataFrame in any CRS.

    Returns:
        EPSG code string (e.g., 'EPSG:32612' for UTM zone 12N).
    """
    gdf_wgs84 = gdf.to_crs("EPSG:4326") if gdf.crs.to_epsg() != 4326 else gdf
    centroid = gdf_wgs84.geometry.union_all().centroid
    lon = centroid.x
    lat = centroid.y

    zone_number = int((lon + 180) / 6) + 1

    if lat >= 0:
        epsg = 32600 + zone_number  # Northern hemisphere
    else:
        epsg = 32700 + zone_number  # Southern hemisphere

    return f"EPSG:{epsg}"


def _build_sda_query(aoi_wkt: str) -> str:
    """
    Build SQL query for SSURGO Soil Data Access.

    Retrieves soil map unit polygons with hydrologic soil group,
    drainage class, and other key attributes.

    Args:
        aoi_wkt: AOI geometry as WKT string in WGS84.

    Returns:
        SQL query string.
    """
    return f"""
    SELECT
        mupolygon.mupolygonkey,
        mupolygon.mukey,
        mupolygon.areasymbol,
        mapunit.musym,
        mapunit.muname,
        muaggatt.hydgrpdcd AS hsg,
        muaggatt.drclassdcd AS drainage_class,
        muaggatt.slopegraddcp AS slope_pct,
        muaggatt.aws025wta AS aws_025,
        muaggatt.aws050wta AS aws_050,
        muaggatt.aws0100wta AS aws_100,
        muaggatt.brockdepmin AS bedrock_depth_min,
        muaggatt.wtdepannmin AS water_table_min,
        mupolygon.mupolygongeo.STAsText() AS geometry_wkt
    FROM mupolygon
    INNER JOIN mapunit ON mupolygon.mukey = mapunit.mukey
    LEFT JOIN muaggatt ON mapunit.mukey = muaggatt.mukey
    WHERE mupolygon.mupolygongeo.STIntersects(
        geometry::STGeomFromText('{aoi_wkt}', 4326)
    ) = 1
    """


def _query_sda(query: str) -> Dict[str, Any]:
    """
    Execute SQL query against SDA REST API with retry logic.

    Args:
        query: SQL query string.

    Returns:
        JSON response dictionary.

    Raises:
        RuntimeError: If the API request fails after retries.
    """
    print("Querying NRCS Soil Data Access...")

    payload = {"query": query, "format": "JSON"}

    last_error = None
    for attempt in range(_MAX_RETRIES):
        try:
            response = requests.post(SDA_URL, data=payload, timeout=_TIMEOUT)
            response.raise_for_status()
            data = response.json()

            # Check for API-level errors
            if "Table" not in data:
                if "error" in str(data).lower():
                    raise RuntimeError(f"SDA API error: {data}")
                # Empty result is valid - return empty table
                return {"Table": []}

            print(f"  Retrieved {len(data['Table'])} features from service")
            return data

        except requests.exceptions.RequestException as e:
            last_error = e
            if attempt < _MAX_RETRIES - 1:
                time.sleep(_RETRY_DELAY * (attempt + 1))
                continue
            raise RuntimeError(
                f"Failed to query SDA after {_MAX_RETRIES} attempts: {e}"
            ) from e

    raise RuntimeError(f"SDA query failed: {last_error}")


def _parse_sda_response(response_data: Dict) -> gpd.GeoDataFrame:
    """
    Parse SDA JSON response into GeoDataFrame.

    Args:
        response_data: JSON response from SDA service.

    Returns:
        GeoDataFrame with soil polygons in WGS84.
    """
    rows = response_data.get("Table", [])
    if not rows:
        return gpd.GeoDataFrame(
            columns=[c for c in _RESPONSE_COLUMNS if c != "geometry_wkt"] + ["geometry"],
            crs="EPSG:4326",
        )

    # Create DataFrame
    df = pd.DataFrame(rows, columns=_RESPONSE_COLUMNS)

    # Parse WKT geometry
    geometries = []
    valid_indices = []

    for idx, wkt_str in enumerate(df["geometry_wkt"]):
        if wkt_str and str(wkt_str).strip():
            try:
                geom = wkt.loads(wkt_str)
                geometries.append(geom)
                valid_indices.append(idx)
            except Exception as e:
                print(f"  Warning: Invalid WKT at row {idx}: {e}")

    # Filter to valid rows only
    df = df.iloc[valid_indices].copy()
    df = df.drop(columns=["geometry_wkt"])

    # Convert numeric columns
    numeric_cols = [
        "slope_pct",
        "aws_025",
        "aws_050",
        "aws_100",
        "bedrock_depth_min",
        "water_table_min",
    ]
    for col in numeric_cols:
        if col in df.columns:
            df[col] = pd.to_numeric(df[col], errors="coerce")

    # Create GeoDataFrame
    gdf = gpd.GeoDataFrame(df, geometry=geometries, crs="EPSG:4326")

    return gdf


def _clip_to_aoi(gdf: gpd.GeoDataFrame, aoi_geom: BaseGeometry) -> gpd.GeoDataFrame:
    """
    Clip soil polygons to AOI boundary.

    Args:
        gdf: GeoDataFrame with soil polygons.
        aoi_geom: AOI geometry in WGS84.

    Returns:
        Clipped GeoDataFrame.
    """
    if len(gdf) == 0:
        return gdf

    # Create AOI GeoDataFrame for clipping
    aoi_gdf = gpd.GeoDataFrame(geometry=[aoi_geom], crs="EPSG:4326")

    # Clip
    clipped = gpd.clip(gdf, aoi_gdf)

    return clipped


def _calculate_area_acres(gdf: gpd.GeoDataFrame) -> gpd.GeoDataFrame:
    """
    Calculate area in acres for each polygon using UTM projection.

    Args:
        gdf: GeoDataFrame with polygons.

    Returns:
        GeoDataFrame with 'area_acres' column added.
    """
    if len(gdf) == 0:
        gdf["area_acres"] = []
        return gdf

    # Detect UTM zone and project
    utm_crs = _detect_utm_zone(gdf)
    gdf_utm = gdf.to_crs(utm_crs)

    # Calculate area in acres (1 acre = 4046.86 sq meters)
    gdf["area_acres"] = gdf_utm.geometry.area / 4046.86

    return gdf


def _compute_hsg_summary(gdf: gpd.GeoDataFrame) -> Dict[str, Dict[str, float]]:
    """
    Compute HSG breakdown with acres and percentages.

    Args:
        gdf: GeoDataFrame with 'hsg' and 'area_acres' columns.

    Returns:
        Dictionary mapping HSG codes to acres and percentages.
    """
    if "area_acres" not in gdf.columns or len(gdf) == 0:
        return {}

    # Fill NULL HSG with "Unknown"
    gdf = gdf.copy()
    gdf["hsg_clean"] = gdf["hsg"].fillna("Unknown").astype(str).str.strip()

    # Group by HSG and sum acres
    hsg_acres = gdf.groupby("hsg_clean")["area_acres"].sum()
    total_acres = gdf["area_acres"].sum()

    summary = {}
    for hsg_code in hsg_acres.index:
        acres = float(hsg_acres[hsg_code])
        pct = (acres / total_acres * 100) if total_acres > 0 else 0.0
        summary[hsg_code] = {"acres": round(acres, 2), "pct": round(pct, 1)}

    return summary


def _compute_drainage_summary(gdf: gpd.GeoDataFrame) -> Dict[str, float]:
    """
    Compute drainage class breakdown in acres.

    Args:
        gdf: GeoDataFrame with 'drainage_class' and 'area_acres' columns.

    Returns:
        Dictionary mapping drainage class to acres.
    """
    if "area_acres" not in gdf.columns or "drainage_class" not in gdf.columns:
        return {}

    if len(gdf) == 0:
        return {}

    gdf = gdf.copy()
    gdf["drainage_clean"] = gdf["drainage_class"].fillna("Unknown").astype(str).str.strip()

    drainage_acres = gdf.groupby("drainage_clean")["area_acres"].sum()

    return {k: round(float(v), 2) for k, v in drainage_acres.items()}


@register_dataset(
    id="SSURGO_SOILS",
    name="SSURGO Soils",
    description="Download NRCS SSURGO soil polygon data with hydrologic soil groups",
    default_enabled=True,
    options=[],
    result_keys=["ssurgo_data"]
)
def download_ssurgo_data(
    aoi_path: str,
    output_dir: str,
    output_format: str = "shp",
) -> Dict[str, Any]:
    """
    Download SSURGO soil data for a given AOI.

    Queries the NRCS Soil Data Access service and downloads all soil
    polygons that intersect the AOI geometry, then clips them to the
    AOI boundary.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, GeoPackage, etc.)
        output_dir: Directory to save the downloaded data.
        output_format: Output format - 'shp' for Shapefile, 'gpkg' for GeoPackage.

    Returns:
        Dictionary containing:
        - soils_path: Path to the output file (None if no soils found)
        - feature_count: Number of soil polygons (after clipping)
        - map_unit_count: Number of unique map units
        - total_acres: Total area of clipped soil polygons
        - bbox: Bounding box used for query
        - hsg_summary: HSG breakdown with acres and percentages
        - map_units: List of unique map units with attributes
        - drainage_summary: Drainage class breakdown in acres

    Raises:
        ValueError: If AOI is invalid.
        RuntimeError: If the SDA API is unreachable.
    """
    print(f"Starting SSURGO soil download for: {aoi_path}")

    # Load AOI geometry
    aoi_geom = _load_wgs84_geometry(aoi_path)
    bbox: Tuple[float, float, float, float] = aoi_geom.bounds

    print(f"AOI bounds: {bbox[0]:.6f}, {bbox[1]:.6f}, {bbox[2]:.6f}, {bbox[3]:.6f}")

    # Build and execute query
    aoi_wkt = aoi_geom.wkt
    query = _build_sda_query(aoi_wkt)
    response_data = _query_sda(query)

    # Parse response
    print("Parsing SDA response...")
    gdf = _parse_sda_response(response_data)

    if len(gdf) == 0:
        print("No soils data found within AOI")
        return {
            "soils_path": None,
            "feature_count": 0,
            "map_unit_count": 0,
            "total_acres": 0.0,
            "bbox": bbox,
            "hsg_summary": {},
            "map_units": [],
            "drainage_summary": {},
        }

    print(f"Retrieved {len(gdf)} soil polygons")

    # Clip to AOI boundary
    print("Clipping to AOI boundary...")
    gdf = _clip_to_aoi(gdf, aoi_geom)
    print(f"  {len(gdf)} polygons after clipping")

    if len(gdf) == 0:
        print("No soils within AOI boundary after clipping")
        return {
            "soils_path": None,
            "feature_count": 0,
            "map_unit_count": 0,
            "total_acres": 0.0,
            "bbox": bbox,
            "hsg_summary": {},
            "map_units": [],
            "drainage_summary": {},
        }

    # Calculate area in acres
    gdf = _calculate_area_acres(gdf)

    # Compute summaries
    hsg_summary = _compute_hsg_summary(gdf)
    drainage_summary = _compute_drainage_summary(gdf)

    # Build map units list
    map_units_df = (
        gdf.groupby("mukey")
        .agg(
            {
                "areasymbol": "first",
                "musym": "first",
                "muname": "first",
                "hsg": "first",
                "area_acres": "sum",
            }
        )
        .reset_index()
    )
    map_units: List[Dict[str, Any]] = map_units_df.to_dict("records")

    # Save output
    os.makedirs(output_dir, exist_ok=True)

    if output_format.lower() == "gpkg":
        ext = ".gpkg"
        driver = "GPKG"
    else:
        ext = ".shp"
        driver = "ESRI Shapefile"

    output_path = os.path.join(output_dir, f"ssurgo_soils{ext}")
    print(f"Saving {len(gdf)} soil features to {output_path}")
    gdf.to_file(output_path, driver=driver)

    total_acres = float(gdf["area_acres"].sum())

    print("Download complete!")
    print(f"  Features: {len(gdf)}")
    print(f"  Map units: {len(map_units)}")
    print(f"  Total area: {total_acres:.2f} acres")

    # Print HSG summary
    if hsg_summary:
        print("  Hydrologic Soil Groups:")
        for hsg_code in sorted(hsg_summary.keys()):
            info = hsg_summary[hsg_code]
            if info["acres"] > 0:
                print(f"    {hsg_code}: {info['acres']:.1f} ac ({info['pct']:.1f}%)")

    return {
        "soils_path": output_path,
        "feature_count": len(gdf),
        "map_unit_count": len(map_units),
        "total_acres": total_acres,
        "bbox": bbox,
        "hsg_summary": hsg_summary,
        "map_units": map_units,
        "drainage_summary": drainage_summary,
    }
