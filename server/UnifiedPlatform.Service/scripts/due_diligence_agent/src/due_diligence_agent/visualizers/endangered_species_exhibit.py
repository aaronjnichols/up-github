"""
Endangered Species Critical Habitat Exhibit Generator.

Generates professional 8.5x11" PDF exhibits showing critical habitat polygons
colored by listing status (Endangered, Threatened, Proposed).
"""

import os
from typing import Optional, Dict, Any, List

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
# Listing Status Colors (muted tones to not conflict with red site boundary)
# =============================================================================
LISTING_STATUS_COLORS = {
    "Endangered": "#8B0000",              # Dark red / maroon
    "Threatened": "#CC7000",              # Darker orange / burnt orange
    "Proposed Endangered": "#A04040",     # Muted red
    "Proposed Threatened": "#B8860B",     # Dark goldenrod
    "E": "#8B0000",                        # Endangered (abbreviated)
    "T": "#CC7000",                        # Threatened (abbreviated)
    "PE": "#A04040",                       # Proposed Endangered
    "PT": "#B8860B",                       # Proposed Threatened
    "Other": "#696969"                     # Dim gray (unknown status)
}

# Full names for legend display
LISTING_STATUS_LABELS = {
    "Endangered": "ENDANGERED",
    "Threatened": "THREATENED",
    "Proposed Endangered": "PROPOSED ENDANGERED",
    "Proposed Threatened": "PROPOSED THREATENED",
    "E": "ENDANGERED",
    "T": "THREATENED",
    "PE": "PROPOSED ENDANGERED",
    "PT": "PROPOSED THREATENED",
    "Other": "OTHER"
}

# Display order for legend
LISTING_ORDER = [
    "Endangered", "E",
    "Threatened", "T",
    "Proposed Endangered", "PE",
    "Proposed Threatened", "PT",
    "Other"
]


def _build_species_lookup(species_list: list) -> Dict[str, Dict[str, Any]]:
    """
    Convert species analysis list to lookup dict.

    Args:
        species_list: List of dicts with 'common_name', 'listing_status', 'acres', 'pct' keys
                      from endangered_species_analyzer.

    Returns:
        Dict mapping common name to {"listing_status": str, "acres": float, "pct": float}.
    """
    lookup = {}
    for item in species_list:
        name = item.get("common_name", "Unknown")
        lookup[name] = {
            "listing_status": item.get("listing_status", ""),
            "acres": item.get("acres", 0.0),
            "pct": item.get("pct", 0.0)
        }
    return lookup


def _get_listing_status_color(status: str) -> str:
    """Get color for a listing status, with fallback to gray."""
    if not status:
        return LISTING_STATUS_COLORS["Other"]

    # Check exact match first
    if status in LISTING_STATUS_COLORS:
        return LISTING_STATUS_COLORS[status]

    # Check case-insensitive and partial matches
    status_upper = status.upper()
    if "ENDANGERED" in status_upper and "PROPOSED" in status_upper:
        return LISTING_STATUS_COLORS["Proposed Endangered"]
    elif "THREATENED" in status_upper and "PROPOSED" in status_upper:
        return LISTING_STATUS_COLORS["Proposed Threatened"]
    elif "ENDANGERED" in status_upper:
        return LISTING_STATUS_COLORS["Endangered"]
    elif "THREATENED" in status_upper:
        return LISTING_STATUS_COLORS["Threatened"]

    return LISTING_STATUS_COLORS["Other"]


