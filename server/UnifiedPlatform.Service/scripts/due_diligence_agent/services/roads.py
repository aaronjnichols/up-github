"""
Roadway centerline data download service.

Downloads TIGERweb Transportation roadway features for a buffered AOI.
"""

import json
import os
import time
from typing import Any, Dict, List, Optional, Tuple

import geopandas as gpd
import requests

from ..utils.geo import _build_esri_polygon, validate_aoi
from ._registry import register_dataset

_TIGER_BASE_URL = (
    "https://tigerweb.geo.census.gov/arcgis/rest/services/"
    "TIGERweb/Transportation/MapServer"
)
_LAYER_IDS = [2, 3, 4, 5, 6, 7, 8]
_TIMEOUT = 60
_PAGE_SIZE = 2000
_MAX_RETRIES = 3
_RETRY_DELAY = 2.0


def _detect_utm_zone(gdf: gpd.GeoDataFrame) -> str:
    """Detect the appropriate UTM zone EPSG code for the GeoDataFrame centroid."""
    gdf_wgs84 = gdf.to_crs("EPSG:4326") if gdf.crs.to_epsg() != 4326 else gdf
    centroid = gdf_wgs84.geometry.union_all().centroid
    lon = centroid.x
    lat = centroid.y

    zone_number = int((lon + 180) / 6) + 1
    epsg = 32600 + zone_number if lat >= 0 else 32700 + zone_number
    return f"EPSG:{epsg}"


def _buffer_geometry(aoi_gdf: gpd.GeoDataFrame, buffer_m: float) -> gpd.GeoSeries:
    """Buffer AOI geometry in meters using an appropriate UTM projection."""
    if buffer_m <= 0:
        return gpd.GeoSeries([aoi_gdf.geometry.union_all()], crs=aoi_gdf.crs)

    utm_crs = _detect_utm_zone(aoi_gdf)
    aoi_utm = aoi_gdf.to_crs(utm_crs)
    buffered = aoi_utm.geometry.union_all().buffer(buffer_m)
    return gpd.GeoSeries([buffered], crs=utm_crs).to_crs("EPSG:4326")


