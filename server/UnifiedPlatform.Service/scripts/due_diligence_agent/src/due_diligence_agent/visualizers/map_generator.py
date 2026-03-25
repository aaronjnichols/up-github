"""
Vicinity Map Exhibit Generator.

Generates professional 8.5x11" PDF vicinity map exhibits with aerial imagery,
vicinity inset map, scale bar, north arrow, and title block.
"""

import os
from typing import Optional, Dict, Any

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
import matplotlib.patheffects as path_effects
from matplotlib.patches import Rectangle
from mpl_toolkits.axes_grid1.inset_locator import inset_axes
import numpy as np

from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT, MAP_WIDTH, MAP_HEIGHT,
    _get_engineering_scale, _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block
)
from ..utils.viewer_styles import AOI_BOUNDARY_COLOR, AOI_BOUNDARY_WIDTH
_SQM_TO_ACRES = 0.000247105


def generate_vicinity_map(
    aoi_path: str,
    output_path: str,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional vicinity map exhibit.

    Args:
        aoi_path: Path to AOI file.
        output_path: Output PDF path.
        metadata: Dict with keys 'project_name', 'project_no', 'company_name', 'drawn_by'.
        logo_path: Optional path to company logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    metadata.setdefault("exhibit_name", "EXHIBIT - VICINITY MAP")
        
    # 1. Load Data
    gdf = gpd.read_file(aoi_path)
    
    # Reproject to Web Mercator for Contextily
    if gdf.crs.to_epsg() != 3857:
        gdf = gdf.to_crs(epsg=3857)

    area_gdf = gdf.to_crs(epsg=5070)
    aoi_acres = float(area_gdf.geometry.area.sum() * _SQM_TO_ACRES)
    centroid = gdf.geometry.union_all().centroid
        
    # 2. Setup Figure
    fig = plt.figure(figsize=(PAGE_WIDTH, PAGE_HEIGHT))
    
    # Define Main Map Axes
    # Left, Bottom, Width, Height (in normalized figure coordinates 0-1)
    # Extend map to the outer margin frame
    ax_left = MARGIN / PAGE_WIDTH
    ax_bottom = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax_width = (PAGE_WIDTH - 2*MARGIN) / PAGE_WIDTH
    ax_height = (PAGE_HEIGHT - 2*MARGIN - TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    
    # Create axes that fill the specified area exactly
    ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])
    
    # 3. Main Map Content
    # Calculate scale based on fitting AOI into map frame with buffer
    # Consider both width and height to ensure full AOI visibility

    # Get AOI bounds and center
    bounds = gdf.total_bounds  # minx, miny, maxx, maxy
    x_span_3857 = bounds[2] - bounds[0]
    y_span_3857 = bounds[3] - bounds[1]
    center_x = (bounds[0] + bounds[2]) / 2
    center_y = (bounds[1] + bounds[3]) / 2

    # Calculate scale distortion at the centroid latitude
    # Mercator scale factor k = 1 / cos(lat)
    # Map units (meters) = Real units (meters) * k
    # Therefore: Real units = Map units / k

    # Convert centroid Y (Web Mercator) to Latitude (radians)
    R = 6378137
    lat_rad = 2 * np.arctan(np.exp(center_y / R)) - np.pi/2
    scale_factor = 1 / np.cos(lat_rad) # Map units are larger than real units by this factor

    # Map frame dimensions in inches
    map_width_in = PAGE_WIDTH - 2 * MARGIN
    map_height_in = PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT

    # Calculate AOI dimensions in REAL feet
    # x_span_3857/y_span_3857 are in "Mercator Meters"
    real_width_m = x_span_3857 / scale_factor
    real_width_ft = real_width_m * 3.28084
    real_height_m = y_span_3857 / scale_factor
    real_height_ft = real_height_m * 3.28084

    # Vicinity map dimensions (must match values used later for inset)
    vic_w_in = 3.0
    vic_h_in = 3.0
    # Vicinity map occupies upper-right corner in axes fraction
    vic_left_frac = 1.0 - (vic_w_in / map_width_in)   # ~0.6
    vic_bottom_frac = 1.0 - (vic_h_in / map_height_in)  # ~0.625
    vic_padding = 0.02  # 2% padding for clear separation

    # Calculate raw scale needed to fit width (feet per inch)
    buffer_factor = 1.5  # 25% buffer on each side
    target_view_width_ft = real_width_ft * buffer_factor
    raw_scale_for_width = target_view_width_ft / map_width_in

    # Calculate raw scale needed to fit height (feet per inch)
    target_view_height_ft = real_height_ft * buffer_factor
    raw_scale_for_height = target_view_height_ft / map_height_in

    # Use the larger scale (more zoomed out) to ensure both dimensions fit
    raw_scale = max(raw_scale_for_width, raw_scale_for_height)

    # Use target scale if provided, otherwise round up to engineering scale
    if target_scale is not None:
        eng_scale = target_scale
    else:
        eng_scale = _get_engineering_scale(raw_scale)

    # Calculate view dimensions and check for vicinity map overlap
    # We may need to iterate if the AOI overlaps with the vicinity map
    abs_ax_width = PAGE_WIDTH - 2*MARGIN
    abs_ax_height = PAGE_HEIGHT - 2*MARGIN - TITLE_BLOCK_HEIGHT
    aspect_ratio_frame = abs_ax_width / abs_ax_height

    # Default vertical positioning: AOI center at 35% from bottom
    default_center_y_frac = 0.35

    # Calculate initial extent and check for overlap
    for _ in range(5):  # Iterate until AOI fits without overlap (typically 1-2 iterations)
        view_width_real_ft = eng_scale * map_width_in
        view_width_real_m = view_width_real_ft / 3.28084
        view_width_map_m = view_width_real_m * scale_factor
        view_height_map_m = view_width_map_m / aspect_ratio_frame

        # X limits (centered horizontally)
        new_min_x = center_x - (view_width_map_m / 2)
        new_max_x = center_x + (view_width_map_m / 2)

        # Y limits with default centering
        new_min_y = center_y - (view_height_map_m * default_center_y_frac)
        new_max_y = new_min_y + view_height_map_m

        # Calculate AOI bounds in axes fraction coordinates
        aoi_right_frac = (bounds[2] - new_min_x) / (new_max_x - new_min_x)
        aoi_top_frac = (bounds[3] - new_min_y) / (new_max_y - new_min_y)
        aoi_bottom_frac = (bounds[1] - new_min_y) / (new_max_y - new_min_y)

        # Check for overlap with vicinity map
        x_overlap = aoi_right_frac > (vic_left_frac - vic_padding)
        y_overlap = aoi_top_frac > (vic_bottom_frac - vic_padding)

        if not (x_overlap and y_overlap):
            # No overlap, we're good
            break

        # Overlap detected - AOI needs to fit below the vicinity map
        # Calculate the available vertical space (as fraction of view height)
        # AOI must fit between bottom buffer and vicinity map bottom
        available_height_frac = (vic_bottom_frac - vic_padding) - vic_padding  # padding on both sides

        # Calculate what scale would be needed to fit AOI height in available space
        # AOI needs: real_height_ft * buffer_factor in available_height_frac of map_height_in
        effective_map_height_in = map_height_in * available_height_frac
        raw_scale_for_constrained_height = (real_height_ft * buffer_factor) / effective_map_height_in

        # Also check if width constraint is tighter (AOI could extend into vicinity map X range)
        # If AOI is in right portion, it may need to fit in less horizontal space too
        # But typically the height constraint is the limiting factor

        new_raw_scale = max(raw_scale, raw_scale_for_constrained_height)
        new_eng_scale = _get_engineering_scale(new_raw_scale)

        if new_eng_scale == eng_scale:
            # Same scale, just shift the view down to clear the vicinity map
            target_aoi_top_frac = vic_bottom_frac - vic_padding
            shift_frac = aoi_top_frac - target_aoi_top_frac
            shift_map_m = shift_frac * view_height_map_m
            new_min_y += shift_map_m
            new_max_y += shift_map_m

            # Verify AOI bottom is still in view (with padding)
            new_aoi_bottom_frac = (bounds[1] - new_min_y) / (new_max_y - new_min_y)
            if new_aoi_bottom_frac < vic_padding:
                # Bottom would be cut off, need to zoom out more
                eng_scale = _get_engineering_scale(eng_scale * 1.1)  # Bump up scale
                continue
            break
        else:
            # Need a larger scale, recalculate with new scale
            eng_scale = new_eng_scale
            # Loop will recalculate extents with new scale

    metadata['scale_text'] = f"1\" = {eng_scale}'"

    ax.set_xlim(new_min_x, new_max_x)
    ax.set_ylim(new_min_y, new_max_y)
    
    # Plot AOI
    gdf.plot(ax=ax, facecolor='none', edgecolor=AOI_BOUNDARY_COLOR, linewidth=AOI_BOUNDARY_WIDTH, zorder=10)
    
    # Add Basemap (Aerial) - High Res
    _add_basemap(ax, gdf.crs, source=ctx.providers.Esri.WorldImagery)

    # Label AOI acreage at centroid
    ax.text(
        centroid.x,
        centroid.y,
        f"{aoi_acres:,.1f} ACRES",
        color="black",
        fontsize=9,
        weight="bold",
        ha="center",
        va="center",
        zorder=20,
        path_effects=[
            path_effects.Stroke(linewidth=3, foreground="white"),
            path_effects.Normal()
        ]
    )
    
    # Add Scale Bar (Bottom Left) - Engineering style
    _add_scale_bar(ax, eng_scale, scale_factor)
    
    # Add North Arrow (Above Scale Bar)
    _add_north_arrow(ax)
    
    # Remove axes ticks/labels
    ax.set_xticks([])
    ax.set_yticks([])
    
    # 4. Vicinity Map (Inset) - Top Right, inside map frame
    # Convert width/height in inches to normalized (vic_w_in, vic_h_in defined above)
    vic_w_norm = vic_w_in / (PAGE_WIDTH - 2*MARGIN) # Fraction of parent axes
    vic_h_norm = vic_h_in / (PAGE_HEIGHT - 2*MARGIN - TITLE_BLOCK_HEIGHT)
    
    ins_ax = inset_axes(
        ax, 
        width=f"{vic_w_norm*100}%", 
        height=f"{vic_h_norm*100}%", 
        loc="upper right", 
        borderpad=0
    )
    
    # Plot AOI centroid
    ins_ax.scatter([centroid.x], [centroid.y], c='red', marker='*', s=150, zorder=10, edgecolors='black', linewidth=0.5)
    
    # Vicinity Extent (Zoomed out ~2-3 miles)
    vic_buffer = 4000 # meters
    ins_ax.set_xlim(centroid.x - vic_buffer, centroid.x + vic_buffer)
    ins_ax.set_ylim(centroid.y - vic_buffer, centroid.y + vic_buffer)
    
    # Add Basemap (Streets)
    _add_basemap(ins_ax, gdf.crs, source=ctx.providers.Esri.WorldStreetMap)
    
    # Formatting Vicinity Map
    ins_ax.set_xticks([])
    ins_ax.set_yticks([])
    
    # White background for "VICINITY MAP" text
    ins_ax.text(
        0.5, 0.95, "VICINITY MAP", 
        transform=ins_ax.transAxes, 
        ha='center', va='top', 
        fontsize=8, weight='bold',
        bbox=dict(facecolor='white', alpha=0.7, edgecolor='none', pad=1)
    )
    
    # Black border
    for spine in ins_ax.spines.values():
        spine.set_edgecolor('black')
        spine.set_linewidth(2)

    # 5. Legend - Flush with Top Left corner of main map
    # Create a small white box for the legend
    legend_w = 0.15
    legend_h = 0.10
    
    # Draw Legend Box (Rectangle) - flush with top-left corner
    # Coords are axis-fraction (0,1)
    rect = Rectangle(
        (0.0, 1.0 - legend_h), legend_w, legend_h, 
        transform=ax.transAxes, 
        facecolor='white', edgecolor='black', alpha=0.9, linewidth=1, zorder=15
    )
    ax.add_patch(rect)
    
    ax.text(
        0.01, 1.0 - 0.02, "LEGEND", 
        transform=ax.transAxes, 
        fontsize=8, weight='bold', zorder=20, va='top'
    )
    
    # Symbol (Red Box)
    sym_rect = Rectangle(
        (0.01, 1.0 - legend_h + 0.015), 0.04, 0.025,
        transform=ax.transAxes,
        facecolor='none', edgecolor='red', linewidth=2, zorder=20
    )
    ax.add_patch(sym_rect)
    
    ax.text(
        0.06, 1.0 - legend_h + 0.028, "SITE", 
        transform=ax.transAxes, 
        fontsize=8, zorder=20, va='center'
    )
    
    # 6. Title Block Rendering
    _setup_title_block(fig, metadata, logo_path)
    
    # Save
    out_dir = os.path.dirname(output_path)
    if out_dir and not os.path.exists(out_dir):
        os.makedirs(out_dir)
        
    plt.savefig(output_path, dpi=300)
    plt.close()
    
    return output_path
