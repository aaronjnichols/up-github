"""AOI filtering logic for USGS DEM tiles."""

from typing import Any, Dict, List, Optional, Tuple, Union

import geopandas as gpd
from shapely.geometry import box
from shapely.prepared import prep
from tqdm import tqdm

from .constants import _FILENAME_PARSE_THRESHOLD
from .metadata import _collect_tile_info
from .tile_parsing import _infer_tile_size_from_coords, _parse_tile_coords


def _bounds_intersect(
    tile_bounds: Tuple[float, float, float, float],
    aoi_bounds: Tuple[float, float, float, float],
) -> bool:
    """Fast bbox intersection check."""
    return not (
        tile_bounds[2] < aoi_bounds[0]
        or tile_bounds[0] > aoi_bounds[2]
        or tile_bounds[3] < aoi_bounds[1]
        or tile_bounds[1] > aoi_bounds[3]
    )


def _filter_raster_tiles_by_metadata(
    tile_urls: List[str], aoi_gdf: gpd.GeoDataFrame
) -> Tuple[List[str], List[Dict[str, Any]]]:
    """
    Filter raster tiles using metadata-based bounds + CRS checks.

    Returns:
        Tuple of (intersecting_urls, tile_info_list)
    """
    if not tile_urls:
        return [], []

    from . import _read_raster_tile_info

    tile_infos = _collect_tile_info(
        tile_urls, _read_raster_tile_info, "Reading tile metadata"
    )

    if not tile_infos:
        print("  Warning: No tile metadata could be read")
        return [], []

    # Cache AOI geometry per CRS
    aoi_union_cache: Dict[str, Any] = {}
    aoi_bounds_cache: Dict[str, Tuple[float, float, float, float]] = {}
    aoi_prepared_cache: Dict[str, Any] = {}

    def _get_aoi_union(crs_key: str):
        if crs_key not in aoi_union_cache:
            aoi_proj = aoi_gdf.to_crs(crs_key)
            aoi_union_cache[crs_key] = aoi_proj.geometry.union_all()
            aoi_bounds_cache[crs_key] = tuple(aoi_proj.total_bounds)
            aoi_prepared_cache[crs_key] = prep(aoi_union_cache[crs_key])
        return (
            aoi_union_cache[crs_key],
            aoi_bounds_cache[crs_key],
            aoi_prepared_cache[crs_key],
        )

    intersecting: List[str] = []
    for info in tile_infos:
        crs_key = info["crs"]
        _, aoi_bounds, aoi_prepared = _get_aoi_union(crs_key)
        bounds = info["bounds"]
        if not _bounds_intersect(bounds, aoi_bounds):
            continue
        tile_box = box(bounds[0], bounds[1], bounds[2], bounds[3])

        if aoi_prepared.intersects(tile_box):
            intersecting.append(info["url"])

    return intersecting, tile_infos


def _filter_pointcloud_tiles_by_metadata(
    tile_urls: List[str],
    aoi_gdf: gpd.GeoDataFrame,
    tile_crs_hint: Optional[str] = None,
) -> Tuple[List[str], List[Dict[str, Any]]]:
    """
    Filter LAZ/LAS tiles using header bounds + CRS hint.

    Args:
        tile_urls: LAZ/LAS URLs.
        aoi_gdf: AOI GeoDataFrame in WGS84.
        tile_crs_hint: CRS to interpret LAZ bounds in (defaults to UTM zone).

    Returns:
        Tuple of (intersecting_urls, tile_info_list)
    """
    if not tile_urls:
        return [], []

    from . import _read_laz_tile_info

    tile_infos = _collect_tile_info(
        tile_urls, _read_laz_tile_info, "Reading LAZ headers"
    )

    if not tile_infos:
        print("  Warning: No LAZ header metadata could be read")
        return [], []

    tile_crs = tile_crs_hint or _detect_utm_zone(aoi_gdf)
    try:
        aoi_proj = aoi_gdf.to_crs(tile_crs)
    except Exception as exc:  # pylint: disable=broad-except
        print(f"  Warning: Could not convert AOI to {tile_crs}: {exc}")
        tile_crs = _detect_utm_zone(aoi_gdf)
        aoi_proj = aoi_gdf.to_crs(tile_crs)

    aoi_geom = aoi_proj.geometry.union_all()
    aoi_prepared = prep(aoi_geom)
    aoi_bounds = tuple(aoi_proj.total_bounds)

    intersecting: List[str] = []
    for info in tile_infos:
        bounds = info["bounds"]
        if not _bounds_intersect(bounds, aoi_bounds):
            continue
        tile_box = box(bounds[0], bounds[1], bounds[2], bounds[3])
        if aoi_prepared.intersects(tile_box):
            intersecting.append(info["url"])

    return intersecting, tile_infos


