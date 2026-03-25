"""
Topographic Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing topographic contours
from USGS DEM data with minor and index contour styling.
"""

import os
from typing import Optional, Dict, Any, Tuple, List

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
import matplotlib.patheffects as path_effects
import numpy as np
import rasterio
from rasterio.warp import calculate_default_transform, reproject, Resampling

from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent, _draw_legend_box
)
from ._registry import register_exhibit
from ..utils.viewer_styles import (
    AOI_BOUNDARY_COLOR,
    AOI_BOUNDARY_WIDTH,
    CONTOUR_INDEX_COLOR,
    CONTOUR_INDEX_WIDTH,
    CONTOUR_MINOR_COLOR,
    CONTOUR_MINOR_WIDTH,
)


# =============================================================================
# Contour Styling Constants
# =============================================================================
LABEL_FONT_SIZE = 8

# Label path effects for white halo/mask
LABEL_PATH_EFFECTS = [
    path_effects.Stroke(linewidth=3, foreground='white'),
    path_effects.Normal()
]

# Adaptive interval thresholds (elevation relief in feet -> minor interval)
INTERVAL_THRESHOLDS = [
    (10, 1),       # Relief < 10 ft -> 1' minor contours (flat terrain)
    (50, 2),       # Relief < 50 ft -> 2' minor contours
    (200, 5),      # Relief < 200 ft -> 5' minor contours
    (500, 10),     # Relief < 500 ft -> 10' minor contours
    (float('inf'), 20)  # Relief >= 500 ft -> 20' minor contours
]


# =============================================================================
# DEM Loading and Reprojection
# =============================================================================
def _load_and_reproject_dem(
    dem_path: str,
    target_crs: str = "EPSG:3857"
) -> Tuple[np.ndarray, Dict[str, Any]]:
    """
    Load DEM GeoTIFF and reproject to Web Mercator.

    Args:
        dem_path: Path to DEM GeoTIFF file.
        target_crs: Target CRS (default: EPSG:3857).

    Returns:
        Tuple of (elevation_array_in_feet, metadata_dict).
    """
    with rasterio.open(dem_path) as src:
        # Calculate transform for reprojection
        transform, width, height = calculate_default_transform(
            src.crs, target_crs, src.width, src.height, *src.bounds
        )

        # Prepare output array
        dst_array = np.zeros((height, width), dtype=np.float32)

        # Reproject
        reproject(
            source=rasterio.band(src, 1),
            destination=dst_array,
            src_transform=src.transform,
            src_crs=src.crs,
            dst_transform=transform,
            dst_crs=target_crs,
            resampling=Resampling.bilinear
        )

        nodata = src.nodata

    # Mask nodata values
    if nodata is not None:
        dst_array = np.ma.masked_equal(dst_array, nodata)
        # Also mask any very low values that might be nodata
        dst_array = np.ma.masked_less(dst_array, -1000)

    # USGS DEM mosaic is already in feet
    dst_array_ft = dst_array

    # Calculate bounds in target CRS
    bounds = rasterio.transform.array_bounds(height, width, transform)

    # Get valid elevation statistics
    valid_data = dst_array_ft.compressed() if hasattr(dst_array_ft, 'compressed') else dst_array_ft.flatten()
    valid_data = valid_data[~np.isnan(valid_data)]

    metadata = {
        "transform": transform,
        "bounds": bounds,  # (minx, miny, maxx, maxy)
        "width": width,
        "height": height,
        "min_elev_ft": float(np.min(valid_data)) if len(valid_data) > 0 else 0,
        "max_elev_ft": float(np.max(valid_data)) if len(valid_data) > 0 else 0,
        "relief_ft": float(np.max(valid_data) - np.min(valid_data)) if len(valid_data) > 0 else 0
    }

    return dst_array_ft, metadata


# =============================================================================
# Contour Interval Calculation
# =============================================================================
def _calculate_contour_interval(relief_ft: float) -> Tuple[int, int]:
    """
    Determine appropriate contour intervals based on terrain relief.

    Args:
        relief_ft: Total elevation relief in feet.

    Returns:
        Tuple of (minor_interval, index_interval) in feet.
    """
    minor_interval = 20  # Default fallback

    for threshold, interval in INTERVAL_THRESHOLDS:
        if relief_ft < threshold:
            minor_interval = interval
            break

    # Index interval is 5x minor interval
    index_interval = minor_interval * 5

    return minor_interval, index_interval


