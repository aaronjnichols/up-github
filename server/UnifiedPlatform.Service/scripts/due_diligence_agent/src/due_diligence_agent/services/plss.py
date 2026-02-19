import json
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Tuple

import geopandas as gpd
import requests
from shapely.geometry import MultiPolygon, Polygon, box
from shapely.geometry.base import BaseGeometry

from ..utils.geo import (
    _build_esri_polygon,
    _get_state_from_point,
    _load_wgs84_geometry,
)
from ._registry import register_dataset

_STATE_URLS = {
    "AZ": "https://gis.blm.gov/azarcgis/rest/services/cadastral/BLM_AZ_PLSS/MapServer/2/query",
    "CA": "https://gis.blm.gov/caarcgis/rest/services/cadastral/BLM_CA_PLSS/MapServer/2/query",
    "CO": "https://gis.blm.gov/coarcgis/rest/services/cadastral/BLM_CO_PLSS/MapServer/2/query",
    "NV": "https://gis.blm.gov/nvarcgis/rest/services/cadastral/BLM_NV_PLSS/MapServer/2/query",
}
_DEFAULT_STATE_URL = "https://gis.blm.gov/arcgis/rest/services/Cadastral/BLM_Natl_PLSS_CadNSDI/MapServer/2/query"
_PLSS_TIMEOUT = 60
_PLSS_FIELD_CACHE: Dict[str, List[str]] = {}
_AREA_FIELDS = ["GISACRE", "Shape.STArea()", "SHAPE_Area", "shape_area"]
_DEFAULT_FIELDS = ["PLSSID", "FRSTDIVNO", "FRSTDIVLAB", "GISACRE"]


def _resolve_state(geom: BaseGeometry, state: Optional[str]) -> str:
    """Normalize/auto-detect the state code for a geometry."""
    if state:
        return state.upper()
    detected = _get_state_from_point(geom.centroid)
    if detected is None:
        raise ValueError("Could not detect state from geometry. Please specify state manually.")
    return detected.upper()


def _request_plss(
    esri_geom: Dict,
    state: str,
    *,
    return_geometry: bool,
    response_format: str,
    out_fields: str,
) -> Dict:
    """Execute the PLSS query and return the parsed payload."""
    url = _STATE_URLS.get(state, _DEFAULT_STATE_URL)
    return _request_plss_with_fallback(
        esri_geom,
        url,
        return_geometry=return_geometry,
        response_format=response_format,
        out_fields=out_fields,
    )


def _request_plss_with_fallback(
    esri_geom: Dict,
    url: str,
    *,
    return_geometry: bool,
    response_format: str,
    out_fields: str,
) -> Dict:
    """Execute PLSS query with GET/POST fallback and error handling."""
    params = {
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": out_fields,
        "returnGeometry": "true" if return_geometry else "false",
        "f": response_format,
    }

    errors: List[str] = []
    for method in ("get", "post"):
        try:
            if method == "get":
                response = requests.get(url, params=params, timeout=_PLSS_TIMEOUT)
            else:
                response = requests.post(url, data=params, timeout=_PLSS_TIMEOUT)
            data = response.json()
        except json.JSONDecodeError as exc:
            errors.append(
                f"{method.upper()} JSON decode error (status {response.status_code}): "
                f"{response.text[:200]}"
            )
            continue
        except requests.exceptions.RequestException as exc:
            errors.append(f"{method.upper()} request error: {exc}")
            continue

        if "error" in data:
            message = data["error"].get("message", "Unknown error")
            details = data["error"].get("details", [])
            errors.append(f"{method.upper()} error: {message}. Details: {details}")
            continue

        return data

    raise RuntimeError(f"PLSS service error ({url}): {' | '.join(errors)}")


def _get_plss_layer_fields(url: str) -> List[str]:
    """Fetch and cache PLSS layer field names for a query URL."""
    base_url = url
    if base_url.endswith("/query"):
        base_url = base_url[: -len("/query")]
    if base_url in _PLSS_FIELD_CACHE:
        return _PLSS_FIELD_CACHE[base_url]

    metadata_url = f"{base_url}?f=json"
    response = requests.get(metadata_url, timeout=_PLSS_TIMEOUT)
    response.raise_for_status()
    data = response.json()
    fields = [field["name"] for field in data.get("fields", [])]
    _PLSS_FIELD_CACHE[base_url] = fields
    return fields


def _resolve_out_fields(url: str, requested_fields: Iterable[str]) -> Tuple[str, Optional[str]]:
    """Resolve outFields against available service fields."""
    if requested_fields == "*":
        return "*", None

    available = _get_plss_layer_fields(url)
    requested = list(requested_fields)
    out_fields = [field for field in requested if field in available]

    area_field = None
    for candidate in _AREA_FIELDS:
        if candidate in available:
            area_field = candidate
            if candidate not in out_fields and candidate != "GISACRE":
                out_fields.append(candidate)
            break

    if not out_fields:
        out_fields = ["PLSSID", "FRSTDIVNO"]

    return ",".join(out_fields), area_field