def _detect_utm_zone(aoi_gdf: gpd.GeoDataFrame) -> str:
    """
    Detect the appropriate UTM zone EPSG code for the AOI centroid.

    Args:
        aoi_gdf: GeoDataFrame in WGS84.

    Returns:
        EPSG code string (e.g., 'EPSG:32612' for UTM Zone 12N).
    """
    centroid = aoi_gdf.geometry.union_all().centroid
    lon = centroid.x
    lat = centroid.y

    zone_number = int((lon + 180) / 6) + 1

    if lat >= 0:
        epsg = 32600 + zone_number
    else:
        epsg = 32700 + zone_number

    return f"EPSG:{epsg}"


def _prefilter_raster_urls_by_filename(
    tile_urls: List[str],
    aoi_gdf: gpd.GeoDataFrame,
    sample_info: Dict[str, Any],
) -> Optional[List[str]]:
    """
    Prefilter raster URLs using filename coordinates when reliable.

    Returns:
        Candidate URLs if filename-based filtering is validated, otherwise None.
    """
    from . import _read_raster_tile_info

    parsed: List[Tuple[str, Tuple[int, int]]] = []
    unparsed: List[str] = []

    for url in tile_urls:
        filename = url.split("/")[-1]
        coords = _parse_tile_coords(filename)
        if coords:
            parsed.append((url, coords))
        else:
            unparsed.append(url)

    parse_ratio = len(parsed) / max(len(tile_urls), 1)
    if not parsed or parse_ratio < _FILENAME_PARSE_THRESHOLD:
        return None

    # Infer a conservative tile size from metadata and filename grid spacing
    inferred_size = _infer_tile_size_from_coords([coord for _, coord in parsed])
    tile_size_hint = max(
        sample_info["tile_size"] or 0.0,
        inferred_size or 0.0,
    )
    if tile_size_hint <= 0:
        tile_size_hint = sample_info["tile_size"] or 1000.0

    # Validate filename coordinates are near actual bounds for a few samples
    samples = parsed[: min(3, len(parsed))]
    for url, coords in samples:
        if url == sample_info["url"]:
            info = sample_info
        else:
            info = _read_raster_tile_info(url)
        if not info:
            return None
        bounds = info["bounds"]
        if not (
            bounds[0] - tile_size_hint <= coords[0] <= bounds[2] + tile_size_hint
            and bounds[1] - tile_size_hint <= coords[1] <= bounds[3] + tile_size_hint
        ):
            return None

    # Prefilter using padded filename coordinates against AOI bounds
    aoi_proj = aoi_gdf.to_crs(sample_info["crs"])
    aoi_bounds = tuple(aoi_proj.total_bounds)
    candidate_urls = []
    for url, coords in parsed:
        easting, northing = coords
        padded_bounds = (
            easting - tile_size_hint,
            northing - tile_size_hint,
            easting + tile_size_hint,
            northing + tile_size_hint,
        )
        if _bounds_intersect(padded_bounds, aoi_bounds):
            candidate_urls.append(url)

    candidate_urls.extend(unparsed)
    # Dedupe while preserving order
    candidate_urls = list(dict.fromkeys(candidate_urls))
    return candidate_urls


def _filter_raster_tiles_by_aoi(
    tile_urls: List[str],
    aoi_gdf: gpd.GeoDataFrame,
) -> Tuple[List[str], List[Dict[str, Any]]]:
    """
    Filter raster tiles using filename prefilter when reliable.

    Returns:
        Tuple of (intersecting_urls, tile_info_list)
    """
    from . import _read_raster_tile_info

    if not tile_urls:
        return [], []

    sample_info = _read_raster_tile_info(tile_urls[0])
    candidate_urls = None
    if sample_info:
        candidate_urls = _prefilter_raster_urls_by_filename(
            tile_urls, aoi_gdf, sample_info
        )
    if candidate_urls is None:
        candidate_urls = tile_urls

    intersecting, tile_infos = _filter_raster_tiles_by_metadata(
        candidate_urls, aoi_gdf
    )

    print(
        f"Found {len(intersecting)} tiles intersecting AOI "
        f"(from {len(tile_urls)} total)"
    )

    return intersecting, tile_infos


