"""
NWI Wetlands Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing wetland polygons
colored by wetland type (from WETLAND_TYPE field).
"""

import os
from typing import Optional, Dict, Any

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt

from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent, _draw_legend_box
)
from ._registry import register_exhibit

# =============================================================================
# Wetland Type Colors
# =============================================================================
WETLAND_COLORS = {
    "Freshwater Emergent Wetland": "#90EE90",         # Light green
    "Freshwater Forested/Shrub Wetland": "#228B22",   # Forest green
    "Freshwater Pond": "#4169E1",                     # Royal blue
    "Lake": "#1E90FF",                                # Dodger blue
    "Riverine": "#00CED1",                            # Dark turquoise
    "Estuarine and Marine Wetland": "#20B2AA",        # Light sea green
    "Estuarine and Marine Deepwater": "#000080",      # Navy
    "Other": "#808080"                                # Gray
}

# Short labels for legend display
WETLAND_SHORT_LABELS = {
    "Freshwater Emergent Wetland": "EMERGENT",
    "Freshwater Forested/Shrub Wetland": "FORESTED/SHRUB",
    "Freshwater Pond": "POND",
    "Lake": "LAKE",
    "Riverine": "RIVERINE",
    "Estuarine and Marine Wetland": "ESTUARINE",
    "Estuarine and Marine Deepwater": "MARINE DEEPWATER",
    "Other": "OTHER"
}

# Order for legend display
WETLAND_ORDER = [
    "Freshwater Emergent Wetland",
    "Freshwater Forested/Shrub Wetland",
    "Freshwater Pond",
    "Lake",
    "Riverine",
    "Estuarine and Marine Wetland",
    "Estuarine and Marine Deepwater",
    "Other"
]


def _build_wetland_lookup(wetland_types_list: list) -> Dict[str, Dict[str, float]]:
    """
    Convert wetland analysis types list to lookup dict.

    Args:
        wetland_types_list: List of dicts with 'wetland_type', 'acres', 'pct' keys
                           from wetlands_analyzer.

    Returns:
        Dict mapping wetland type to {"acres": float, "pct": float}.
    """
    lookup = {}
    for item in wetland_types_list:
        wtype = item.get("wetland_type", "Other")
        lookup[wtype] = {
            "acres": item.get("acres", 0.0),
            "pct": item.get("pct", 0.0)
        }
    return lookup


@register_exhibit(
    id="WETLANDS_MAP",
    name="Wetlands Map",
    description="NWI wetland polygons colored by wetland type",
    default_enabled=True,
    requires_datasets=["NWI"],
    options=[],
    result_key="wetlands_exhibit"
)
def generate_wetlands_exhibit(
    aoi_path: str,
    wetlands_path: str,
    output_path: str,
    wetland_summary: Optional[Dict[str, Any]] = None,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional wetlands exhibit PDF.

    Args:
        aoi_path: Path to AOI file.
        wetlands_path: Path to NWI wetlands shapefile/geopackage.
        output_path: Output PDF path.
        wetland_summary: Dict from wetlands_analyzer with 'types' list containing
                        wetland_type, acres, pct for each type.
                        Example: {"types": [{"wetland_type": "Riverine", "acres": 5.5, "pct": 2.1}]}
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT - WETLANDS MAP")

    # 1. Load Data
    aoi_gdf = gpd.read_file(aoi_path)
    wetlands_gdf = gpd.read_file(wetlands_path)

    # Reproject to Web Mercator
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    if wetlands_gdf.crs.to_epsg() != 3857:
        wetlands_gdf = wetlands_gdf.to_crs(epsg=3857)

    # Handle wetland type column - check various possible names
    wtype_col = None
    for col in ['WETLAND_TYPE', 'wetland_type', 'Wetland_Type']:
        if col in wetlands_gdf.columns:
            wtype_col = col
            break

    if wtype_col:
        wetlands_gdf["wetland_type_clean"] = wetlands_gdf[wtype_col].fillna("Other").astype(str).str.strip()
        # Map unknown types to "Other"
        known_types = set(WETLAND_COLORS.keys())
        wetlands_gdf.loc[~wetlands_gdf["wetland_type_clean"].isin(known_types), "wetland_type_clean"] = "Other"
    else:
        wetlands_gdf["wetland_type_clean"] = "Other"

    # Build lookup from wetland analysis (clipped acreage with percentages)
    wetland_lookup = {}
    if wetland_summary and "types" in wetland_summary:
        wetland_lookup = _build_wetland_lookup(wetland_summary["types"])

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

    # 5. Plot wetlands by type
    for wtype in WETLAND_ORDER:
        if wtype in WETLAND_COLORS:
            subset = wetlands_gdf[wetlands_gdf["wetland_type_clean"] == wtype]
            if len(subset) > 0:
                subset.plot(
                    ax=ax,
                    facecolor=WETLAND_COLORS[wtype],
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

    # Add wetland types with acreage and percentage (only those present in data or lookup)
    for wtype in WETLAND_ORDER:
        # Check if wetland type is in the data
        has_data = wtype in wetlands_gdf["wetland_type_clean"].values
        # Check if wetland type is in the analysis with non-zero acreage
        in_lookup = wtype in wetland_lookup and wetland_lookup[wtype].get("acres", 0) > 0

        if has_data or in_lookup:
            if in_lookup:
                info = wetland_lookup[wtype]
                value_str = f'{info["acres"]:.2f} ac ({info["pct"]:.1f}%)'
            else:
                value_str = None

            legend_items.append({
                'color': WETLAND_COLORS.get(wtype, "#808080"),
                'label': WETLAND_SHORT_LABELS.get(wtype, wtype.upper()),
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
