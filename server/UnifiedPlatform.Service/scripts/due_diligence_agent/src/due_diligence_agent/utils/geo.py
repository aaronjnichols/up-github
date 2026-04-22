import os
import zipfile
from typing import Dict, Iterable, List, Optional, Tuple

import geopandas as gpd
import pandas as pd
import requests
from pyproj import Transformer
from shapely import build_area
from shapely.geometry import (
    GeometryCollection,
    LineString,
    MultiLineString,
    MultiPolygon,
    Point,
    Polygon,
    mapping,
)
from shapely.geometry.base import BaseGeometry
from shapely.ops import transform, unary_union

try:
    import pyogrio
except ImportError:  # pragma: no cover - exercised via helper patching in tests
    pyogrio = None

_VALID_GEOMETRY_TYPES = {"Polygon", "MultiPolygon"}
_SUPPORTED_AOI_GEOMETRY_TYPES = _VALID_GEOMETRY_TYPES | {"LineString", "MultiLineString"}
_REQUIRED_SHP_COMPONENTS = {".shp", ".shx", ".dbf", ".prj"}
_MAX_EXTRACT_BYTES = 500 * 1024 * 1024  # 500 MB limit
_KML_READ_DRIVERS = ("LIBKML", "KML")
_ALBERS_CRS = "EPSG:5070"
_MAX_AOI_ACRES = 10_000
_SQM_TO_ACRES = 0.000247105

_CENSUS_GEOCODER_URL = "https://geocoding.geo.census.gov/geocoder/geographies/coordinates"
_TIGER_STATE_COUNTY_URL = "https://tigerweb.geo.census.gov/arcgis/rest/services/TIGERweb/State_County/MapServer"
_TIGER_PLACES_URL = "https://tigerweb.geo.census.gov/arcgis/rest/services/TIGERweb/Places_CouSub_ConCity_SubMCD/MapServer"
_WEB_MERCATOR = 3857


def _extract_aoi_zip(zip_path: str, extract_dir: str) -> str:
    """
    Extracts a zipped shapefile, validates required components, and returns the path to the .shp file.

    Args:
        zip_path: Path to the input ZIP file.
        extract_dir: Directory to extract contents into.

    Returns:
        str: Absolute path to the resolved .shp file.

    Raises:
        ValueError: If ZIP is invalid, missing required components, or contains multiple shapefiles.
    """
    os.makedirs(extract_dir, exist_ok=True)

    try:
        with zipfile.ZipFile(zip_path, "r") as zf:
            # Check for zip bomb
            total_size = sum(info.file_size for info in zf.infolist())
            if total_size > _MAX_EXTRACT_BYTES:
                raise ValueError(f"ZIP contents exceed {_MAX_EXTRACT_BYTES // (1024 * 1024)} MB limit.")

            # Check for path traversal
            for member in zf.infolist():
                # Get the absolute path of the potential extraction target
                target = os.path.realpath(os.path.join(extract_dir, member.filename))
                # Get the absolute path of the extraction directory
                extract_dir_abs = os.path.realpath(extract_dir)

                if not target.startswith(extract_dir_abs):
                    raise ValueError(f"Path traversal detected in ZIP: {member.filename}")

            zf.extractall(extract_dir)
    except zipfile.BadZipFile:
        raise ValueError("The uploaded file is not a valid ZIP archive.")
    except Exception as e:
        if isinstance(e, ValueError):
            raise
        raise ValueError(f"Failed to extract ZIP archive: {e}")

    # Find the .shp file
    shp_files = []
    for root, _, files in os.walk(extract_dir):
        for f in files:
            if f.lower().endswith(".shp"):
                shp_files.append(os.path.join(root, f))

    if not shp_files:
        raise ValueError("ZIP archive does not contain a .shp file.")

    if len(shp_files) > 1:
        file_names = [os.path.basename(f) for f in shp_files]
        raise ValueError(f"ZIP archive contains multiple .shp files: {file_names}. Please provide only one shapefile.")

    shp_path = shp_files[0]
    base_path = os.path.splitext(shp_path)[0]

    # Validate required components
    missing = []
    # Shapefiles commonly have mixed casing, so we check case-insensitively
    actual_files = os.listdir(os.path.dirname(shp_path))
    actual_files_lower = [f.lower() for f in actual_files]
    base_name_lower = os.path.basename(base_path).lower()

    for ext in _REQUIRED_SHP_COMPONENTS:
        if f"{base_name_lower}{ext}" not in actual_files_lower:
            missing.append(ext)

    if missing:
        raise ValueError(f"Invalid Shapefile in ZIP. Missing required component(s): {', '.join(missing)}")

    return shp_path


