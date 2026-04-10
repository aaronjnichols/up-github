"""Annual NLCD land-cover download service."""

import os
import tempfile
from typing import Any, Dict, Tuple

import rasterio
from rasterio.mask import mask
import requests
from shapely.geometry import mapping

from ..utils.geo import validate_aoi
from ..utils.nlcd import (
    NLCD_COLLECTION_LABEL,
    NLCD_CRS,
    NLCD_DATASET_LABEL,
    NLCD_DEFAULT_YEAR,
    NLCD_NODATA,
    NLCD_UNSUPPORTED_MESSAGE,
    NLCD_WCS_COVERAGE,
    NLCD_WCS_URL,
    build_nlcd_empty_summary,
    build_nlcd_wcs_bbox,
    get_nlcd_time_position,
    is_nlcd_supported_aoi,
    validate_nlcd_year,
)
from ._registry import register_dataset

_TIMEOUT = 180


def _get_source_subset_path(output_dir: str, year: int, cache_source_raster: bool) -> Tuple[str, bool]:
    """Return the raw WCS subset path and whether it should be preserved."""
    if cache_source_raster:
        source_cache_dir = os.path.join(output_dir, "source_cache")
        os.makedirs(source_cache_dir, exist_ok=True)
        return os.path.join(source_cache_dir, f"nlcd_land_cover_{year}_source.tif"), False

    fd, temp_path = tempfile.mkstemp(suffix=".tif", prefix=f"nlcd_land_cover_{year}_", dir=output_dir)
    os.close(fd)
    return temp_path, True


def _download_wcs_subset(aoi_gdf, output_path: str, year: int) -> Dict[str, Any]:
    """Download an Annual NLCD WCS subset covering the AOI bounding box."""
    bbox, width, height = build_nlcd_wcs_bbox(aoi_gdf)
    params = {
        "service": "WCS",
        "version": "1.0.0",
        "request": "GetCoverage",
        "coverage": NLCD_WCS_COVERAGE,
        "crs": NLCD_CRS,
        "responseCRS": NLCD_CRS,
        "bbox": ",".join(str(value) for value in bbox),
        "width": str(width),
        "height": str(height),
        "format": "GeoTIFF",
        "time": get_nlcd_time_position(year),
    }

    response = requests.get(NLCD_WCS_URL, params=params, timeout=_TIMEOUT)
    response.raise_for_status()
    content_type = response.headers.get("Content-Type", "").lower()
    if "xml" in content_type or response.content.startswith(b"<?xml"):
        preview = response.text[:300].strip()
        raise RuntimeError(f"Annual NLCD WCS request failed: {preview}")

    with open(output_path, "wb") as file_handle:
        file_handle.write(response.content)

    return {
        "bbox": bbox,
        "width": width,
        "height": height,
        "request_url": response.url,
    }


def _clip_subset_to_aoi(aoi_gdf, source_path: str, output_path: str, year: int) -> None:
    """Clip a downloaded NLCD subset to the AOI polygon."""
    with rasterio.open(source_path) as source_dataset:
        aoi_projected = aoi_gdf.to_crs(source_dataset.crs)
        shapes = [mapping(geometry) for geometry in aoi_projected.geometry if geometry is not None and not geometry.is_empty]
        clipped_array, clipped_transform = mask(
            source_dataset,
            shapes,
            crop=True,
            nodata=source_dataset.nodata if source_dataset.nodata is not None else NLCD_NODATA,
            filled=True,
        )
        metadata = source_dataset.meta.copy()
        metadata.update(
            {
                "driver": "GTiff",
                "height": clipped_array.shape[1],
                "width": clipped_array.shape[2],
                "transform": clipped_transform,
                "compress": "lzw",
                "nodata": source_dataset.nodata if source_dataset.nodata is not None else NLCD_NODATA,
            }
        )

    with rasterio.open(output_path, "w", **metadata) as destination:
        destination.write(clipped_array)
        destination.update_tags(
            year=str(year),
            dataset=NLCD_DATASET_LABEL,
            collection=NLCD_COLLECTION_LABEL,
        )


@register_dataset(
    id="NLCD_LAND_COVER",
    name="Annual NLCD Land Cover",
    description="Download Annual NLCD CONUS Collection 1.1 land-cover data",
    default_enabled=False,
    options=[
        {
            "name": "YEAR",
            "type": "int",
            "default": NLCD_DEFAULT_YEAR,
            "description": "Annual NLCD year to download (1985-2024)",
        },
        {
            "name": "CACHE_SOURCE_RASTER",
            "type": "bool",
            "default": True,
            "description": "Preserve the raw WCS subset raster used to create the clipped AOI raster",
        },
    ],
    result_keys=["nlcd_data", "nlcd_analysis"],
)
def download_nlcd_land_cover(
    aoi_path: str,
    output_dir: str,
    year: int = NLCD_DEFAULT_YEAR,
    cache_source_raster: bool = True,
) -> Dict[str, Any]:
    """
    Download and clip Annual NLCD CONUS Collection 1.1 land-cover data for an AOI.

    Args:
        aoi_path: Path to the AOI file.
        output_dir: Directory to save NLCD outputs.
        year: Annual NLCD year to request.
        cache_source_raster: Whether to keep the raw WCS subset raster.

    Returns:
        Dict describing the clipped raster and request outcome.
    """
    resolved_year = validate_nlcd_year(int(year))
    aoi_gdf = validate_aoi(aoi_path)
    os.makedirs(output_dir, exist_ok=True)

    if not is_nlcd_supported_aoi(aoi_gdf):
        return {
            "status": "unsupported_coverage",
            "year": resolved_year,
            "dataset": NLCD_DATASET_LABEL,
            "collection_version": "1.1",
            "message": NLCD_UNSUPPORTED_MESSAGE,
            "nlcd_path": None,
            "source_raster_path": None,
            "wcs_bbox": None,
            "wcs_request_url": None,
            "analysis_seed": build_nlcd_empty_summary(
                resolved_year,
                status="unsupported_coverage",
                message=NLCD_UNSUPPORTED_MESSAGE,
            ),
        }

    source_path, delete_after_clip = _get_source_subset_path(output_dir, resolved_year, cache_source_raster)
    clipped_path = os.path.join(output_dir, f"nlcd_land_cover_{resolved_year}.tif")

    try:
        request_info = _download_wcs_subset(aoi_gdf, source_path, resolved_year)
        _clip_subset_to_aoi(aoi_gdf, source_path, clipped_path, resolved_year)
    finally:
        if delete_after_clip and os.path.exists(source_path):
            os.remove(source_path)

    return {
        "status": "ok",
        "year": resolved_year,
        "dataset": NLCD_DATASET_LABEL,
        "collection_version": "1.1",
        "message": None,
        "nlcd_path": clipped_path,
        "source_raster_path": None if delete_after_clip else source_path,
        "wcs_bbox": request_info["bbox"],
        "wcs_dimensions": {
            "width": request_info["width"],
            "height": request_info["height"],
        },
        "wcs_request_url": request_info["request_url"],
    }
