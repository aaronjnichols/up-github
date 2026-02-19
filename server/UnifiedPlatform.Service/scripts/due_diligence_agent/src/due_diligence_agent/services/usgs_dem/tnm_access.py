"""TNM Access helpers for LAZ candidate discovery."""

import time
from typing import Any, Dict, List, Optional, Tuple
from urllib.parse import urlparse

import geopandas as gpd
import requests
from shapely.geometry import box
from shapely.prepared import prep

from .constants import (
    _TNM_LAZ_DATASET,
    _TNM_LAZ_FORMATS,
    _TNM_MAX_PAGE_SIZE,
    _TNM_PRODUCTS_URL,
    _TNM_RETRIES,
    _TNM_RETRY_DELAY,
    _TNM_TIMEOUT,
)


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


def _query_tnm_products(params: Dict[str, str]) -> List[Dict[str, Any]]:
    """
    Query TNM products endpoint with pagination and retries.

    Args:
        params: Query-string parameters for TNM Access.

    Returns:
        List of product items from all pages.

    Raises:
        RuntimeError: If TNM request fails after retries.
    """
    base_params = dict(params)
    base_params["outputFormat"] = base_params.get("outputFormat", "JSON")
    base_params.pop("max", None)
    offset = int(base_params.pop("offset", "0"))

    page_size = _TNM_MAX_PAGE_SIZE
    all_items: List[Dict[str, Any]] = []

    while True:
        page_params = base_params.copy()
        page_params["offset"] = str(offset)
        page_params["max"] = str(page_size)

        data: Optional[Dict[str, Any]] = None
        last_error: Optional[Exception] = None

        for attempt in range(_TNM_RETRIES):
            try:
                resp = requests.get(
                    _TNM_PRODUCTS_URL,
                    params=page_params,
                    timeout=_TNM_TIMEOUT,
                )
                if resp.status_code in (429, 500, 502, 503, 504):
                    raise requests.exceptions.HTTPError(
                        f"HTTP {resp.status_code}", response=resp
                    )
                resp.raise_for_status()
                data = resp.json()
                break
            except (requests.exceptions.RequestException, ValueError) as exc:
                last_error = exc
                if attempt < _TNM_RETRIES - 1:
                    time.sleep(_TNM_RETRY_DELAY * (attempt + 1))
                    continue

        if data is None:
            raise RuntimeError(
                f"Failed to query TNM Access after {_TNM_RETRIES} attempts: {last_error}"
            )

        errors = data.get("errors") or []
        if errors:
            raise RuntimeError(f"TNM Access returned errors: {errors}")

        page_items = data.get("items", [])
        if not isinstance(page_items, list):
            raise RuntimeError("Invalid TNM Access response: 'items' is not a list")

        all_items.extend(page_items)

        total = data.get("total")
        total_int = int(total) if isinstance(total, int) else None

        if not page_items:
            break

        offset += len(page_items)
        if total_int is not None and offset >= total_int:
            break
        if total_int is None and len(page_items) < page_size:
            break

    return all_items


def _parse_workunit_project_from_laz_url(
    url: str,
) -> Tuple[Optional[str], Optional[str]]:
    """
    Parse project/workunit from a LAZ URL path.

    Expected pattern: /Projects/{project}/{workunit}/...
    """
    path = urlparse(url).path
    path_parts = [part for part in path.split("/") if part]

    for idx, part in enumerate(path_parts):
        if part.lower() == "projects" and idx + 3 < len(path_parts):
            project = path_parts[idx + 1]
            workunit = path_parts[idx + 2]
            data_type = path_parts[idx + 3].lower()
            if data_type in ("laz", "las"):
                return project, workunit

    return None, None


def _collect_tnm_laz_candidates_for_aoi(
    aoi_gdf: gpd.GeoDataFrame,
) -> List[Dict[str, Any]]:
    """
    Fetch TNM LPC candidates for an AOI bbox and normalize output records.

    Args:
        aoi_gdf: AOI GeoDataFrame.

    Returns:
        List of candidate dictionaries with url, bounding_box, project, workunit.
    """
    aoi_wgs84 = aoi_gdf if str(aoi_gdf.crs) == "EPSG:4326" else aoi_gdf.to_crs("EPSG:4326")
    bounds = aoi_wgs84.total_bounds
    bbox = f"{bounds[0]},{bounds[1]},{bounds[2]},{bounds[3]}"

    items = _query_tnm_products(
        {
            "datasets": _TNM_LAZ_DATASET,
            "prodFormats": _TNM_LAZ_FORMATS,
            "bbox": bbox,
            "outputFormat": "JSON",
        }
    )

    normalized: List[Dict[str, Any]] = []
    seen_urls = set()

    for item in items:
        urls = item.get("urls") or {}
        url = (
            item.get("downloadLazURL")
            or urls.get("LAZ")
            or item.get("downloadURL")
        )
        if not url:
            continue
        if not url.lower().endswith((".laz", ".las")):
            continue
        if url in seen_urls:
            continue

        bb = item.get("boundingBox") or {}
        bounding_box = None
        if all(k in bb for k in ("minX", "minY", "maxX", "maxY")):
            try:
                bounding_box = (
                    float(bb["minX"]),
                    float(bb["minY"]),
                    float(bb["maxX"]),
                    float(bb["maxY"]),
                )
            except (TypeError, ValueError):
                bounding_box = None

        project, workunit = _parse_workunit_project_from_laz_url(url)

        normalized.append(
            {
                "url": url,
                "bounding_box": bounding_box,
                "project": project,
                "workunit": workunit,
            }
        )
        seen_urls.add(url)

    return normalized


def _filter_tnm_candidates_by_aoi(
    candidates: List[Dict[str, Any]],
    aoi_gdf: gpd.GeoDataFrame,
) -> List[Dict[str, Any]]:
    """
    Filter TNM candidates by exact AOI intersection using candidate bounding boxes.

    Candidates without a bounding box are retained for safety.
    """
    if not candidates:
        return []

    aoi_wgs84 = aoi_gdf if str(aoi_gdf.crs) == "EPSG:4326" else aoi_gdf.to_crs("EPSG:4326")
    aoi_geom = aoi_wgs84.geometry.union_all()
    aoi_prepared = prep(aoi_geom)
    aoi_bounds = tuple(aoi_wgs84.total_bounds)

    filtered: List[Dict[str, Any]] = []
    for candidate in candidates:
        bounds = candidate.get("bounding_box")
        if not bounds:
            filtered.append(candidate)
            continue
        if not _bounds_intersect(bounds, aoi_bounds):
            continue
        tile_box = box(bounds[0], bounds[1], bounds[2], bounds[3])
        if aoi_prepared.intersects(tile_box):
            filtered.append(candidate)

    return filtered