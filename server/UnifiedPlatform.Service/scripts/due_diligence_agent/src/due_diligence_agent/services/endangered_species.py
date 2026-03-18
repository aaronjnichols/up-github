"""
USFWS Critical Habitat data download service.

Downloads critical habitat polygon data from the USFWS ArcGIS Online
FeatureServer for endangered and threatened species.
"""

import json
import os
import time
from typing import Any, Dict, List, Tuple

import geopandas as gpd
import requests

from ..utils.geo import _build_esri_polygon, _load_wgs84_geometry
from ..utils.endangered_species import standardize_endangered_species_fields
from ._registry import register_dataset

# USFWS Critical Habitat FeatureServer Configuration
# Layer 0: Critical Habitat - Polygon Features - Final
# Layer 2: Critical Habitat - Polygon Features - Proposed
_BASE_URL = (
    "https://services.arcgis.com/QVENGdaPbd4LUkLV/ArcGIS/rest/services/"
    "USFWS_Critical_Habitat/FeatureServer"
)
_FINAL_LAYER_URL = f"{_BASE_URL}/0/query"
_PROPOSED_LAYER_URL = f"{_BASE_URL}/2/query"

_TIMEOUT = 120
_PAGE_SIZE = 1000
_MAX_RETRIES = 3
_RETRY_DELAY = 2.0


def _query_habitat_page(
    url: str,
    esri_geom: Dict,
    offset: int = 0
) -> Dict[str, Any]:
    """
    Query a single page of critical habitat features.

    Args:
        url: The layer query URL.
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
        "outFields": "*",
        "returnGeometry": "true",
        "f": "geojson",
        "resultRecordCount": _PAGE_SIZE,
        "resultOffset": offset,
    }

    last_error = None
    for attempt in range(_MAX_RETRIES):
        try:
            response = requests.post(url, data=params, timeout=_TIMEOUT)
            response.raise_for_status()
            data = response.json()

            if "error" in data:
                message = data["error"].get("message", "Unknown error")
                raise RuntimeError(f"Critical Habitat API error: {message}")

            return data

        except requests.exceptions.RequestException as e:
            last_error = e
            if attempt < _MAX_RETRIES - 1:
                time.sleep(_RETRY_DELAY * (attempt + 1))
                continue
            raise RuntimeError(
                f"Failed to query Critical Habitat API after {_MAX_RETRIES} attempts: {e}"
            ) from e

    raise RuntimeError(f"Critical Habitat query failed: {last_error}")


def _query_habitat_all(url: str, esri_geom: Dict, layer_name: str) -> List[Dict]:
    """
    Query all critical habitat features with pagination.

    Args:
        url: The layer query URL.
        esri_geom: Geometry in Esri JSON format.
        layer_name: Layer name for logging.

    Returns:
        List of all feature dictionaries.
    """
    print(f"Querying {layer_name}...")

    all_features = []
    offset = 0

    while True:
        data = _query_habitat_page(url, esri_geom, offset=offset)
        features = data.get("features", [])

        print(f"  Retrieved {len(features)} features (offset {offset})")
        all_features.extend(features)

        if len(features) < _PAGE_SIZE:
            break

        offset += _PAGE_SIZE
        time.sleep(0.2)  # Rate limiting

    print(f"Total {layer_name} features retrieved: {len(all_features)}")
    return all_features


def _clean_feature_properties(features: List[Dict]) -> List[Dict]:
    """
    Clean feature properties to standardize field names.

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
            if clean_key not in cleaned_props:
                cleaned_props[clean_key] = value

        cleaned_features.append({
            "type": feature.get("type", "Feature"),
            "geometry": feature.get("geometry"),
            "properties": cleaned_props
        })

    return cleaned_features