def _filter_tiles_by_filename(
    tile_urls: List[str],
    aoi_gdf: gpd.GeoDataFrame,
    tile_size_m: int = 1000,
    tile_crs_hint: Optional[str] = None,
    tile_size_hint: Optional[float] = None,
) -> List[str]:
    """
    Filter tiles by filename-based coordinates and AOI intersection.

    Returns:
        List of URLs for tiles intersecting AOI.
    """
    tile_crs = tile_crs_hint or _detect_utm_zone(aoi_gdf)
    if tile_size_hint and tile_size_hint > 0:
        tile_size_m = int(round(tile_size_hint))

    try:
        aoi_proj = aoi_gdf.to_crs(tile_crs)
    except Exception as e:
        print(f"  Warning: Could not convert AOI to {tile_crs}: {e}")
        tile_crs = _detect_utm_zone(aoi_gdf)
        aoi_proj = aoi_gdf.to_crs(tile_crs)

    aoi_geom = aoi_proj.geometry.union_all()
    aoi_prepared = prep(aoi_geom)
    aoi_bounds = tuple(aoi_proj.total_bounds)
    bounds = aoi_proj.total_bounds
    print(
        f"  AOI bounds ({tile_crs}): E {bounds[0]:.0f}-{bounds[2]:.0f}, "
        f"N {bounds[1]:.0f}-{bounds[3]:.0f}"
    )

    # Infer tile size if not provided (using coordinate deltas)
    parsed_coords = []
    for url in tile_urls:
        filename = url.split("/")[-1]
        coords = _parse_tile_coords(filename)
        if coords:
            parsed_coords.append(coords)

    if parsed_coords and (tile_size_hint is None):
        inferred_size = _infer_tile_size_from_coords(parsed_coords)
        if inferred_size:
            tile_size_m = int(round(inferred_size))

    intersecting: List[str] = []
    for url in tqdm(tile_urls, desc="Checking tiles", unit="tile"):
        filename = url.split("/")[-1]
        coords = _parse_tile_coords(filename)
        if coords:
            easting, northing = coords
            tile_bounds = (
                easting,
                northing,
                easting + tile_size_m,
                northing + tile_size_m,
            )
            if not _bounds_intersect(tile_bounds, aoi_bounds):
                continue
            tile_box = box(tile_bounds[0], tile_bounds[1], tile_bounds[2], tile_bounds[3])
            if aoi_prepared.intersects(tile_box):
                intersecting.append(url)

    print(
        f"Found {len(intersecting)} tiles intersecting AOI "
        f"(from {len(tile_urls)} total)"
    )
    return intersecting


def _filter_tiles_by_aoi(
    tile_urls: List[str],
    aoi_gdf: gpd.GeoDataFrame,
    tile_size_m: int = 1000,
    return_tile_info: bool = False,
    tile_crs_hint: Optional[str] = None,
    tile_size_hint: Optional[float] = None,
) -> Union[List[str], Tuple[List[str], List[Dict[str, Any]]]]:
    """
    Filter tiles to only those intersecting AOI.

    For raster tiles (GeoTIFF), this function reads tile bounds + CRS
    from metadata using /vsicurl/ and intersects against the AOI.

    For LAZ/LAS tiles, it uses LAZ header bounds via HTTP range requests.
    If header metadata is unavailable, it falls back to filename-based
    coordinate parsing.

    Args:
        tile_urls: List of tile URLs.
        aoi_gdf: AOI GeoDataFrame in WGS84.
        tile_size_m: Tile size in meters (default 1000, may be auto-detected).
        return_tile_info: If True, also return tile metadata info.
        tile_crs_hint: Optional CRS override for filename-based filtering.
        tile_size_hint: Optional tile size override for filename-based filtering.

    Returns:
        List of URLs for tiles intersecting AOI. If return_tile_info=True,
        returns (urls, tile_info_list).
    """
    print("Filtering tiles by AOI intersection...")

    if not tile_urls:
        print("  No tiles to filter")
        return ([], []) if return_tile_info else []

    is_raster = all(url.lower().endswith((".tif", ".tiff")) for url in tile_urls)
    is_laz = all(url.lower().endswith((".laz", ".las")) for url in tile_urls)

    if is_raster:
        intersecting, tile_infos = _filter_raster_tiles_by_aoi(tile_urls, aoi_gdf)
        return (intersecting, tile_infos) if return_tile_info else intersecting

    if is_laz:
        # Prefer LAZ header metadata for robust filtering
        intersecting, tile_infos = _filter_pointcloud_tiles_by_metadata(
            tile_urls, aoi_gdf, tile_crs_hint=tile_crs_hint
        )
        if tile_infos:
            print(
                f"Found {len(intersecting)} tiles intersecting AOI "
                f"(from {len(tile_urls)} total)"
            )
            return (intersecting, tile_infos) if return_tile_info else intersecting

    # Non-raster fallback: filename-based filtering (e.g., LAZ without header)
    intersecting = _filter_tiles_by_filename(
        tile_urls,
        aoi_gdf,
        tile_size_m=tile_size_m,
        tile_crs_hint=tile_crs_hint,
        tile_size_hint=tile_size_hint,
    )
    return (intersecting, []) if return_tile_info else intersecting
