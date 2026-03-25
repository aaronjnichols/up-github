"""
National Wetlands Inventory (NWI) data download service.

Downloads wetland polygon data from the USFWS NWI MapServer for a given AOI.
"""

import json
import os
import random
import time
from typing import Any, Dict, List, Tuple

import geopandas as gpd
import requests

from ..utils.geo import _build_esri_polygon, _load_wgs84_geometry
from ..utils.wetlands import standardize_wetland_type_field
from ._registry import register_dataset

# NWI REST Service Configuration
NWI_URL = (
    "https://fwspublicservices.wim.usgs.gov/wetlandsmapservice/"
    "rest/services/Wetlands/MapServer/0/query"
)
_TIMEOUT = 120
_PAGE_SIZE = 1000
_MAX_RETRIES = 5
_RETRY_DELAY = 2.0
_REDUCED_FIELDS = "Wetlands.OBJECTID,Wetlands.WETLAND_TYPE,Wetlands.ATTRIBUTE,Wetlands.ACRES"


def _get_retry_delay(attempt: int) -> float:
    """Calculate exponential backoff delay with jitter."""
    base = _RETRY_DELAY * (2 ** attempt)
    jitter = random.uniform(0.0, 0.5)
    return base + jitter


def _clean_feature_properties(features: List[Dict]) -> List[Dict]:
    """
    Clean feature properties to remove duplicate column names.

    The NWI API sometimes returns both prefixed (e.g., 'Wetlands.ATTRIBUTE')
    and unprefixed (e.g., 'ATTRIBUTE') properties. This removes duplicates
    before GeoDataFrame creation.

    Args:
        features: List of GeoJSON feature dictionaries.

    Returns:
        List of features with cleaned properties.
    """
    cleaned_features = []

    for feature in features:
        props = feature.get("properties", {})
        cleaned_props = {}

        for key, value in props.items():
            # Get the clean name (remove prefix if present)
            clean_key = key.split(".")[-1] if "." in key else key

            # Only add if we haven't seen this clean key yet
            # Prefer the unprefixed version (added first if it exists)
            if clean_key not in cleaned_props:
                cleaned_props[clean_key] = value

        cleaned_features.append({
            "type": feature.get("type", "Feature"),
            "geometry": feature.get("geometry"),
            "properties": cleaned_props
        })

    return cleaned_features


def _post_nwi_request(params: Dict[str, Any]) -> Dict[str, Any]:
    """Post a request to the NWI service with retries and backoff."""
    last_error = None
    for attempt in range(_MAX_RETRIES):
        try:
            response = requests.post(NWI_URL, data=params, timeout=_TIMEOUT)
            response.raise_for_status()
            data = response.json()

            if "error" in data:
                message = data["error"].get("message", "Unknown error")
                raise RuntimeError(f"NWI API error: {message}")

            return data
        except (requests.exceptions.RequestException, RuntimeError) as e:
            last_error = e
            if attempt < _MAX_RETRIES - 1:
                time.sleep(_get_retry_delay(attempt))
                continue
            raise RuntimeError(
                f"Failed to query NWI API after {_MAX_RETRIES} attempts: {e}"
            ) from e

    raise RuntimeError(f"NWI query failed: {last_error}")


def _query_nwi_count(esri_geom: Dict) -> int:
    """Query NWI for count only."""
    params = {
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "returnCountOnly": "true",
        "f": "json",
    }
    data = _post_nwi_request(params)
    return int(data.get("count", 0))


def _query_nwi_page(esri_geom: Dict, offset: int = 0, out_fields: str = "*") -> Dict[str, Any]:
    """
    Query a single page of NWI features.

    Args:
        esri_geom: Geometry in Esri JSON format.
        offset: Result offset for pagination.

    Returns:
        API response as dictionary.

    Raises:
        RuntimeError: If the API request fails after retries.
    """
    params = {
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": out_fields,
        "returnGeometry": "true",
        "f": "geojson",
        "resultRecordCount": _PAGE_SIZE,
        "resultOffset": offset,
    }
    return _post_nwi_request(params)


def _query_nwi_all(esri_geom: Dict, out_fields: str = "*") -> List[Dict]:
    """
    Query all NWI features with pagination.

    Args:
        esri_geom: Geometry in Esri JSON format.

    Returns:
        List of all feature dictionaries.
    """
    print("Querying NWI wetlands data...")

    all_features = []
    offset = 0

    while True:
        data = _query_nwi_page(esri_geom, offset=offset, out_fields=out_fields)
        features = data.get("features", [])

        print(f"  Retrieved {len(features)} features (offset {offset})")
        all_features.extend(features)

        if len(features) < _PAGE_SIZE:
            break

        offset += _PAGE_SIZE
        time.sleep(0.2)  # Rate limiting

    print(f"Total NWI features retrieved: {len(all_features)}")
    return all_features


