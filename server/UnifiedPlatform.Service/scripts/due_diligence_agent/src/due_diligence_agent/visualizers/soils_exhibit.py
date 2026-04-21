"""
SSURGO Soils Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing soil polygons
colored by Hydrologic Soil Group (HSG).
"""

import os
from typing import Optional, Dict, Any

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt

from ..utils.geo import validate_aoi
from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent, _draw_legend_box
)
from ._registry import register_exhibit

# =============================================================================
# HSG Color Palette
# =============================================================================
HSG_COLORS = {
    "A": "#2ECC71",      # Green - high infiltration
    "B": "#3498DB",      # Blue - moderate
    "C": "#F39C12",      # Orange - slow infiltration
    "D": "#E74C3C",      # Red - very slow/clay
    "A/D": "#27AE60",    # Green variant
    "B/D": "#2980B9",    # Blue variant
    "C/D": "#D68910",    # Orange variant
    "Unknown": "#95A5A6" # Gray
}

# Order for legend display
HSG_ORDER = ["A", "B", "C", "D", "A/D", "B/D", "C/D", "Unknown"]


@register_exhibit(
    id="SOILS_MAP",
    name="Soils Map",
    description="Soil polygons colored by Hydrologic Soil Group (HSG)",
    default_enabled=True,
    requires_datasets=["SSURGO_SOILS"],
    options=[],
    result_key="soils_exhibit"
)
def generate_soils_exhibit(
    aoi_path: str,
    soils_path: str,
    output_path: str,
    hsg_summary: Optional[Dict[str, Dict[str, float]]] = None,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional soils exhibit PDF.

    Args:
        aoi_path: Path to AOI file.
        soils_path: Path to SSURGO soils shapefile/geopackage.
        output_path: Output PDF path.
        hsg_summary: Dict from SSURGO service with HSG breakdowns.
                     Example: {"A": {"acres": 10.5, "pct": 25.0}, ...}
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}
    if hsg_summary is None:
        hsg_summary = {}

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT - SOILS MAP")

    # 1. Load Data
    aoi_gdf = validate_aoi(aoi_path)
    soils_gdf = gpd.read_file(soils_path)

    # Reproject to Web Mercator
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    if soils_gdf.crs.to_epsg() != 3857:
        soils_gdf = soils_gdf.to_crs(epsg=3857)

    # Clean HSG column - handle various possible column names
    hsg_col = None
    for col in ['hsg', 'HSG', 'hydgrpdcd', 'HYDGRPDCD']:
        if col in soils_gdf.columns:
            hsg_col = col
            break

    if hsg_col:
        soils_gdf["hsg_clean"] = soils_gdf[hsg_col].fillna("Unknown").astype(str).str.strip()
        # Handle empty strings
        soils_gdf.loc[soils_gdf["hsg_clean"] == "", "hsg_clean"] = "Unknown"
    else:
        soils_gdf["hsg_clean"] = "Unknown"

    # 2. Setup Figure (no vicinity map - more space for legend)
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

    # 4. Add basemap
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery)

    # 5. Plot soils by HSG
    for hsg_code in HSG_ORDER:
        if hsg_code in HSG_COLORS:
            subset = soils_gdf[soils_gdf["hsg_clean"] == hsg_code]
            if len(subset) > 0:
                subset.plot(
                    ax=ax,
                    facecolor=HSG_COLORS[hsg_code],
                    edgecolor='black',
                    linewidth=0.5,
                    alpha=0.7,
                    zorder=5
                )

    # 6. Plot AOI boundary
    aoi_gdf.plot(ax=ax, facecolor='none', edgecolor='#FF0000', linewidth=2.5, zorder=10)

    # 7. Add scale bar and north arrow
    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    # 8. Build legend items
    legend_items = [
        {
            'color': '#FF0000',
            'label': 'SITE BOUNDARY',
            'value': None,
            'style': 'outline'
        }
    ]

    # Add HSG categories with acreage (only those present in data or summary)
    for hsg_code in HSG_ORDER:
        # Check if HSG is in the data
        has_data = hsg_code in soils_gdf["hsg_clean"].values

        # Check if HSG is in the summary with non-zero acreage
        in_summary = hsg_code in hsg_summary and hsg_summary[hsg_code].get("acres", 0) > 0

        if has_data or in_summary:
            if in_summary:
                info = hsg_summary[hsg_code]
                value_str = f'{info["acres"]:.1f} ac ({info["pct"]:.1f}%)'
            else:
                value_str = None

            legend_items.append({
                'color': HSG_COLORS.get(hsg_code, "#95A5A6"),
                'label': f'HSG {hsg_code}',
                'value': value_str,
                'style': 'fill'
            })

    # 9. Draw legend
    _draw_legend_box(ax, legend_items, title="LEGEND")

    # 10. Remove axis ticks
    ax.set_xticks([])
    ax.set_yticks([])

    # 11. Title block
    _setup_title_block(fig, metadata, logo_path)

    # 12. Save
    out_dir = os.path.dirname(output_path)
    if out_dir and not os.path.exists(out_dir):
        os.makedirs(out_dir)

    plt.savefig(output_path, dpi=300)
    plt.close()

    return output_path