def _query_tiger_layer(esri_geom: Dict, layer_id: int, offset: int) -> Dict[str, Any]:
    """Query a single TIGERweb Transportation layer page."""
    url = f"{_TIGER_BASE_URL}/{layer_id}/query"
    params = {
        "where": "1=1",
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": "*",
        "returnGeometry": "true",
        "outSR": "4326",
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
                raise RuntimeError(f"TIGERweb API error: {message}")

            return data
        except requests.exceptions.RequestException as exc:
            last_error = exc
            if attempt < _MAX_RETRIES - 1:
                time.sleep(_RETRY_DELAY * (attempt + 1))
                continue
            raise RuntimeError(
                f"Failed to query TIGERweb layer {layer_id} after {_MAX_RETRIES} attempts: {exc}"
            ) from exc

    raise RuntimeError(f"TIGERweb query failed: {last_error}")


def _query_tiger_layer_all(esri_geom: Dict, layer_id: int) -> List[Dict[str, Any]]:
    """Query all features for a TIGERweb Transportation layer with pagination."""
    features: List[Dict[str, Any]] = []
    offset = 0

    while True:
        data = _query_tiger_layer(esri_geom, layer_id, offset)
        batch = data.get("features", [])
        features.extend(batch)

        exceeded = data.get("exceededTransferLimit", False)
        if not exceeded and len(batch) < _PAGE_SIZE:
            break
        if len(batch) == 0:
            break

        offset += _PAGE_SIZE
        time.sleep(0.2)

    return features


def _deduplicate_features(features: List[Dict[str, Any]]) -> List[Dict[str, Any]]:
    """Deduplicate TIGERweb features by stable identifiers or geometry fallback."""
    seen: set = set()
    unique: List[Dict[str, Any]] = []

    for feature in features:
        props = feature.get("properties", {})
        layer_id = props.get("_layer_id")
        key = None

        for field in ("LINEARID", "TLID", "OID", "OBJECTID", "FID"):
            value = props.get(field)
            if value not in (None, ""):
                if field in ("OID", "OBJECTID", "FID"):
                    key = f"{layer_id}:{value}"
                else:
                    key = str(value)
                break

        if key is None:
            geometry = feature.get("geometry")
            if geometry:
                key = json.dumps(geometry, sort_keys=True)

        if key is None or key in seen:
            continue

        seen.add(key)
        unique.append(feature)

    return unique


def _normalize_feature(feature: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """Normalize feature into GeoJSON-like structure with properties/geometry."""
    if not feature:
        return None

    geom = feature.get("geometry") or {}
    if not geom:
        return None

    props = feature.get("properties") or feature.get("attributes") or {}

    if geom.get("type") in ("LineString", "MultiLineString"):
        return {"type": "Feature", "geometry": geom, "properties": props}

    paths = geom.get("paths")
    if paths:
        if len(paths) == 1:
            geometry = {"type": "LineString", "coordinates": paths[0]}
        else:
            geometry = {"type": "MultiLineString", "coordinates": paths}
        return {"type": "Feature", "geometry": geometry, "properties": props}

    return None


@register_dataset(
    id="TIGER_ROADS",
    name="Roadway Centerlines (TIGER)",
    description="Download TIGERweb Transportation roadway centerlines",
    default_enabled=True,
    options=[
        {
            "name": "BUFFER",
            "type": "int",
            "default": 5280,
            "description": "Buffer distance in feet around the AOI for the query",
        },
    ],
    result_keys=["roads_data"],
)
def download_roads_data(
    aoi_path: str,
    output_dir: str,
    buffer_ft: int = 5280,
    output_format: str = "gpkg",
) -> Dict[str, Any]:
    """
    Download TIGERweb Transportation roadway data for a buffered AOI.

    Args:
        aoi_path: Path to AOI file.
        output_dir: Directory to save downloaded data.
        buffer_ft: Buffer distance (feet) applied around AOI for query.
        output_format: Output format - 'shp' or 'gpkg'.

    Returns:
        Dictionary containing:
        - roads_path: Path to the output file (None if no roads found)
        - feature_count: Number of road features
        - bbox: Bounding box used for query (minx, miny, maxx, maxy)
        - layers_used: TIGERweb layer IDs queried
    """
    print(f"Starting TIGERweb roads download for: {aoi_path}")

    aoi_gdf = validate_aoi(aoi_path)
    # Convert feet to meters (1 foot = 0.3048 meters)
    buffer_m = float(buffer_ft) * 0.3048 if buffer_ft is not None else 0

    buffered_geom = _buffer_geometry(aoi_gdf, buffer_m).iloc[0]
    esri_geom = _build_esri_polygon(buffered_geom)
    bbox: Tuple[float, float, float, float] = buffered_geom.bounds

    all_features: List[Dict[str, Any]] = []

    for layer_id in _LAYER_IDS:
        print(f"Querying TIGERweb layer {layer_id}...")
        layer_features = _query_tiger_layer_all(esri_geom, layer_id)
        for feature in layer_features:
            normalized = _normalize_feature(feature)
            if not normalized:
                continue
            props = normalized.get("properties", {})
            props["_layer_id"] = layer_id
            normalized["properties"] = props
            all_features.append(normalized)
        print(f"  Retrieved {len(layer_features)} features")

    if not all_features:
        print("No road features found within buffered AOI")
        return {
            "roads_path": None,
            "feature_count": 0,
            "bbox": bbox,
            "layers_used": _LAYER_IDS,
        }

    unique_features = _deduplicate_features(all_features)
    print(f"Deduplicated to {len(unique_features)} unique road features")

    # Convert to GeoDataFrame
    gdf = gpd.GeoDataFrame.from_features(unique_features, crs="EPSG:4326")

    # Save output
    os.makedirs(output_dir, exist_ok=True)
    if output_format.lower() == "gpkg":
        ext = ".gpkg"
        driver = "GPKG"
    else:
        ext = ".shp"
        driver = "ESRI Shapefile"

    output_path = os.path.join(output_dir, f"roads{ext}")
    print(f"Saving {len(gdf)} roads to {output_path}")
    gdf.to_file(output_path, driver=driver)

    return {
        "roads_path": output_path,
        "feature_count": len(gdf),
        "bbox": bbox,
        "layers_used": _LAYER_IDS,
    }
