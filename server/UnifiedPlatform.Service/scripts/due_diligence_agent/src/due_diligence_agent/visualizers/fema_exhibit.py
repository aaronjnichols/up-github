"""
FEMA NFHL Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing the site boundary
over FEMA NFHL official flood map imagery.
"""

import io
import os
from typing import Optional, Dict, Any, Tuple

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
import numpy as np
import requests
from PIL import Image

from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent
)
from ._registry import register_exhibit
from ..utils.viewer_styles import AOI_BOUNDARY_COLOR, AOI_BOUNDARY_WIDTH

# =============================================================================
# FEMA ArcGIS REST Configuration
# =============================================================================
FEMA_EXPORT_URL = "https://hazards.fema.gov/arcgis/rest/services/public/NFHL/MapServer/export"


def _fetch_fema_map_image(
    bbox: Tuple[float, float, float, float],
    width: int = 2048,
    height: int = 2048
) -> Optional[np.ndarray]:
    """
    Fetch FEMA NFHL map image using ArcGIS REST export endpoint.

    Args:
        bbox: Bounding box in EPSG:3857 (minx, miny, maxx, maxy)
        width: Image width in pixels
        height: Image height in pixels

    Returns:
        Image as numpy array (RGBA) or None if failed.
    """
    bbox_str = f"{bbox[0]},{bbox[1]},{bbox[2]},{bbox[3]}"

    params = {
        "bbox": bbox_str,
        "bboxSR": 3857,
        "imageSR": 3857,
        "size": f"{width},{height}",
        "format": "png32",
        "transparent": "true",
        "f": "image",
    }

    try:
        response = requests.get(FEMA_EXPORT_URL, params=params, timeout=60)
        response.raise_for_status()

        # Check if response is actually an image
        content_type = response.headers.get("Content-Type", "")
        if "image" not in content_type:
            print(f"Warning: FEMA export returned non-image content: {content_type}")
            return None

        img = Image.open(io.BytesIO(response.content))
        return np.array(img)

    except requests.exceptions.Timeout:
        print("Warning: FEMA export request timed out")
        return None
    except requests.exceptions.RequestException as e:
        print(f"Warning: Could not fetch FEMA map image: {e}")
        return None
    except Exception as e:
        print(f"Warning: Error processing FEMA map image: {e}")
        return None


@register_exhibit(
    id="FEMA_NFHL_MAP",
    name="FEMA National Flood Hazard Layers",
    description="Site boundary over FEMA NFHL map imagery",
    default_enabled=True,
    requires_datasets=[],
    options=[],
    result_key="fema_exhibit"
)
def generate_fema_exhibit(
    aoi_path: str,
    output_path: str,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional FEMA flood map exhibit PDF.

    Shows the site boundary over official FEMA NFHL imagery.

    Args:
        aoi_path: Path to AOI file.
        output_path: Output PDF path.
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT - FEMA NFHL MAP")

    # 1. Load AOI
    print("  Loading AOI...")
    aoi_gdf = gpd.read_file(aoi_path)

    # Reproject to Web Mercator
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)

    # 2. Setup Figure
    fig = plt.figure(figsize=(PAGE_WIDTH, PAGE_HEIGHT))

    ax_left = MARGIN / PAGE_WIDTH
    ax_bottom = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax_width = (PAGE_WIDTH - 2 * MARGIN) / PAGE_WIDTH
    ax_height = (PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT

    ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])

    # 3. Calculate extent and scale
    minx, miny, maxx, maxy, eng_scale, scale_factor = _calculate_map_extent(
        aoi_gdf, target_scale=target_scale
    )
    metadata['scale_text'] = f"1\" = {eng_scale}'"

    ax.set_xlim(minx, maxx)
    ax.set_ylim(miny, maxy)

    # 4. Add aerial basemap first
    print("  Adding aerial basemap...")
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery)

    # 5. Overlay FEMA NFHL imagery on top (with transparency)
    print("  Fetching FEMA NFHL imagery...")
    fema_img = _fetch_fema_map_image((minx, miny, maxx, maxy))

    if fema_img is not None:
        print("  Overlaying FEMA NFHL flood zones...")
        ax.imshow(
            fema_img,
            extent=[minx, maxx, miny, maxy],
            origin='upper',
            zorder=2,
            alpha=0.7
        )
    else:
        print("  Warning: FEMA NFHL imagery unavailable")

    # 5. Plot AOI/Site boundary
    aoi_gdf.plot(ax=ax, facecolor='none', edgecolor=AOI_BOUNDARY_COLOR, linewidth=AOI_BOUNDARY_WIDTH, zorder=10)

    # 6. Add scale bar and north arrow
    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    # 7. Remove axis ticks
    ax.set_xticks([])
    ax.set_yticks([])

    # 8. Title block
    _setup_title_block(fig, metadata, logo_path)

    # 9. Save
    print(f"  Saving exhibit to {output_path}...")
    out_dir = os.path.dirname(output_path)
    if out_dir and not os.path.exists(out_dir):
        os.makedirs(out_dir)

    plt.savefig(output_path, dpi=300)
    plt.close()

    return output_path
