"""
Roadway Exhibit Generator.

Generates a professional roadway-focused location map from TIGER centerlines.
"""

import os
from typing import Any, Dict, List, Optional, Set, Tuple

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
import matplotlib.patheffects as path_effects
import numpy as np
from shapely.geometry import box as shapely_box

from ..utils.geo import _get_state_from_point
from ._exhibit_base import (
    PAGE_WIDTH, PAGE_HEIGHT, MARGIN, TITLE_BLOCK_HEIGHT,
    _add_basemap, _add_north_arrow, _add_scale_bar,
    _setup_title_block, _calculate_map_extent, _draw_legend_box
)
from ._registry import register_exhibit
from ..utils.viewer_styles import AOI_BOUNDARY_COLOR, AOI_BOUNDARY_WIDTH, ROAD_STYLES

# =============================================================================
# Road Classification + Styles
# =============================================================================
_RTTYP_CLASS_MAP = {
    "I": "Interstate",
    "U": "US Highway",
    "S": "State Highway",
}

_MTFCC_STATE = {"S1100", "S1200"}
_MTFCC_LOCAL = {"S1400", "S1500", "S1630", "S1640", "S1730", "S1740"}

_FM_TOKENS = (
    " FM ", " RM ", " RR ", " PR ", " LOOP ", " SPUR ",
    " FARM TO MARKET", " RANCH TO MARKET", " PARK ROAD"
)

_LABEL_PE = [path_effects.Stroke(linewidth=3, foreground="white"), path_effects.Normal()]


def _is_missing_value(value: Any) -> bool:
    if value is None:
        return True
    try:
        return bool(np.isnan(value))  # type: ignore[arg-type]
    except Exception:
        return False


def _normalize_name(name: Any) -> str:
    return f" {str(name or '').upper().strip()} "


def _join_text_parts(parts: List[Any]) -> str:
    cleaned_parts = []
    for part in parts:
        if _is_missing_value(part):
            continue
        text = str(part).strip()
        if not text or text.lower() in {"nan", "none", "null"}:
            continue
        cleaned_parts.append(text)
    return " ".join(cleaned_parts)


def _is_fm_road(name: str) -> bool:
    if not name:
        return False
    normalized = _normalize_name(name)
    return any(token in normalized for token in _FM_TOKENS)


def _build_fullname(row: gpd.GeoSeries) -> str:
    name = row.get("FULLNAME") or row.get("NAME") or ""
    name = str(name).strip()
    if name:
        return name

    parts = [
        row.get("PRETYPEABRV") or row.get("PRETYP"),
        row.get("NAME"),
        row.get("SUFTYPEABRV") or row.get("SUFTYP"),
    ]
    return _join_text_parts(parts)


def _classify_road(row: gpd.GeoSeries, is_texas: bool) -> str:
    rttyp = str(row.get("RTTYP") or "").strip().upper()
    if rttyp in _RTTYP_CLASS_MAP:
        return _RTTYP_CLASS_MAP[rttyp]

    fullname = _build_fullname(row)
    if is_texas and _is_fm_road(fullname):
        return "FM/Park Road"

    mtfcc = str(row.get("MTFCC") or "").strip().upper()
    if mtfcc in _MTFCC_STATE:
        return "State Highway"
    if mtfcc in _MTFCC_LOCAL:
        return "Local Road"

    return "Local Road"


def _select_label_line(geom) -> Optional[Any]:
    if geom.is_empty:
        return None
    if geom.geom_type == "LineString":
        return geom
    if geom.geom_type == "MultiLineString":
        return max(geom.geoms, key=lambda g: g.length, default=None)
    if geom.geom_type == "GeometryCollection":
        lines = [g for g in geom.geoms if g.geom_type in ("LineString", "MultiLineString")]
        if not lines:
            return None
        return _select_label_line(max(lines, key=lambda g: g.length))
    return None


def _label_roads(
    ax,
    roads_gdf: gpd.GeoDataFrame,
    view_box,
    road_classes: List[str],
    labeled_names: Set[str],
    max_labels: int,
    max_len: int,
    fontsize: int,
    color: str,
    weight: str = "bold",
    style: Optional[str] = None,
    edge_margin: float = 0.03,
) -> None:
    count = 0
    minx, miny, maxx, maxy = view_box.bounds

    for _, row in roads_gdf.iterrows():
        if count >= max_labels:
            break

        name = _build_fullname(row)
        if not name or len(name) > max_len or name in labeled_names:
            continue

        if row.get("road_class") not in road_classes:
            continue

        geom = row.geometry
        if geom is None or geom.is_empty or not geom.is_valid:
            continue

        clipped = geom.intersection(view_box)
        if clipped.is_empty:
            continue

        line = _select_label_line(clipped)
        if line is None:
            continue

        coords = list(line.coords)
        if len(coords) < 2:
            continue

        pt = line.interpolate(0.5, normalized=True)
        x_frac = (pt.x - minx) / (maxx - minx) if maxx != minx else 0.5
        y_frac = (pt.y - miny) / (maxy - miny) if maxy != miny else 0.5
        if (
            x_frac < edge_margin
            or x_frac > 1 - edge_margin
            or y_frac < edge_margin
            or y_frac > 1 - edge_margin
        ):
            continue
        mid_idx = len(coords) // 2
        prev_idx = max(mid_idx - 1, 0)
        dx = coords[mid_idx][0] - coords[prev_idx][0]
        dy = coords[mid_idx][1] - coords[prev_idx][1]
        angle = np.degrees(np.arctan2(dy, dx))
        if angle > 90:
            angle -= 180
        elif angle < -90:
            angle += 180

        ax.text(
            pt.x,
            pt.y,
            name,
            fontsize=fontsize,
            ha="center",
            va="center",
            rotation=angle,
            rotation_mode="anchor",
            color=color,
            weight=weight,
            style=style,
            zorder=15,
            path_effects=_LABEL_PE,
            clip_on=True,
            clip_path=ax.patch,
        )

        labeled_names.add(name)
        count += 1


