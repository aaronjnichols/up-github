"""Tile metadata readers for USGS DEM tiles."""

import struct
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from typing import Any, Callable, Dict, List, Optional

import rasterio
import requests
from pyproj import CRS
from tqdm import tqdm

from .constants import (
    _LAZ_HEADER_BYTES,
    _METADATA_MAX_WORKERS,
    _METADATA_RETRIES,
    _METADATA_RETRY_DELAY,
)


def _normalize_crs(crs: Optional[rasterio.crs.CRS]) -> Optional[CRS]:
    """
    Normalize CRS for intersection logic.

    If CRS is compound (horizontal + vertical), return the horizontal CRS.
    """
    if crs is None:
        return None

    try:
        pycrs = CRS.from_wkt(crs.to_wkt())
        if pycrs.is_compound and pycrs.sub_crs_list:
            return pycrs.sub_crs_list[0]
        return pycrs
    except Exception:
        # Fall back to raw CRS if parsing fails
        try:
            return CRS.from_string(crs.to_string())
        except Exception:
            return None


def _read_raster_tile_info(url: str) -> Optional[Dict[str, Any]]:
    """
    Read raster tile metadata (bounds + CRS) via GDAL /vsicurl/.

    Args:
        url: Tile download URL.

    Returns:
        Dict with url, bounds, crs (string), tile_size, or None on failure.
    """
    vsi_url = f"/vsicurl/{url}"
    filename = url.split("/")[-1]

    last_error = None
    for attempt in range(_METADATA_RETRIES):
        try:
            with rasterio.Env(
                GDAL_DISABLE_READDIR_ON_OPEN="YES",
                CPL_VSIL_CURL_ALLOWED_EXTENSIONS="TIF,TIFF,tif,tiff",
            ):
                with rasterio.open(vsi_url) as src:
                    pycrs = _normalize_crs(src.crs)
                    if pycrs is None:
                        raise ValueError("Missing CRS")

                    bounds = (
                        float(src.bounds.left),
                        float(src.bounds.bottom),
                        float(src.bounds.right),
                        float(src.bounds.top),
                    )

                    tile_size = float(src.bounds.right - src.bounds.left)

                    return {
                        "url": url,
                        "crs": pycrs.to_string(),
                        "bounds": bounds,
                        "tile_size": tile_size,
                    }
        except Exception as exc:  # pylint: disable=broad-except
            last_error = exc
            if attempt < _METADATA_RETRIES - 1:
                time.sleep(_METADATA_RETRY_DELAY * (attempt + 1))
                continue

    print(f"  Warning: Could not read metadata for {filename}: {last_error}")
    return None


def _read_laz_tile_info(url: str) -> Optional[Dict[str, Any]]:
    """
    Read LAZ/LAS header bounds via HTTP range request.

    Args:
        url: Tile download URL.

    Returns:
        Dict with url and bounds, or None on failure.
    """
    filename = url.split("/")[-1]

    last_error = None
    for attempt in range(_METADATA_RETRIES):
        try:
            headers = {"Range": f"bytes=0-{_LAZ_HEADER_BYTES - 1}"}
            resp = requests.get(url, headers=headers, stream=True, timeout=30)
            resp.raise_for_status()
            data = resp.raw.read(_LAZ_HEADER_BYTES)
            resp.close()

            if len(data) < 227 or data[:4] != b"LASF":
                raise ValueError("Invalid LAS/LAZ header")

            max_x = struct.unpack_from("<d", data, 179)[0]
            min_x = struct.unpack_from("<d", data, 187)[0]
            max_y = struct.unpack_from("<d", data, 195)[0]
            min_y = struct.unpack_from("<d", data, 203)[0]

            bounds = (min_x, min_y, max_x, max_y)

            return {"url": url, "bounds": bounds}

        except Exception as exc:  # pylint: disable=broad-except
            last_error = exc
            if attempt < _METADATA_RETRIES - 1:
                time.sleep(_METADATA_RETRY_DELAY * (attempt + 1))
                continue

    print(f"  Warning: Could not read LAZ header for {filename}: {last_error}")
    return None


def _collect_tile_info(
    tile_urls: List[str],
    reader: Callable[[str], Optional[Dict[str, Any]]],
    desc: str,
) -> List[Dict[str, Any]]:
    """
    Collect tile metadata concurrently.

    Args:
        tile_urls: List of tile URLs.
        reader: Function that reads metadata for a tile URL.
        desc: tqdm description label.

    Returns:
        List of metadata dictionaries.
    """
    if not tile_urls:
        return []

    tile_infos: List[Dict[str, Any]] = []
    max_workers = min(_METADATA_MAX_WORKERS, max(len(tile_urls), 1))

    with ThreadPoolExecutor(max_workers=max_workers) as executor:
        futures = {executor.submit(reader, url): url for url in tile_urls}
        for future in tqdm(
            as_completed(futures),
            total=len(futures),
            desc=desc,
            unit="tile",
        ):
            info = future.result()
            if info:
                tile_infos.append(info)

    return tile_infos