def validate_aoi(aoi_path: str) -> gpd.GeoDataFrame:
    """
    Load and validate the AOI file.

    Args:
        aoi_path: Path to AOI file.

    Returns:
        GeoDataFrame in WGS84.

    Raises:
        ValueError: If the file has no CRS or contains non-polygon geometries.
    """
    gdf, _ = _load_validated_aoi(aoi_path)
    return gdf


def normalize_aoi_path(aoi_path: str, output_dir: str) -> Tuple[str, gpd.GeoDataFrame, bool]:
    """
    Normalize an AOI path to a polygon shapefile when linework conversion is needed
    or when KML input must be canonicalized for downstream readers.

    Args:
        aoi_path: Path to the input AOI file.
        output_dir: Directory where the derived shapefile should be written.

    Returns:
        Tuple of (effective_aoi_path, validated_gdf, was_polygonized).
    """
    gdf, was_polygonized = _load_validated_aoi(aoi_path)
    _enforce_aoi_size_limit(gdf)

    if not was_polygonized and not _is_kml_path(aoi_path):
        return aoi_path, gdf, False

    os.makedirs(output_dir, exist_ok=True)
    normalized_path = os.path.join(output_dir, "normalized_aoi.shp")
    _delete_shapefile_family(normalized_path)
    gdf.loc[:, ["geometry"]].to_file(normalized_path, driver="ESRI Shapefile")
    return normalized_path, gdf, was_polygonized


def _is_kml_path(aoi_path: str) -> bool:
    """Return True when the AOI path points to a KML file."""
    return os.path.splitext(aoi_path)[1].lower() == ".kml"


def _calculate_area_acres(gdf: gpd.GeoDataFrame) -> float:
    """Calculate the total AOI area in acres using an equal-area projection."""
    if gdf.empty:
        return 0.0
    gdf_albers = gdf.to_crs(_ALBERS_CRS)
    return float(gdf_albers.geometry.area.sum() * _SQM_TO_ACRES)


def _enforce_aoi_size_limit(gdf: gpd.GeoDataFrame) -> None:
    """Raise when the AOI exceeds the supported acreage limit."""
    aoi_acres = _calculate_area_acres(gdf)

    if aoi_acres > _MAX_AOI_ACRES:
        raise ValueError(
            f"AOI is {aoi_acres:,.2f} acres. "
            f"The Due Diligence tool supports AOIs up to {_MAX_AOI_ACRES:,} acres."
        )


def _get_kml_read_driver() -> str:
    """Return the configured GDAL KML driver name for pyogrio-backed reads."""
    if pyogrio is None:
        raise ValueError(
            "KML AOI support is unavailable because pyogrio is not installed in this environment."
        )

    available_drivers = pyogrio.list_drivers()
    for driver_name in _KML_READ_DRIVERS:
        driver_mode = available_drivers.get(driver_name)
        if driver_mode and "r" in driver_mode:
            return driver_name

    raise ValueError(
        "KML AOI support is unavailable because the GDAL KML driver is not enabled in this environment."
    )


def _read_kml_file(aoi_path: str) -> gpd.GeoDataFrame:
    """Read a KML AOI through pyogrio and combine all non-empty layers."""
    driver_name = _get_kml_read_driver()

    try:
        layer_frames: List[gpd.GeoDataFrame] = []
        layer_infos = pyogrio.list_layers(aoi_path)
        for layer_info in layer_infos:
            layer_name = str(layer_info[0])
            layer_gdf = gpd.read_file(
                aoi_path,
                engine="pyogrio",
                driver=driver_name,
                layer=layer_name,
            )
            if not layer_gdf.empty:
                layer_frames.append(layer_gdf)

        if not layer_frames:
            layer_frames.append(gpd.read_file(aoi_path, engine="pyogrio", driver=driver_name))
    except Exception as exc:
        raise ValueError(f"Failed to read KML AOI '{aoi_path}': {exc}") from exc

    if not layer_frames:
        return gpd.GeoDataFrame({"geometry": []})

    combined = pd.concat(layer_frames, ignore_index=True)
    crs = next((frame.crs for frame in layer_frames if frame.crs is not None), None)
    return gpd.GeoDataFrame(combined, geometry="geometry", crs=crs)


def _read_aoi_file(aoi_path: str) -> gpd.GeoDataFrame:
    """Read an AOI file with explicit handling for KML inputs."""
    if _is_kml_path(aoi_path):
        return _read_kml_file(aoi_path)
    return gpd.read_file(aoi_path)


def _get_state_from_point(point: Point):
    """
    Determine the US state for a given point (WGS84) via Census services.

    Args:
        point: shapely Point object

    Returns:
        str: Two-letter state code (e.g. 'AZ', 'CA') or None if not found
    """
    location = _get_location_from_point(point)
    if location:
        return location.get("state_code")
    return None


