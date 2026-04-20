"""Annual NLCD land-cover exhibit generator."""

import os
from typing import Any, Dict, Optional, Tuple

import contextily as ctx
import matplotlib.pyplot as plt
import numpy as np
import rasterio
from rasterio.transform import array_bounds
from rasterio.warp import Resampling, calculate_default_transform, reproject

from ..utils.geo import validate_aoi
from ..utils.nlcd import NLCD_NODATA, get_nlcd_class_info
from ._exhibit_base import (
    MARGIN,
    PAGE_HEIGHT,
    PAGE_WIDTH,
    TITLE_BLOCK_HEIGHT,
    _add_basemap,
    _add_north_arrow,
    _add_scale_bar,
    _calculate_map_extent,
    _draw_legend_box,
    _setup_title_block,
)
from ._registry import register_exhibit

_TARGET_CRS = "EPSG:3857"


def _build_rgb_image(array: np.ndarray, nodata_value: int) -> np.ndarray:
    """Convert an NLCD raster array to an RGBA image using the class lookup colors."""
    image = np.zeros((array.shape[0], array.shape[1], 4), dtype=np.float32)
    unique_codes = sorted(int(code) for code in np.unique(array) if int(code) != nodata_value)

    for code in unique_codes:
        info = get_nlcd_class_info(code)
        color = info["color"].lstrip("#")
        rgb = tuple(int(color[index:index + 2], 16) / 255.0 for index in (0, 2, 4))
        mask = array == code
        image[mask, 0] = rgb[0]
        image[mask, 1] = rgb[1]
        image[mask, 2] = rgb[2]
        image[mask, 3] = 0.8

    return image


def _load_and_reproject_nlcd(
    nlcd_path: str,
    target_crs: str = _TARGET_CRS,
) -> Tuple[np.ndarray, Tuple[float, float, float, float]]:
    """Load the NLCD raster and reproject it to Web Mercator for display."""
    with rasterio.open(nlcd_path) as dataset:
        nodata_value = dataset.nodata if dataset.nodata is not None else NLCD_NODATA
        if str(dataset.crs) == target_crs:
            raster_array = dataset.read(1)
            raster_extent = array_bounds(dataset.height, dataset.width, dataset.transform)
            return _build_rgb_image(raster_array, nodata_value), raster_extent

        transform, width, height = calculate_default_transform(
            dataset.crs,
            target_crs,
            dataset.width,
            dataset.height,
            *dataset.bounds,
        )
        raster_array = np.full((height, width), nodata_value, dtype=np.uint8)
        reproject(
            source=rasterio.band(dataset, 1),
            destination=raster_array,
            src_transform=dataset.transform,
            src_crs=dataset.crs,
            dst_transform=transform,
            dst_crs=target_crs,
            src_nodata=nodata_value,
            dst_nodata=nodata_value,
            resampling=Resampling.nearest,
        )
        raster_extent = array_bounds(height, width, transform)
        return _build_rgb_image(raster_array, nodata_value), raster_extent


def _get_imshow_extent(bounds: Tuple[float, float, float, float]) -> Tuple[float, float, float, float]:
    """Convert raster bounds from (minx, miny, maxx, maxy) to imshow extent order."""
    return bounds[0], bounds[2], bounds[1], bounds[3]


@register_exhibit(
    id="NLCD_LAND_COVER_MAP",
    name="Annual NLCD Land Cover Map",
    description="Annual NLCD land-cover raster symbolized with the standard NLCD palette",
    default_enabled=False,
    requires_datasets=["NLCD_LAND_COVER"],
    options=[],
    result_key="nlcd_exhibit",
)
def generate_nlcd_exhibit(
    aoi_path: str,
    nlcd_path: str,
    output_path: str,
    nlcd_summary: Optional[Dict[str, Any]] = None,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None,
) -> str:
    """
    Generate a professional Annual NLCD land-cover exhibit PDF.

    Args:
        aoi_path: Path to AOI file.
        nlcd_path: Path to clipped NLCD GeoTIFF.
        output_path: Output PDF path.
        nlcd_summary: Optional analyzer summary for legend acreage values.
        metadata: Optional exhibit title block metadata.
        logo_path: Optional path to logo image file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    metadata = metadata or {}
    metadata.setdefault("exhibit_name", "EXHIBIT - NLCD LAND COVER MAP")
    nlcd_summary = nlcd_summary or {}

    aoi_gdf = validate_aoi(aoi_path)
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    raster_rgb, raster_extent = _load_and_reproject_nlcd(nlcd_path)

    fig = plt.figure(figsize=(PAGE_WIDTH, PAGE_HEIGHT))
    ax_left = MARGIN / PAGE_WIDTH
    ax_bottom = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax_width = (PAGE_WIDTH - 2 * MARGIN) / PAGE_WIDTH
    ax_height = (PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])

    minx, miny, maxx, maxy, eng_scale, scale_factor = _calculate_map_extent(
        aoi_gdf,
        target_scale=target_scale,
    )
    metadata["scale_text"] = f"1\" = {eng_scale}'"
    ax.set_xlim(minx, maxx)
    ax.set_ylim(miny, maxy)

    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery, alpha=0.65)
    ax.imshow(
        raster_rgb,
        extent=_get_imshow_extent(raster_extent),
        origin="upper",
        interpolation="nearest",
        zorder=5,
    )
    aoi_gdf.plot(ax=ax, facecolor="none", edgecolor="#FF0000", linewidth=2.5, zorder=10)

    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    legend_items = [
        {
            "color": "#FF0000",
            "label": "SITE BOUNDARY",
            "value": None,
            "style": "outline",
        }
    ]
    for class_info in nlcd_summary.get("classes", []):
        info = get_nlcd_class_info(int(class_info["code"]))
        legend_items.append(
            {
                "color": info["color"],
                "label": info["label"].upper(),
                "value": f'{class_info["acres"]:.1f} ac ({class_info["pct"]:.1f}%)',
                "style": "fill",
            }
        )

    _draw_legend_box(ax, legend_items, title="LEGEND")
    ax.set_xticks([])
    ax.set_yticks([])
    _setup_title_block(fig, metadata, logo_path)

    output_dir = os.path.dirname(output_path)
    if output_dir and not os.path.exists(output_dir):
        os.makedirs(output_dir)

    plt.savefig(output_path, dpi=300)
    plt.close()
    return output_path
