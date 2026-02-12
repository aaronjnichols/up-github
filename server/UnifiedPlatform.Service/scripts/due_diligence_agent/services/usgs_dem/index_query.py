"""USGS 3DEP index queries and tile listings."""

import json
import time
from typing import Dict, List

import requests

from .constants import _INDEX_LAYER, _MAX_RETRIES, _OUT_FIELDS, _PAGE_SIZE, _RETRY_DELAY


def _query_3dep_index(esri_geom: Dict) -> List[Dict]:
    """
    Query USGS 3DEP Index for OPR workunits intersecting geometry.

    Args:
        esri_geom: Geometry in Esri JSON format.

    Returns:
        List of workunit metadata dictionaries.

    Raises:
        RuntimeError: If the API request fails after retries.
    """
    print("Querying USGS 3DEP Index...")

    base_params = {
        "f": "json",
        "where": "sourcedem_link IS NOT NULL",
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": ",".join(_OUT_FIELDS),
        "returnGeometry": "false",
        "orderByFields": "workunit",
        "resultRecordCount": _PAGE_SIZE,
    }

    items = []
    result_offset = 0

    while True:
        params = base_params.copy()
        params["resultOffset"] = result_offset

        for attempt in range(_MAX_RETRIES):
            try:
                resp = requests.post(
                    _INDEX_LAYER,
                    data={**params, "geometry": json.dumps(esri_geom)},
                    timeout=60,
                )
                resp.raise_for_status()
                data = resp.json()

                if "error" in data:
                    message = data["error"].get("message", "Unknown error")
                    raise RuntimeError(f"USGS 3DEP API error: {message}")

                feats = data.get("features", [])
                print(f"  Retrieved {len(feats)} features (offset {result_offset})")

                for ftr in feats:
                    attrs = ftr.get("attributes", {})
                    if attrs.get("sourcedem_link"):
                        items.append(attrs)

                break  # Success, exit retry loop

            except requests.exceptions.RequestException as e:
                if attempt < _MAX_RETRIES - 1:
                    time.sleep(_RETRY_DELAY * (attempt + 1))
                    continue
                raise RuntimeError(
                    f"Failed to query USGS 3DEP API after {_MAX_RETRIES} attempts: {e}"
                ) from e

        if len(feats) < _PAGE_SIZE:
            break

        result_offset += _PAGE_SIZE
        time.sleep(0.2)

    print(f"Found {len(items)} OPR workunit(s)")
    return items


def _get_tile_urls_from_workunit(
    workunit: Dict, file_extension: str = "tif"
) -> List[str]:
    """
    Get list of tile URLs from a workunit.

    Args:
        workunit: Workunit metadata dictionary.
        file_extension: File extension to filter for ('tif' or 'laz').

    Returns:
        List of tile download URLs.
    """
    # LAZ files use lpc_link (rockyweb server), TIF files use sourcedem_link (S3)
    if file_extension == "laz":
        base_url = workunit.get("lpc_link", "")
        if not base_url:
            return []
        # lpc_link is a direct URL, append the file listing path
        listing_url = f"{base_url}/0_file_download_links.txt"
    else:
        url = workunit.get("sourcedem_link", "")
        if "prefix=" not in url:
            return []
        prefix = url.split("prefix=")[1]
        listing_url = f"http://prd-tnm.s3.amazonaws.com/{prefix}/0_file_download_links.txt"

    try:
        response = requests.get(listing_url, timeout=30)
        response.raise_for_status()

        lines = response.text.strip().split("\n")
        suffix = f".{file_extension}"
        urls = [line.strip() for line in lines if line.strip().endswith(suffix)]
        return urls

    except requests.exceptions.RequestException as e:
        print(f"  Warning: Could not fetch tile listing: {e}")
        return []