@register_exhibit(
    id="LOCATION_MAP",
    name="Location Map",
    description="Roadway centerlines map with classified road symbology",
    default_enabled=True,
    requires_datasets=["TIGER_ROADS"],
    options=[],
    result_key="location_map",
)
def generate_location_map(
    aoi_path: str,
    roads_path: str,
    output_path: str,
    metadata: Optional[Dict[str, Any]] = None,
    logo_path: Optional[str] = None,
    target_scale: Optional[int] = None,
) -> str:
    """
    Generate a roadway-focused location map exhibit.

    Args:
        aoi_path: Path to AOI file.
        roads_path: Path to TIGER roads file.
        output_path: Output PDF path.
        metadata: Dict with project metadata.
        logo_path: Optional path to logo PNG file.
        target_scale: Optional scale override in feet per inch.

    Returns:
        Output PDF path.
    """
    if metadata is None:
        metadata = {}

    metadata.setdefault("exhibit_name", "EXHIBIT - LOCATION MAP")

    # 1. Load data
    aoi_gdf = gpd.read_file(aoi_path)
    roads_gdf = gpd.read_file(roads_path)

    if aoi_gdf.crs.to_epsg() != 3857:
        aoi_gdf = aoi_gdf.to_crs(epsg=3857)
    if roads_gdf.crs.to_epsg() != 3857:
        roads_gdf = roads_gdf.to_crs(epsg=3857)

    # Determine state for FM/Park Road classification
    is_texas = False
    try:
        centroid = aoi_gdf.to_crs("EPSG:4326").geometry.union_all().centroid
        state = _get_state_from_point(centroid)
        is_texas = state == "TX"
    except Exception:
        is_texas = False

    roads_gdf = roads_gdf.copy()
    roads_gdf["road_class"] = roads_gdf.apply(
        lambda row: _classify_road(row, is_texas), axis=1
    )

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
    metadata["scale_text"] = f"1\" = {eng_scale}'"
    ax.set_xlim(minx, maxx)
    ax.set_ylim(miny, maxy)

    # 4. Basemap
    _add_basemap(ax, aoi_gdf.crs, source=ctx.providers.Esri.WorldGrayCanvas)

    # 5. Plot roads by class
    road_classes_present = []
    for road_class in ["Local Road", "FM/Park Road", "State Highway", "US Highway", "Interstate"]:
        subset = roads_gdf[roads_gdf["road_class"] == road_class]
        if len(subset) > 0:
            road_classes_present.append(road_class)
            style = ROAD_STYLES[road_class]
            subset.plot(
                ax=ax,
                color=style["color"],
                linewidth=style["linewidth"],
                zorder=style["zorder"],
            )

    # 6. Labels (major roads first)
    view_box = shapely_box(minx, miny, maxx, maxy)
    labeled_names: Set[str] = set()

    _label_roads(
        ax,
        roads_gdf,
        view_box,
        ["Interstate", "US Highway", "State Highway", "FM/Park Road"],
        labeled_names,
        max_labels=40,
        max_len=35,
        fontsize=7,
        color="black",
        weight="bold",
        edge_margin=0.04,
    )

    _label_roads(
        ax,
        roads_gdf,
        view_box,
        ["Local Road"],
        labeled_names,
        max_labels=40,
        max_len=25,
        fontsize=5,
        color="#333333",
        weight="normal",
        style="italic",
        edge_margin=0.03,
    )

    # 7. AOI boundary
    aoi_gdf.plot(ax=ax, facecolor="none", edgecolor=AOI_BOUNDARY_COLOR, linewidth=AOI_BOUNDARY_WIDTH, zorder=10)

    # 8. Scale bar and north arrow
    _add_scale_bar(ax, eng_scale, scale_factor)
    _add_north_arrow(ax)

    # 9. Legend
    legend_items = [
        {"color": AOI_BOUNDARY_COLOR, "label": "SITE BOUNDARY", "value": None, "style": "outline"},
    ]
    for road_class in ["Interstate", "US Highway", "State Highway", "FM/Park Road", "Local Road"]:
        if road_class in road_classes_present:
            style = ROAD_STYLES[road_class]
            legend_items.append(
                {
                    "color": style["color"],
                    "label": road_class.upper(),
                    "value": None,
                    "style": "line",
                    "linewidth": style["linewidth"],
                }
            )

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