def _get_location_from_point(point: Point) -> Optional[Dict[str, str]]:
    """
    Get city, county, and state for a given point (WGS84) via Census services.

    Args:
        point: shapely Point object

    Returns:
        Dict with city, county, state, and state_code or None if not found
    """
    location = _get_location_from_point_census(point)
    if location:
        location["source"] = "census_geocoder"
        return location

    location = _get_location_from_point_tiger(point)
    if location:
        location["source"] = "tigerweb"
        return location

    return None


def _get_location_from_point_census(point: Point) -> Optional[Dict[str, str]]:
    """Lookup location via Census Geocoder."""
    params = {
        "x": point.x,
        "y": point.y,
        "benchmark": "Public_AR_Current",
        "vintage": "Current_Current",
        "format": "json",
    }

    try:
        response = requests.get(_CENSUS_GEOCODER_URL, params=params, timeout=10)
        response.raise_for_status()
        data = response.json()
        geographies = data.get("result", {}).get("geographies", {})

        state = (geographies.get("States") or [{}])[0]
        county = (geographies.get("Counties") or [{}])[0]

        place = None
        for key in ("Incorporated Places", "Census Designated Places", "Census Places", "County Subdivisions"):
            if geographies.get(key):
                place = geographies[key][0]
                break

        state_name = state.get("NAME")
        state_code = state.get("STUSAB")
        county_name = county.get("NAME")
        city_name = None

        if place:
            city_name = place.get("BASENAME") or place.get("NAME")

        if not state_name and not county_name and not city_name:
            return None

        return {
            "city": city_name,
            "county": county_name,
            "state": state_name,
            "state_code": state_code,
        }
    except Exception as exc:  # pylint: disable=broad-except
        print(f"Warning: Could not get location info from Census Geocoder: {exc}")
        return None


def _get_location_from_point_tiger(point: Point) -> Optional[Dict[str, str]]:
    """Lookup location via TIGERweb services."""
    try:
        transformer = Transformer.from_crs(4326, _WEB_MERCATOR, always_xy=True)
        x, y = transformer.transform(point.x, point.y)
    except Exception as exc:  # pylint: disable=broad-except
        print(f"Warning: Could not project point for TIGERweb: {exc}")
        return None

    def _query_layer(base_url: str, layer_id: int, out_fields: str) -> Optional[Dict[str, str]]:
        url = f"{base_url}/{layer_id}/query"
        params = {
            "geometry": f"{x},{y}",
            "geometryType": "esriGeometryPoint",
            "inSR": _WEB_MERCATOR,
            "spatialRel": "esriSpatialRelIntersects",
            "outFields": out_fields,
            "returnGeometry": "false",
            "f": "json",
        }
        try:
            response = requests.get(url, params=params, timeout=10)
            response.raise_for_status()
            data = response.json()
            if "error" in data:
                return None
            features = data.get("features") or []
            if not features:
                return None
            return features[0].get("attributes", {})
        except Exception:  # pylint: disable=broad-except
            return None

    state_attrs = _query_layer(_TIGER_STATE_COUNTY_URL, 0, "NAME,STUSAB,STATE")
    county_attrs = _query_layer(_TIGER_STATE_COUNTY_URL, 1, "NAME,STATE,COUNTY")

    place_attrs = _query_layer(_TIGER_PLACES_URL, 4, "BASENAME,NAME,STATE,PLACE")
    if not place_attrs:
        place_attrs = _query_layer(_TIGER_PLACES_URL, 5, "BASENAME,NAME,STATE,PLACE")

    state_name = state_attrs.get("NAME") if state_attrs else None
    state_code = state_attrs.get("STUSAB") if state_attrs else None
    county_name = county_attrs.get("NAME") if county_attrs else None
    city_name = None
    if place_attrs:
        city_name = place_attrs.get("BASENAME") or place_attrs.get("NAME")

    if not state_name and not county_name and not city_name:
        return None

    return {
        "city": city_name,
        "county": county_name,
        "state": state_name,
        "state_code": state_code,
    }


def _flatten_polygons(geom: BaseGeometry) -> List[Polygon]:
    """Return a list of Polygon objects extracted from geom."""
    if isinstance(geom, Polygon):
        return [geom]
    if isinstance(geom, MultiPolygon):
        return list(geom.geoms)
    if isinstance(geom, GeometryCollection):
        polys: List[Polygon] = []
        for part in geom.geoms:
            polys.extend(_flatten_polygons(part))
        return polys
    raise ValueError(f"Unsupported geometry type for query: {geom.geom_type}")