def _generate_contour_levels(
    min_elev: float,
    max_elev: float,
    minor_interval: int,
    index_interval: int
) -> Tuple[List[float], List[float]]:
    """
    Generate contour level lists for minor and index contours.

    Args:
        min_elev: Minimum elevation in feet.
        max_elev: Maximum elevation in feet.
        minor_interval: Minor contour interval in feet.
        index_interval: Index contour interval in feet.

    Returns:
        Tuple of (minor_levels, index_levels).
    """
    # Round min down and max up to interval boundaries
    start_level = int(np.floor(min_elev / minor_interval) * minor_interval)
    end_level = int(np.ceil(max_elev / minor_interval) * minor_interval)

    all_levels = list(range(start_level, end_level + 1, minor_interval))

    # Separate into minor and index levels
    index_levels = [l for l in all_levels if l % index_interval == 0]
    minor_levels = [l for l in all_levels if l % index_interval != 0]

    return minor_levels, index_levels


def _select_intervals_for_terrain(dem_metadata: Dict[str, Any]) -> Dict[str, Any]:
    """
    Select appropriate contour intervals based on terrain characteristics.

    Args:
        dem_metadata: Dictionary with min_elev_ft, max_elev_ft, relief_ft.

    Returns:
        Dictionary with minor_interval, index_interval, terrain_type, description.
    """
    relief = dem_metadata["relief_ft"]

    # Determine intervals
    minor_interval, index_interval = _calculate_contour_interval(relief)

    # Generate description for reporting
    if relief < 20:
        terrain_type = "Flat terrain"
    elif relief < 100:
        terrain_type = "Gentle terrain"
    elif relief < 500:
        terrain_type = "Moderate terrain"
    else:
        terrain_type = "Mountainous terrain"

    return {
        "minor_interval": minor_interval,
        "index_interval": index_interval,
        "terrain_type": terrain_type,
        "description": f"{minor_interval}' minor / {index_interval}' index"
    }


# =============================================================================
# Contour Label Placement
# =============================================================================
def _add_contour_labels(
    ax,
    contour_set,
    label_path_effects: List
) -> None:
    """
    Add labels to contour lines with white mask/halo effect.

    Args:
        ax: Matplotlib axes.
        contour_set: ContourSet from ax.contour().
        label_path_effects: Path effects for white halo.
    """
    clabels = ax.clabel(
        contour_set,
        inline=True,
        inline_spacing=5,
        fmt=lambda x: f"{int(x)}'",
        fontsize=LABEL_FONT_SIZE,
        colors='black'
    )

    # Apply white halo to each label
    if clabels:
        for label in clabels:
            label.set_path_effects(label_path_effects)
            label.set_fontfamily('Arial')
            label.set_fontweight('bold')