def _extract_polygons(geom: BaseGeometry) -> List[Polygon]:
    """Return a list of Polygon objects from the geometry."""
    if isinstance(geom, Polygon):
        return [geom]
    if isinstance(geom, MultiPolygon):
        return list(geom.geoms)
    return []


def _split_polygon_exact(geom: Polygon, max_depth: int = 4) -> List[Polygon]:
    """Split a polygon into smaller exact pieces by intersecting with a grid."""
    pieces = [geom]
    for _ in range(max_depth):
        next_pieces: List[Polygon] = []
        for piece in pieces:
            min_x, min_y, max_x, max_y = piece.bounds
            if min_x == max_x or min_y == max_y:
                next_pieces.append(piece)
                continue
            mid_x = (min_x + max_x) / 2.0
            mid_y = (min_y + max_y) / 2.0
            boxes = [
                box(min_x, mid_y, mid_x, max_y),
                box(mid_x, mid_y, max_x, max_y),
                box(min_x, min_y, mid_x, mid_y),
                box(mid_x, min_y, max_x, mid_y),
            ]
            for chunk in boxes:
                intersection = piece.intersection(chunk)
                if intersection.is_empty:
                    continue
                next_pieces.extend(_extract_polygons(intersection))
        pieces = next_pieces
    return pieces


def _dedupe_features(features: List[Dict], response_format: str) -> List[Dict]:
    """Deduplicate features by PLSSID and FRSTDIVNO."""
    seen = set()
    unique: List[Dict] = []
    for feature in features:
        attrs = feature.get("attributes") if response_format == "json" else feature.get("properties", {})
        plssid = attrs.get("PLSSID")
        section = attrs.get("FRSTDIVNO")
        if plssid is None or section is None:
            continue
        key = f"{plssid}_{section}"
        if key in seen:
            continue
        seen.add(key)
        unique.append(feature)
    return unique


def _extract_acres(attrs: Dict, area_field: Optional[str]) -> float:
    """Extract acres from attributes with fallback to area field."""
    if attrs.get("GISACRE") is not None:
        return attrs.get("GISACRE")
    if area_field and attrs.get(area_field) is not None:
        area_val = attrs.get(area_field)
        try:
            return float(area_val) * 0.000247105
        except (TypeError, ValueError):
            return 0
    return 0


def _get_plss_for_polygon(geom: BaseGeometry, state: Optional[str] = None) -> List[Dict]:
    """
    Get all PLSS sections that intersect a polygon.

    Args:
        geom: Shapely geometry (Polygon or MultiPolygon) in WGS84
        state: Optional State code ('AZ', 'CA', 'NV', etc.). If None, auto-detect.

    Returns:
        list of dicts with section, township, range for each intersecting section
    """
    resolved_state = _resolve_state(geom, state)
    url_candidates = [
        _STATE_URLS.get(resolved_state),
        _DEFAULT_STATE_URL,
    ]
    url_candidates = [url for url in url_candidates if url]

    def _query_geometry(target_geom: BaseGeometry) -> List[Dict]:
        esri_geom = _build_esri_polygon(target_geom)
        errors: List[str] = []
        for url in url_candidates:
            try:
                out_fields, area_field = _resolve_out_fields(url, _DEFAULT_FIELDS)
                data = _request_plss_with_fallback(
                    esri_geom,
                    url,
                    return_geometry=False,
                    response_format="json",
                    out_fields=out_fields,
                )
                features = data.get("features", [])
                for feature in features:
                    feature["attributes"]["_area_field"] = area_field
                return features
            except RuntimeError as exc:
                errors.append(str(exc))
                continue
        raise RuntimeError(" | ".join(errors))

    try:
        features = _query_geometry(geom)
    except RuntimeError:
        pieces: List[Polygon] = []
        for polygon in _extract_polygons(geom):
            pieces.extend(_split_polygon_exact(polygon))
        features = []
        for piece in pieces:
            try:
                features.extend(_query_geometry(piece))
            except RuntimeError:
                continue

    if not features:
        return []

    results: List[Dict] = []
    seen = set()  # Track unique sections to avoid duplicates

    for feature in _dedupe_features(features, "json"):
        attrs = feature["attributes"]
        plssid = attrs["PLSSID"]
        section = attrs["FRSTDIVNO"]

        # Create unique key
        key = f"{plssid}_{section}"
        if key in seen:
            continue
        seen.add(key)

        # Parse PLSSID: format is like "AZ140050N0020W0SN260"
        township_num = int(plssid[4:7])
        township_dir = plssid[8]
        range_num = int(plssid[9:12])
        range_dir = plssid[13]

        area_field = attrs.get("_area_field")
        acres = _extract_acres(attrs, area_field)

        results.append(
            {
                "section": section,
                "township": f"T{township_num}{township_dir}",
                "range": f"R{range_num}{range_dir}",
                "township_num": township_num,
                "township_dir": township_dir,
                "range_num": range_num,
                "range_dir": range_dir,
                "plssid": plssid,
                "acres": acres,
                "description": f"Section {section}, T{township_num}{township_dir}, R{range_num}{range_dir}",
                "state": resolved_state,
            }
        )

    # Sort by township, range, section for clean output
    results.sort(key=lambda x: (x["township_num"], x["township_dir"], x["range_num"], x["range_dir"], x["section"]))

    return results