def _flatten_lines(geom: BaseGeometry) -> List[LineString]:
    """Return a list of LineString objects extracted from geom."""
    if isinstance(geom, LineString):
        return [geom]
    if isinstance(geom, MultiLineString):
        return list(geom.geoms)
    if isinstance(geom, GeometryCollection):
        lines: List[LineString] = []
        for part in geom.geoms:
            lines.extend(_flatten_lines(part))
        return lines
    return []


def _force_2d_geometry(geom: BaseGeometry) -> BaseGeometry:
    """Drop Z values from a geometry while preserving XY coordinates."""
    if geom is None or geom.is_empty or not getattr(geom, "has_z", False):
        return geom
    return transform(lambda x, y, z=None: (x, y), geom)


def _force_2d_gdf(gdf: gpd.GeoDataFrame) -> gpd.GeoDataFrame:
    """Return a copy of the GeoDataFrame with all geometries forced to 2D."""
    gdf_2d = gdf.copy()
    gdf_2d.geometry = gdf_2d.geometry.apply(_force_2d_geometry)
    return gdf_2d


def _normalize_aoi_geometries(gdf: gpd.GeoDataFrame) -> Tuple[gpd.GeoDataFrame, bool]:
    """Normalize supported AOI geometries into polygon features."""
    geom_types = set(gdf.geometry.geom_type)
    invalid_types = geom_types - _SUPPORTED_AOI_GEOMETRY_TYPES

    if invalid_types:
        raise ValueError(
            "AOI must contain polygon geometries or closed polyline boundaries, "
            f"but found: {', '.join(sorted(invalid_types))}."
        )

    if geom_types and geom_types <= _VALID_GEOMETRY_TYPES:
        return gdf, False

    polygon_parts: List[Polygon] = []
    line_parts: List[LineString] = []

    for geom in gdf.geometry:
        if geom is None or geom.is_empty:
            continue
        if geom.geom_type in _VALID_GEOMETRY_TYPES or geom.geom_type == "GeometryCollection":
            polygon_parts.extend(_flatten_polygons(geom))
        line_parts.extend(_flatten_lines(geom))

    if line_parts:
        polygonized_geom = build_area(unary_union(line_parts))
        polygonized_parts = _flatten_polygons(polygonized_geom)
        if not polygonized_parts:
            raise ValueError(
                "AOI linework could not be converted to polygon geometry. "
                "Please ensure the CAD polylines form one or more closed boundaries."
            )
        polygon_parts.extend(polygonized_parts)

    if not polygon_parts:
        raise ValueError("AOI file does not contain any polygon area after normalization.")

    normalized_geom = unary_union(polygon_parts)
    normalized_parts = _flatten_polygons(normalized_geom)
    normalized_gdf = gpd.GeoDataFrame({"geometry": normalized_parts}, crs=gdf.crs)
    return normalized_gdf, bool(line_parts)


def _load_validated_aoi(aoi_path: str) -> Tuple[gpd.GeoDataFrame, bool]:
    """Read, validate, and normalize an AOI file into WGS84 polygon geometry."""
    gdf = _read_aoi_file(aoi_path)

    if len(gdf) == 0:
        raise ValueError(f"AOI file is empty: {aoi_path}")

    if gdf.crs is None:
        raise ValueError(
            f"AOI file has no coordinate reference system (CRS) defined: {aoi_path}. "
            "Please define a CRS for the file (e.g., EPSG:4326 for WGS84)."
        )

    if gdf.crs.to_epsg() != 4326:
        gdf = gdf.to_crs("EPSG:4326")

    gdf = _force_2d_gdf(gdf)

    return _normalize_aoi_geometries(gdf)


def _delete_shapefile_family(shapefile_path: str) -> None:
    """Delete an existing shapefile and common sidecar files."""
    base_path = os.path.splitext(shapefile_path)[0]
    for ext in (".shp", ".shx", ".dbf", ".prj", ".cpg", ".qix"):
        target = base_path + ext
        if os.path.exists(target):
            os.remove(target)


def _build_rings(polygons: Iterable[Polygon]) -> List[List[List[float]]]:
    """Convert polygons into Esri-style rings."""
    rings: List[List[List[float]]] = []
    for poly in polygons:
        coords = mapping(poly)["coordinates"]
        for ring in coords:
            rings.append([[pt[0], pt[1]] for pt in ring])
    return rings


def _build_esri_polygon(geom: BaseGeometry) -> Dict:
    """Build an Esri polygon geometry dict from a shapely geometry."""
    polygons = _flatten_polygons(geom)
    return {
        "rings": _build_rings(polygons),
        "spatialReference": {"wkid": 4326},
    }


def _load_wgs84_geometry(filepath: str) -> BaseGeometry:
    """Read a geospatial file and return its unioned geometry in WGS84."""
    gdf, _ = _load_validated_aoi(filepath)
    return gdf.geometry.union_all()