@register_exhibit(
    id="CRITICAL_HABITAT_MAP",
    name="Critical Habitat Map",
    description="USFWS critical habitat polygons colored by listing status",
    default_enabled=False,
    requires_datasets=["USFWS_CRITICAL_HABITATS"],
    options=[],
    result_key="endangered_species_exhibit"
)
def generate_endangered_species_exhibit(
    aoi_path: str,
    habitat_path: str,
    output_path: str,
    habitat_summary: Optional[Dict[str, Any]] = None,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None
) -> str:
    """
    Generate a professional critical habitat exhibit PDF.

    Args:
        aoi_path: Path to AOI file.
        habitat_path: Path to critical habitat shapefile/geopackage.
        output_path: Output PDF path.
        habitat_summary: Dict from endangered_species_analyzer with 'species' list containing
                        common_name, listing_status, acres, pct for each species.
                        Example: {"species": [{"common_name": "Bog Turtle", "listing_status": "Threatened", "acres": 5.5, "pct": 2.1}]}
        metadata: Dict with project_name, project_no, etc.
        logo_path: Optional path to logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    # Set default exhibit name
    metadata.setdefault("exhibit_name", "EXHIBIT - CRITICAL HABITAT MAP")

    # 1. Load Data
    aoi_gdf = gpd.read_file(aoi_path)
    habitat_gdf = gpd.read_file(habitat_path)

    # Reproject to Web Mercator
    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    if habitat_gdf.crs.to_epsg() != 3857:
        habitat_gdf = habitat_gdf.to_crs(epsg=3857)

    # Handle listing status column - check various possible names
    # Prefer 'listing_status' over 'status' since 'status' often contains "Final"/"Proposed" (designation status)
    # while 'listing_status' contains "Endangered"/"Threatened" (ESA listing status)
    status_col = None
    for col in ['listing_status', 'LISTING_STATUS', 'listing_st', 'LISTING_ST']:
        if col in habitat_gdf.columns:
            status_col = col
            break

    # Fall back to 'status' only if listing_status not found
    if status_col is None:
        for col in ['status', 'STATUS']:
            if col in habitat_gdf.columns:
                status_col = col
                break

    if status_col:
        habitat_gdf["status_clean"] = habitat_gdf[status_col].fillna("Other").astype(str).str.strip()
    else:
        habitat_gdf["status_clean"] = "Other"

    # Handle common name column
    comname_col = None
    for col in ['comname', 'COMNAME', 'common_name', 'COMMON_NAME']:
        if col in habitat_gdf.columns:
            comname_col = col
            break

    if comname_col:
        habitat_gdf["species_name"] = habitat_gdf[comname_col].fillna("Unknown").astype(str).str.strip()
    else:
        habitat_gdf["species_name"] = "Unknown"

    # Assign colors based on listing status
    habitat_gdf["plot_color"] = habitat_gdf["status_clean"].apply(_get_listing_status_color)

    # Build lookup from analysis (clipped acreage with percentages)
    species_lookup = {}
    if habitat_summary and "species" in habitat_summary:
        species_lookup = _build_species_lookup(habitat_summary["species"])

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

    # 4. Add basemap
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldImagery)

    # 5. Plot habitat polygons by species (group by unique color/status)
    # Get unique species and their colors
    unique_species = habitat_gdf[["species_name", "status_clean", "plot_color"]].drop_duplicates()

    for _, row in unique_species.iterrows():
        species = row["species_name"]
        status = row["status_clean"]
        color = row["plot_color"]

        subset = habitat_gdf[
            (habitat_gdf["species_name"] == species) &
            (habitat_gdf["status_clean"] == status)
        ]

        if len(subset) > 0:
            subset.plot(
                ax=ax,
                facecolor=color,
                edgecolor='black',
                linewidth=0.5,
                alpha=0.5,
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

    # Add each species with its listing status color and acreage
    for species_name in habitat_gdf["species_name"].unique():
        if species_name in species_lookup:
            info = species_lookup[species_name]
            status = info.get("listing_status", "Other") or "Other"
            acres = info.get("acres", 0.0)
            pct = info.get("pct", 0.0)
        else:
            # Get status from data
            status = habitat_gdf[habitat_gdf["species_name"] == species_name]["status_clean"].iloc[0]
            acres = 0.0
            pct = 0.0

        # Get color based on listing status
        color = _get_listing_status_color(status)

        # Get listing status label for display
        status_label = LISTING_STATUS_LABELS.get(status, status.upper() if status else "")

        # Build display label: "Species Name (Status)"
        display_name = species_name
        if len(display_name) > 18:
            display_name = display_name[:15] + "..."
        if status_label:
            display_name = f"{display_name} ({status_label})"

        # Build value string with acres and percentage
        value_str = None
        if acres > 0:
            value_str = f'{acres:.1f} ac ({pct:.1f}%)'

        legend_items.append({
            'color': color,
            'label': display_name,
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