def get_plss_from_file(filepath: str, state: Optional[str] = None) -> List[Dict]:
    """
    Get PLSS sections for a polygon from a geospatial file.

    Args:
        filepath: Path to GeoPackage, Shapefile, GeoJSON, etc.
        state: Optional State code ('AZ', 'CA', 'NV', etc.). If None, auto-detect.

    Returns:
        list of dicts with PLSS information
    """
    geom = _load_wgs84_geometry(filepath)
    return _get_plss_for_polygon(geom, state)


def _format_plss_summary(plss_list: List[Dict]) -> str:
    """
    Format PLSS results into a readable summary.

    Args:
        plss_list: List of PLSS dicts from _get_plss_for_polygon

    Returns:
        str: Formatted summary
    """
    if not plss_list:
        return "No PLSS sections found"

    # Group by township and range
    from collections import defaultdict

    by_township_range = defaultdict(list)

    for item in plss_list:
        key = (item["township"], item["range"])
        by_township_range[key].append(item["section"])

    lines = []
    lines.append(f"Total sections intersected: {len(plss_list)}")
    lines.append("")

    for (township, range_), sections in sorted(by_township_range.items()):
        sections_str = ", ".join(map(str, sorted(sections)))
        lines.append(f"{township} {range_}: Sections {sections_str}")

    lines.append("")
    lines.append("Complete List:")
    for item in plss_list:
        lines.append(f"  {item['description']} ({item['acres']:.1f} acres)")

    return "\n".join(lines)


def get_plss_simple(filepath: str, state: Optional[str] = None) -> List[str]:
    """
    Simplest version - just returns a list of section descriptions.

    Returns:
        list of strings like ["Section 26, T5N, R2W", "Section 27, T5N, R2W"]
    """
    results = get_plss_from_file(filepath, state)
    return [r["description"] for r in results]


@register_dataset(
    id="BLM_PLSS_SECTIONS",
    name="PLSS Sections",
    description="Download BLM Public Land Survey System section boundaries",
    default_enabled=True,
    options=[],
    result_keys=["plss_files", "plss_data"]
)
def export_plss_shapefile(filepath: str, output_path: str, state: Optional[str] = None) -> str:
    """
    Fetch intersecting PLSS sections and export them as a Shapefile.

    Args:
        filepath: Path to AOI dataset (GeoPackage, Shapefile, GeoJSON, etc.)
        output_path: Destination path for the Shapefile (.shp)
        state: Optional override for state detection

    Returns:
        str: The output path that was written.
    """
    geom = _load_wgs84_geometry(filepath)
    resolved_state = _resolve_state(geom, state)
    esri_geom = _build_esri_polygon(geom)

    url_candidates = [
        _STATE_URLS.get(resolved_state),
        _DEFAULT_STATE_URL,
    ]
    url_candidates = [url for url in url_candidates if url]

    def _query_geometry(target_geom: BaseGeometry) -> List[Dict]:
        esri_geom = _build_esri_polygon(target_geom)
        errors: List[str] = []
        for url in url_candidates:
            try:
                data = _request_plss_with_fallback(
                    esri_geom,
                    url,
                    return_geometry=True,
                    response_format="geojson",
                    out_fields="*",
                )
                return data.get("features", [])
            except RuntimeError as exc:
                errors.append(str(exc))
                continue
        raise RuntimeError(" | ".join(errors))

    try:
        features = _query_geometry(geom)
    except RuntimeError:
        pieces: List[Polygon] = []
        for polygon in _extract_polygons(geom):
            pieces.extend(_split_polygon_exact(polygon))
        features = []
        for piece in pieces:
            try:
                features.extend(_query_geometry(piece))
            except RuntimeError:
                continue

    features = _dedupe_features(features, "geojson")
    if not features:
        raise ValueError("No PLSS sections found for the supplied AOI")

    output_path = Path(output_path)
    is_file_path = output_path.suffix.lower() == ".shp"
    base_dir = output_path.parent if is_file_path else output_path
    shapefile_name = output_path.name if is_file_path else "plss_sections.shp"

    first_attrs = features[0]["properties"]
    plssid = first_attrs.get("PLSSID", "")
    section = first_attrs.get("FRSTDIVNO", "Section")

    try:
        township_num = int(plssid[4:7])
        township_dir = plssid[8]
        range_num = int(plssid[9:12])
        range_dir = plssid[13]
        folder_name = f"T{township_num}{township_dir}_S{section}_R{range_num}{range_dir}"
    except (ValueError, IndexError, TypeError):
        folder_name = f"PLSS_{section}"

    folder_name = folder_name.replace(" ", "")
    target_dir = base_dir / folder_name
    target_dir.mkdir(parents=True, exist_ok=True)

    shapefile_path = target_dir / shapefile_name

    gdf = gpd.GeoDataFrame.from_features(features, crs="EPSG:4326")
    gdf.to_file(shapefile_path, driver="ESRI Shapefile")
    return str(shapefile_path)