# =============================================================================
# Main Exhibit Generator
# =============================================================================
@register_exhibit(
    id="TOPO_MAP",
    name="Topographic Map",
    description="Topographic contours derived from USGS DEM data",
    default_enabled=True,
    requires_datasets=["USGS_TOPO"],
    options=[
        {
            "name": "MINOR_CONTOUR",
            "type": "int",
            "default": None,
            "description": "Minor contour interval in feet (auto-detect if not specified)"
        },
        {
            "name": "MAJOR_CONTOUR",
            "type": "int",
            "default": None,
            "description": "Index contour interval in feet (auto-detect if not specified)"
        }
    ],
    result_key="contour_exhibit"
)
def generate_contour_exhibit(
    aoi_path: str,
    dem_path: str,
    output_path: str,
    output_png: bool = False,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    minor_interval: Optional[int] = None,
    index_interval: Optional[int] = None,
    add_labels: bool = True,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional contour exhibit PDF (and optionally PNG).

    Args:
        aoi_path: Path to AOI file (shapefile, GeoJSON, etc.).
        dem_path: Path to DEM GeoTIFF (mosaic from USGS service).
        output_path: Output PDF path.
        output_png: If True, also save PNG for visual inspection.
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.
        minor_interval: Override automatic minor contour interval (feet).
        index_interval: Override automatic index contour interval (feet).
        add_labels: If True, add elevation labels to index contours (default: True).
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT - TOPOGRAPHIC MAP")

    # 1. Load AOI
    print("  Loading AOI...")
    aoi_gdf = gpd.read_file(aoi_path)
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)

    # 2. Load and reproject DEM
    print("  Loading DEM...")
    elev_array, dem_meta = _load_and_reproject_dem(dem_path)

    print(f"  Elevation range: {dem_meta['min_elev_ft']:.1f}' - {dem_meta['max_elev_ft']:.1f}' "
          f"(relief: {dem_meta['relief_ft']:.1f}')")

    # 3. Determine contour intervals
    if minor_interval is None or index_interval is None:
        intervals = _select_intervals_for_terrain(dem_meta)
        minor_interval = intervals["minor_interval"]
        index_interval = intervals["index_interval"]
        print(f"  Auto-selected intervals: {intervals['description']} ({intervals['terrain_type']})")
    else:
        print(f"  Using override intervals: {minor_interval}' minor / {index_interval}' index")

    # 4. Generate contour levels
    minor_levels, index_levels = _generate_contour_levels(
        dem_meta["min_elev_ft"],
        dem_meta["max_elev_ft"],
        minor_interval,
        index_interval
    )
    print(f"  Generated {len(minor_levels)} minor levels, {len(index_levels)} index levels")

    # 5. Setup figure
    fig = plt.figure(figsize=(PAGE_WIDTH, PAGE_HEIGHT))

    ax_left = MARGIN / PAGE_WIDTH
    ax_bottom = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    ax_width = (PAGE_WIDTH - 2 * MARGIN) / PAGE_WIDTH
    ax_height = (PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT

    ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])

    # 6. Calculate extent and scale
    minx, miny, maxx, maxy, eng_scale, scale_factor = _calculate_map_extent(
        aoi_gdf, target_scale=target_scale
    )
    metadata['scale_text'] = f"1\" = {eng_scale}'"

    ax.set_xlim(minx, maxx)
    ax.set_ylim(miny, maxy)

    # 7. Add basemap (screened back for contour visibility)
    print("  Adding aerial basemap...")
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery, alpha=0.6)

    # 8. Create coordinate arrays for contour plotting
    bounds = dem_meta["bounds"]
    x_coords = np.linspace(bounds[0], bounds[2], dem_meta["width"])
    y_coords = np.linspace(bounds[3], bounds[1], dem_meta["height"])  # Reversed for proper orientation
    X, Y = np.meshgrid(x_coords, y_coords)

    # 9. Plot minor contours
    print(f"  Plotting minor contours...")
    if minor_levels:
        ax.contour(
            X, Y, elev_array,
            levels=minor_levels,
            colors=CONTOUR_MINOR_COLOR,
            linewidths=CONTOUR_MINOR_WIDTH,
            zorder=5
        )

    # 10. Plot index contours
    print(f"  Plotting index contours...")
    if index_levels:
        index_cs = ax.contour(
            X, Y, elev_array,
            levels=index_levels,
            colors=CONTOUR_INDEX_COLOR,
            linewidths=CONTOUR_INDEX_WIDTH,
            zorder=6
        )

        # 11. Add labels to index contours (if enabled)
        if add_labels and index_cs:
            print("  Adding contour labels...")
            _add_contour_labels(ax, index_cs, LABEL_PATH_EFFECTS)

    # 12. Plot AOI boundary
    aoi_gdf.plot(ax=ax, facecolor='none', edgecolor=AOI_BOUNDARY_COLOR, linewidth=AOI_BOUNDARY_WIDTH, zorder=10)

    # 13. Add scale bar and north arrow
    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    # 14. Build and draw legend
    legend_items = [
        {'color': AOI_BOUNDARY_COLOR, 'label': 'SITE BOUNDARY', 'value': None, 'style': 'outline'},
        {'color': CONTOUR_INDEX_COLOR, 'label': f"INDEX CONTOUR ({index_interval}')",
         'value': None, 'style': 'line', 'linewidth': 1.5},
        {'color': CONTOUR_MINOR_COLOR, 'label': f"MINOR CONTOUR ({minor_interval}')",
         'value': None, 'style': 'line', 'linewidth': 1.0}
    ]
    _draw_legend_box(ax, legend_items, title="LEGEND")

    # 15. Remove axis ticks
    ax.set_xticks([])
    ax.set_yticks([])

    # 17. Title block
    _setup_title_block(fig, metadata, logo_path)

    # 18. Save
    out_dir = os.path.dirname(output_path)
    if out_dir and not os.path.exists(out_dir):
        os.makedirs(out_dir)

    print(f"  Saving PDF to {output_path}...")
    plt.savefig(output_path, dpi=300)

    # 19. Save PNG if requested
    if output_png:
        png_path = output_path.rsplit('.', 1)[0] + '.png'
        plt.savefig(png_path, dpi=150, format='png')
        print(f"  PNG saved to {png_path}")

    plt.close()

    return output_path
