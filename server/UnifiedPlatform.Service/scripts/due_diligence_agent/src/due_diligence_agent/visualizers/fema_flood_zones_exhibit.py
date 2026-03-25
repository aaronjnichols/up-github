"""
FEMA Flood Zone Summary Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing flood zone polygons
symbolized by zone type with official FEMA NFHL colors.
"""

import os
from typing import Optional, Dict, Any, List

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Patch
import numpy as np

from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent
)
from ._registry import register_exhibit
from ..utils.viewer_styles import (
    AOI_BOUNDARY_COLOR,
    AOI_BOUNDARY_WIDTH,
    FEMA_FLOODWAY_COLOR,
    FEMA_FLOODWAY_HATCH,
    FEMA_FLOOD_ZONE_COLORS,
    FEMA_FLOOD_ZONE_DISPLAY_ORDER,
    FEMA_ZONE_SHORT_LABELS,
)


def _get_zone_key(zone_code: str, subtype: Optional[str]) -> str:
    """
    Determine the display key for a flood zone based on code and subtype.

    Args:
        zone_code: FLD_ZONE value (e.g., "AE", "X")
        subtype: ZONE_SUBTY value

    Returns:
        Key for color/label lookup
    """
    # Check for floodway first
    if subtype:
        subtype_upper = str(subtype).upper()
        if "FLOODWAY" in subtype_upper:
            return "FLOODWAY"
        # X zone with 0.2% subtype is shaded
        if zone_code == "X" and "0.2" in subtype_upper:
            return "X_SHADED"

    return zone_code


def _draw_flood_legend_box(
    ax,
    items: List[Dict[str, Any]],
    title: str = "LEGEND"
) -> None:
    """
    Draw legend box with support for hatched patterns (floodway).

    Args:
        ax: Matplotlib axes.
        items: List of dicts with keys:
               - color: Hex color string
               - label: Text label
               - value: Optional value string (e.g., "10.5 ac (25%)")
               - style: 'fill', 'outline', 'hatch'
               - hatch: Hatch pattern for 'hatch' style
    """
    num_items = len(items)
    row_height = 0.032
    title_height = 0.035
    legend_h = title_height + (num_items * row_height) + 0.01
    legend_w = 0.34

    # Position upper left
    box_x, box_y = 0.0, 1.0 - legend_h

    # Background box
    rect = Rectangle(
        (box_x, box_y), legend_w, legend_h,
        transform=ax.transAxes,
        facecolor='white', edgecolor='black', alpha=0.9, linewidth=1, zorder=15
    )
    ax.add_patch(rect)

    # Title
    ax.text(
        box_x + 0.01, box_y + legend_h - 0.02,
        title,
        transform=ax.transAxes,
        fontsize=7, weight='bold', zorder=20, va='top'
    )

    # Items
    for i, item in enumerate(items):
        y_pos = box_y + legend_h - title_height - (i * row_height) - (row_height / 2)

        # Color swatch
        style = item.get('style', 'fill')

        if style == 'hatch':
            # Hatched pattern for floodway
            swatch_rect = Rectangle(
                (box_x + 0.01, y_pos - 0.01), 0.025, 0.02,
                transform=ax.transAxes,
                facecolor='none',
                edgecolor=item['color'],
                hatch=item.get('hatch', '///'),
                linewidth=0.5,
                zorder=20
            )
        elif style == 'outline':
            swatch_rect = Rectangle(
                (box_x + 0.01, y_pos - 0.01), 0.025, 0.02,
                transform=ax.transAxes,
                facecolor='none',
                edgecolor=item['color'],
                linewidth=2,
                zorder=20
            )
        else:
            swatch_rect = Rectangle(
                (box_x + 0.01, y_pos - 0.01), 0.025, 0.02,
                transform=ax.transAxes,
                facecolor=item['color'],
                edgecolor='black',
                linewidth=0.5,
                zorder=20
            )
        ax.add_patch(swatch_rect)

        # Label
        ax.text(
            box_x + 0.045, y_pos,
            item['label'],
            transform=ax.transAxes,
            fontsize=6, zorder=20, va='center'
        )

        # Value (right-aligned)
        if item.get('value'):
            ax.text(
                box_x + legend_w - 0.01, y_pos,
                item['value'],
                transform=ax.transAxes,
                fontsize=6, zorder=20, va='center', ha='right'
            )