@register_dataset(
    id="NWI",
    name="NWI Wetlands",
    description="Download USFWS National Wetlands Inventory polygon data",
    default_enabled=True,
    options=[],
    result_keys=["nwi_data"]
)
def download_nwi_data(
    aoi_path: str,
    output_dir: str,
    output_format: str = "shp",
) -> Dict[str, Any]:
    """
    Download NWI wetlands data for a given AOI.

    Queries the USFWS National Wetlands Inventory MapServer and downloads
    all wetland polygons that intersect the AOI geometry. Data is NOT clipped
    to the AOI boundary.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, GeoPackage, etc.)
        output_dir: Directory to save the downloaded data.
        output_format: Output format - 'shp' for Shapefile, 'gpkg' for GeoPackage.

    Returns:
        Dictionary containing:
        - wetlands_path: Path to the output file (None if no wetlands found)
        - feature_count: Number of wetland features
        - wetland_types: List of unique ATTRIBUTE codes
        - total_acres: Sum of wetland acreage
        - bbox: Bounding box used for query (minx, miny, maxx, maxy)

    Raises:
        ValueError: If AOI is invalid.
        RuntimeError: If the NWI API is unreachable.
    """
    print(f"Starting NWI wetlands download for: {aoi_path}")

    # Load AOI and build query geometry
    aoi_geom = _load_wgs84_geometry(aoi_path)
    esri_geom = _build_esri_polygon(aoi_geom)
    bbox: Tuple[float, float, float, float] = aoi_geom.bounds

    print(f"AOI bounds: {bbox[0]:.6f}, {bbox[1]:.6f}, {bbox[2]:.6f}, {bbox[3]:.6f}")

    # Pre-check count to avoid heavy queries when no wetlands exist
    try:
        feature_count = _query_nwi_count(esri_geom)
    except RuntimeError as exc:
        if "Failed to execute query" in str(exc):
            print("NWI count query failed. Retrying with simplified geometry...")
            simplified = aoi_geom.simplify(max(bbox[2] - bbox[0], bbox[3] - bbox[1]) / 200, preserve_topology=True)
            esri_geom = _build_esri_polygon(simplified)
            feature_count = _query_nwi_count(esri_geom)
        else:
            raise

    if feature_count == 0:
        print("No wetlands found within AOI")
        return {
            "wetlands_path": None,
            "feature_count": 0,
            "wetland_types": [],
            "total_acres": 0.0,
            "bbox": bbox,
        }

    # Query NWI API
    try:
        features = _query_nwi_all(esri_geom, out_fields="*")
    except RuntimeError as exc:
        if "Failed to execute query" in str(exc):
            print("NWI query failed. Retrying with reduced fields...")
            try:
                features = _query_nwi_all(esri_geom, out_fields=_REDUCED_FIELDS)
            except RuntimeError as exc2:
                if "Failed to execute query" in str(exc2):
                    print("NWI query failed again. Retrying with simplified geometry and reduced fields...")
                    simplified = aoi_geom.simplify(max(bbox[2] - bbox[0], bbox[3] - bbox[1]) / 200, preserve_topology=True)
                    esri_geom = _build_esri_polygon(simplified)
                    features = _query_nwi_all(esri_geom, out_fields=_REDUCED_FIELDS)
                else:
                    raise
        else:
            raise

    if not features:
        print("No wetlands found within AOI")
        return {
            "wetlands_path": None,
            "feature_count": 0,
            "wetland_types": [],
            "total_acres": 0.0,
            "bbox": bbox,
        }

    # Clean feature properties to remove duplicates before GeoDataFrame creation
    features = _clean_feature_properties(features)

    # Convert to GeoDataFrame
    print("Converting to GeoDataFrame...")
    gdf = gpd.GeoDataFrame.from_features(features, crs="EPSG:4326")

    # Create output directory
    os.makedirs(output_dir, exist_ok=True)

    # Determine output path and driver
    if output_format.lower() == "gpkg":
        ext = ".gpkg"
        driver = "GPKG"
    else:
        ext = ".shp"
        driver = "ESRI Shapefile"
        gdf = standardize_wetland_type_field(gdf)

    output_path = os.path.join(output_dir, f"nwi_wetlands{ext}")

    # Save to file
    print(f"Saving {len(gdf)} wetland features to {output_path}")
    gdf.to_file(output_path, driver=driver)

    # Calculate summary statistics
    wetland_types: List[str] = []
    total_acres = 0.0

    if "ATTRIBUTE" in gdf.columns:
        wetland_types = sorted(gdf["ATTRIBUTE"].dropna().unique().tolist())

    if "ACRES" in gdf.columns:
        total_acres = float(gdf["ACRES"].sum())

    print("Download complete!")
    print(f"  Features: {len(gdf)}")
    print(f"  Unique wetland types: {len(wetland_types)}")
    print(f"  Total acreage: {total_acres:.2f} acres")

    return {
        "wetlands_path": output_path,
        "feature_count": len(gdf),
        "wetland_types": wetland_types,
        "total_acres": total_acres,
        "bbox": bbox,
    }