@register_dataset(
    id="USFWS_CRITICAL_HABITATS",
    name="Critical Habitat",
    description="Download USFWS Critical Habitat for endangered/threatened species",
    default_enabled=False,
    options=[],
    result_keys=["endangered_species_data"]
)
def download_endangered_species_data(
    aoi_path: str,
    output_dir: str,
    include_proposed: bool = False,
    output_format: str = "shp",
) -> Dict[str, Any]:
    """
    Download USFWS Critical Habitat data for a given AOI.

    Queries the USFWS Critical Habitat FeatureServer and downloads all
    critical habitat polygons that intersect the AOI geometry. Data is NOT
    clipped to the AOI boundary.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, GeoPackage, etc.)
        output_dir: Directory to save the downloaded data.
        include_proposed: Whether to include proposed critical habitat.
        output_format: Output format - 'shp' for Shapefile, 'gpkg' for GeoPackage.

    Returns:
        Dictionary containing:
        - habitat_path: Path to the output file (None if no habitat found)
        - feature_count: Number of habitat features
        - species_list: List of species with critical habitat in AOI
        - total_acres: Sum of critical habitat acreage
        - bbox: Bounding box used for query (minx, miny, maxx, maxy)

    Raises:
        ValueError: If AOI is invalid.
        RuntimeError: If the API is unreachable.
    """
    print(f"Starting Critical Habitat download for: {aoi_path}")

    # Load AOI and build query geometry
    aoi_geom = _load_wgs84_geometry(aoi_path)
    esri_geom = _build_esri_polygon(aoi_geom)
    bbox: Tuple[float, float, float, float] = aoi_geom.bounds

    print(f"AOI bounds: {bbox[0]:.6f}, {bbox[1]:.6f}, {bbox[2]:.6f}, {bbox[3]:.6f}")

    # Query final critical habitat (Layer 0)
    all_features = _query_habitat_all(
        _FINAL_LAYER_URL, esri_geom, "Final Critical Habitat"
    )

    # Optionally query proposed critical habitat (Layer 2)
    if include_proposed:
        proposed_features = _query_habitat_all(
            _PROPOSED_LAYER_URL, esri_geom, "Proposed Critical Habitat"
        )
        # Mark proposed features
        for feat in proposed_features:
            if feat.get("properties"):
                feat["properties"]["habitat_status"] = "Proposed"
        # Mark final features
        for feat in all_features:
            if feat.get("properties"):
                feat["properties"]["habitat_status"] = "Final"
        all_features.extend(proposed_features)

    if not all_features:
        print("No critical habitat found within AOI")
        return {
            "habitat_path": None,
            "feature_count": 0,
            "species_list": [],
            "total_acres": 0.0,
            "bbox": bbox,
        }

    # Clean feature properties
    all_features = _clean_feature_properties(all_features)

    # Convert to GeoDataFrame
    print("Converting to GeoDataFrame...")
    gdf = gpd.GeoDataFrame.from_features(all_features, crs="EPSG:4326")
    gdf = standardize_endangered_species_fields(gdf)

    # Create output directory
    os.makedirs(output_dir, exist_ok=True)

    # Determine output path and driver
    if output_format.lower() == "gpkg":
        ext = ".gpkg"
        driver = "GPKG"
    else:
        ext = ".shp"
        driver = "ESRI Shapefile"

    output_path = os.path.join(output_dir, f"critical_habitat{ext}")

    # Save to file
    print(f"Saving {len(gdf)} critical habitat features to {output_path}")
    gdf.to_file(output_path, driver=driver)

    # Calculate summary statistics
    species_list = []
    total_acres = 0.0

    # Common name field
    if "comname" in gdf.columns:
        species_list = sorted(gdf["comname"].dropna().unique().tolist())
    elif "COMNAME" in gdf.columns:
        species_list = sorted(gdf["COMNAME"].dropna().unique().tolist())

    # Calculate total acres from geometry if no acres field
    if "ACRES" in gdf.columns:
        total_acres = float(gdf["ACRES"].sum())
    elif "acres" in gdf.columns:
        total_acres = float(gdf["acres"].sum())
    elif "Shape_Area" in gdf.columns:
        # Convert square meters to acres (Shape_Area is typically in sq meters)
        total_acres = float(gdf["Shape_Area"].sum()) * 0.000247105
    else:
        # Calculate from geometry (reproject to equal-area for accuracy)
        try:
            gdf_proj = gdf.to_crs(epsg=5070)  # Albers Equal Area Conic
            total_acres = float(gdf_proj.geometry.area.sum()) * 0.000247105
        except Exception:
            total_acres = 0.0

    print("Download complete!")
    print(f"  Features: {len(gdf)}")
    print(f"  Species with critical habitat: {len(species_list)}")
    print(f"  Total acreage: {total_acres:.2f} acres")

    return {
        "habitat_path": output_path,
        "feature_count": len(gdf),
        "species_list": species_list,
        "total_acres": total_acres,
        "bbox": bbox,
    }