@register_exhibit(
    id="FEMA_NFHL_SUMMARY_MAP",
    name="FEMA Flood Zone Summary Map",
    description="Flood zone polygons symbolized by type with acreage breakdown",
    default_enabled=True,
    requires_datasets=["FEMA_NFHL"],
    options=[],
    result_key="fema_flood_zones_exhibit"
)
def generate_fema_flood_zones_exhibit(
    aoi_path: str,
    flood_zones_path: str,
    output_path: str,
    zone_breakdown: Optional[List[Dict[str, Any]]] = None,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None
) -> str:
    """
    Generate a professional FEMA flood zones exhibit PDF.

    Shows flood zone polygons colored by zone type with acreage breakdown.

    Args:
        aoi_path: Path to AOI file.
        flood_zones_path: Path to FEMA Flood Hazard Zones shapefile/geopackage.
        output_path: Output PDF path.
        zone_breakdown: List of zone dicts from flood_analyzer with keys:
                       zone_code, subtype, is_floodway, area_acres, area_pct
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}
    if zone_breakdown is None:
        zone_breakdown = []

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT\nFEMA FLOOD ZONE SUMMARY")

    # 1. Load Data
    print("  Loading AOI and flood zones...")
    aoi_gdf = gpd.read_file(aoi_path)
    flood_gdf = gpd.read_file(flood_zones_path)

    # Reproject to Web Mercator
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    if flood_gdf.crs.to_epsg() != 3857:
        flood_gdf = flood_gdf.to_crs(epsg=3857)

    # Find zone and subtype columns (handle case variations)
    zone_col = None
    subtype_col = None
    for col in flood_gdf.columns:
        col_upper = col.upper()
        if col_upper == "FLD_ZONE":
            zone_col = col
        elif col_upper == "ZONE_SUBTY":
            subtype_col = col

    if zone_col is None:
        print("  Warning: FLD_ZONE field not found, using 'Unknown'")
        flood_gdf["_zone_key"] = "Unknown"
    else:
        # Create zone key column for symbolization
        def get_key(row):
            zone = row[zone_col] if zone_col else ""
            subtype = row[subtype_col] if subtype_col and subtype_col in row.index else None
            return _get_zone_key(str(zone) if zone else "", subtype)

        flood_gdf["_zone_key"] = flood_gdf.apply(get_key, axis=1)

    # 2. Setup Figure
    fig = plt.figure(figsize=(PAGE_WIDTH, PAGE_HEIGHT))

    ax_left = MARGIN / PAGE_WIDTH
    ax_bottom = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax_width = (PAGE_WIDTH - 2 * MARGIN) / PAGE_WIDTH
    ax_height = (PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT

    ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])

    # 3. Calculate extent and scale
    minx, miny, maxx, maxy, eng_scale, scale_factor = _calculate_map_extent(aoi_gdf)
    metadata['scale_text'] = f"1\" = {eng_scale}'"

    ax.set_xlim(minx, maxx)
    ax.set_ylim(miny, maxy)

    # 4. Add basemap
    print("  Adding aerial basemap...")
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery)

    # 5. Plot flood zones by type (bottom to top order)
    # Two-pass rendering: outside AOI zones screened back, inside AOI zones pop
    print("  Plotting flood zones...")

    # Clip flood zones to AOI for inside/outside separation
    try:
        flood_in_aoi = gpd.clip(flood_gdf, aoi_gdf)
        # Get zones outside AOI using overlay difference
        flood_outside_aoi = gpd.overlay(flood_gdf, aoi_gdf, how='difference')
    except Exception:
        # Fallback if clipping fails - render all at same alpha
        flood_in_aoi = flood_gdf
        flood_outside_aoi = gpd.GeoDataFrame(geometry=[], crs=flood_gdf.crs)

    # Plot order: X (minimal) -> X_SHADED (500yr) -> SFHA zones -> Floodway
    plot_order = ["X", "X_UNSHADED", "D", "X_SHADED", "A", "AE", "AH", "AO", "AR", "A99", "V", "VE"]

    # First pass: Outside AOI zones (screened back)
    for zone_key in plot_order:
        if "_zone_key" in flood_outside_aoi.columns:
            subset = flood_outside_aoi[flood_outside_aoi["_zone_key"] == zone_key]
            if len(subset) > 0:
                color = FEMA_FLOOD_ZONE_COLORS.get(zone_key, "#CCCCCC")
                subset.plot(
                    ax=ax,
                    facecolor=color,
                    edgecolor='black',
                    linewidth=0.3,
                    alpha=0.15,
                    zorder=5
                )

    # Second pass: Inside AOI zones (full visibility)
    for zone_key in plot_order:
        if "_zone_key" in flood_in_aoi.columns:
            subset = flood_in_aoi[flood_in_aoi["_zone_key"] == zone_key]
            if len(subset) > 0:
                color = FEMA_FLOOD_ZONE_COLORS.get(zone_key, "#CCCCCC")
                subset.plot(
                    ax=ax,
                    facecolor=color,
                    edgecolor='black',
                    linewidth=0.3,
                    alpha=0.6,
                    zorder=6
                )

    # Plot floodway areas last with hatching (two passes)
    if "_zone_key" in flood_outside_aoi.columns:
        floodway_outside = flood_outside_aoi[flood_outside_aoi["_zone_key"] == "FLOODWAY"]
        if len(floodway_outside) > 0:
            floodway_outside.plot(
                ax=ax,
                facecolor='none',
                edgecolor=FEMA_FLOODWAY_COLOR,
                hatch=FEMA_FLOODWAY_HATCH,
                linewidth=0.5,
                alpha=0.15,
                zorder=6
            )

    if "_zone_key" in flood_in_aoi.columns:
        floodway_inside = flood_in_aoi[flood_in_aoi["_zone_key"] == "FLOODWAY"]
        if len(floodway_inside) > 0:
            floodway_inside.plot(
                ax=ax,
                facecolor='none',
                edgecolor=FEMA_FLOODWAY_COLOR,
                hatch=FEMA_FLOODWAY_HATCH,
                linewidth=0.5,
                alpha=0.9,
                zorder=7
            )

    # 6. Plot AOI boundary
    aoi_gdf.plot(ax=ax, facecolor='none', edgecolor=AOI_BOUNDARY_COLOR, linewidth=AOI_BOUNDARY_WIDTH, zorder=10)

    # 7. Add scale bar and north arrow
    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    # 8. Build legend items
    legend_items = [
        {
            'color': AOI_BOUNDARY_COLOR,
            'label': 'SITE BOUNDARY',
            'value': None,
            'style': 'outline'
        }
    ]

    # Build summary dict from zone_breakdown for quick lookup
    zone_summary = {}
    for zb in zone_breakdown:
        key = _get_zone_key(zb.get("zone_code", ""), zb.get("subtype"))
        if key not in zone_summary:
            zone_summary[key] = {"acres": 0.0, "pct": 0.0}
        zone_summary[key]["acres"] += zb.get("area_acres", 0)
        zone_summary[key]["pct"] += zb.get("area_pct", 0)

    # Only show zones that actually intersect the AOI (have acreage > 0)
    for zone_key in FEMA_FLOOD_ZONE_DISPLAY_ORDER:
        in_summary = zone_key in zone_summary and zone_summary[zone_key]["acres"] > 0

        if in_summary:
            info = zone_summary[zone_key]
            value_str = f'{info["acres"]:.1f} ac ({info["pct"]:.1f}%)'

            if zone_key == "FLOODWAY":
                legend_items.append({
                    'color': FEMA_FLOODWAY_COLOR,
                    'label': FEMA_ZONE_SHORT_LABELS.get(zone_key, zone_key),
                    'value': value_str,
                    'style': 'hatch',
                    'hatch': FEMA_FLOODWAY_HATCH
                })
            else:
                legend_items.append({
                    'color': FEMA_FLOOD_ZONE_COLORS.get(zone_key, "#CCCCCC"),
                    'label': FEMA_ZONE_SHORT_LABELS.get(zone_key, f"ZONE {zone_key}"),
                    'value': value_str,
                    'style': 'fill'
                })

    # 9. Draw legend
    _draw_flood_legend_box(ax, legend_items, title="LEGEND")

    # 10. Remove axis ticks
    ax.set_xticks([])
    ax.set_yticks([])

    # 11. Title block
    _setup_title_block(fig, metadata, logo_path)

    # 12. Save
    print(f"  Saving exhibit to {output_path}...")
    out_dir = os.path.dirname(output_path)
    if out_dir and not os.path.exists(out_dir):
        os.makedirs(out_dir)

    plt.savefig(output_path, dpi=300)
    plt.close()

    return output_path
