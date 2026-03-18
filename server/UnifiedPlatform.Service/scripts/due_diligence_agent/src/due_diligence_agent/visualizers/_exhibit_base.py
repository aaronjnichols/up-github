"""
Shared exhibit components for professional civil engineering PDF generation.

This module contains constants and helper functions used across all exhibit types
(Location Map, Soils, Wetlands, etc.) to ensure consistent styling and layout.
"""

import os
import io
from datetime import datetime
from typing import Optional, Dict, Any, List, Tuple
from urllib.parse import urlparse

import contextily as ctx
import geopandas as gpd
import matplotlib.pyplot as plt
import matplotlib.image as mpimg
from matplotlib.patches import Rectangle
from matplotlib_scalebar.scalebar import ScaleBar
import numpy as np
import requests

# SVG rendering imports (optional - falls back to vector if not available)
try:
    from svglib.svglib import svg2rlg
    from reportlab.graphics import renderPM
    SVG_SUPPORT = True
except ImportError:
    SVG_SUPPORT = False

# =============================================================================
# Font Configuration - Use Arial for all text
# =============================================================================
plt.rcParams['font.family'] = 'Arial'
plt.rcParams['font.sans-serif'] = ['Arial']

# =============================================================================
# Page Layout Constants (8.5x11 inches)
# =============================================================================
PAGE_WIDTH = 8.5
PAGE_HEIGHT = 11.0
MARGIN = 0.5
TITLE_BLOCK_HEIGHT = 1.5

# Computed Map Area
MAP_WIDTH = PAGE_WIDTH - (2 * MARGIN)
MAP_HEIGHT = PAGE_HEIGHT - (2 * MARGIN) - TITLE_BLOCK_HEIGHT

# Default logo path (relative to package)
DEFAULT_LOGO_PATH = os.path.join(
    os.path.dirname(os.path.dirname(__file__)),
    "assets",
    "logo.png"
)

# SVG North Arrow path (QGIS-style compass arrow)
SVG_NORTH_ARROW_PATH = os.path.join(
    os.path.dirname(os.path.dirname(__file__)),
    "assets",
    "north_arrow_qgis.svg"
)

PNG_NORTH_ARROW_PATH = os.path.join(
    os.path.dirname(os.path.dirname(__file__)),
    "assets",
    "north_arrow_qgis_test.png"
)

# North arrow style: 'svg' for QGIS-style SVG, 'vector' for original matplotlib vector
# Change this to 'vector' to revert to the original north arrow
NORTH_ARROW_STYLE = 'svg'


# =============================================================================
# Scale Calculation
# =============================================================================
def _get_engineering_scale(raw_scale_ft_per_in: float) -> int:
    """
    Round scale up to the nearest traditional civil engineering scale.

    Standard scales: 10, 20, 30, 40, 50, 60, 100, 200, ...

    Args:
        raw_scale_ft_per_in: Raw calculated scale in feet per inch.

    Returns:
        Rounded engineering scale value.
    """
    base_scales = [10, 20, 30, 40, 50, 60]

    scale = raw_scale_ft_per_in
    power_of_10 = 1

    while True:
        for base in base_scales:
            current_scale = base * power_of_10
            if current_scale >= scale:
                return current_scale
        power_of_10 *= 10
        if power_of_10 > 100000:  # Safety break
            return 100 * power_of_10


def _calculate_map_extent(
    gdf: gpd.GeoDataFrame,
    buffer_factor: float = 1.5,
    center_y_offset: float = 0.35,
    target_scale: Optional[int] = None
) -> Tuple[float, float, float, float, int, float]:
    """
    Calculate map extent and engineering scale for an AOI.

    Determines the appropriate zoom level by considering both the width and
    height of the AOI, ensuring the entire AOI fits within the map frame
    with the specified buffer.

    Args:
        gdf: GeoDataFrame with AOI geometry in EPSG:3857.
        buffer_factor: Multiplier for AOI dimensions (1.5 = 25% buffer each side).
        center_y_offset: Vertical offset for centering (0.35 = lower-middle).
        target_scale: Optional user-specified scale in feet per inch. If provided,
            overrides automatic scale calculation.

    Returns:
        Tuple of (minx, miny, maxx, maxy, eng_scale, scale_factor)
    """
    # Get AOI bounds and center
    bounds = gdf.total_bounds  # minx, miny, maxx, maxy
    x_span_3857 = bounds[2] - bounds[0]
    y_span_3857 = bounds[3] - bounds[1]
    center_x = (bounds[0] + bounds[2]) / 2
    center_y = (bounds[1] + bounds[3]) / 2

    # Calculate Mercator scale distortion at centroid latitude
    R = 6378137  # Earth radius in meters
    lat_rad = 2 * np.arctan(np.exp(center_y / R)) - np.pi / 2
    scale_factor = 1 / np.cos(lat_rad)

    # Map frame dimensions in inches
    map_width_in = PAGE_WIDTH - 2 * MARGIN
    map_height_in = PAGE_HEIGHT - 2 * MARGIN - TITLE_BLOCK_HEIGHT
    aspect_ratio_frame = map_width_in / map_height_in

    # Calculate AOI dimensions in real feet
    real_width_m = x_span_3857 / scale_factor
    real_width_ft = real_width_m * 3.28084
    real_height_m = y_span_3857 / scale_factor
    real_height_ft = real_height_m * 3.28084

    # Calculate raw scale needed to fit width (feet per inch)
    target_view_width_ft = real_width_ft * buffer_factor
    raw_scale_for_width = target_view_width_ft / map_width_in

    # Calculate raw scale needed to fit height (feet per inch)
    target_view_height_ft = real_height_ft * buffer_factor
    raw_scale_for_height = target_view_height_ft / map_height_in

    # Use the larger scale (more zoomed out) to ensure both dimensions fit
    raw_scale = max(raw_scale_for_width, raw_scale_for_height)

    # Use target scale if provided, otherwise round to engineering scale
    if target_scale is not None:
        eng_scale = target_scale
    else:
        eng_scale = _get_engineering_scale(raw_scale)

    # Calculate view dimensions in map units based on final engineering scale
    view_width_real_ft = eng_scale * map_width_in
    view_width_real_m = view_width_real_ft / 3.28084
    view_width_map_m = view_width_real_m * scale_factor

    view_height_map_m = view_width_map_m / aspect_ratio_frame

    # Calculate bounds (centered with y-offset)
    minx = center_x - (view_width_map_m / 2)
    maxx = center_x + (view_width_map_m / 2)
    miny = center_y - (view_height_map_m * center_y_offset)
    maxy = miny + view_height_map_m

    return minx, miny, maxx, maxy, eng_scale, scale_factor


# =============================================================================
# Basemap Helpers
# =============================================================================
def _add_basemap(
    ax,
    crs,
    source=ctx.providers.Esri.WorldImagery,
    zoom: str = 'auto',
    alpha: float = 1.0
) -> None:
    """
    Add a basemap to an axis with fallback handling and optional transparency.

    Args:
        ax: Matplotlib axes.
        crs: Coordinate reference system.
        source: Contextily basemap provider.
        zoom: Zoom level ('auto' or integer).
        alpha: Basemap transparency (0.0 = invisible, 1.0 = opaque). Default 1.0.
    """
    def _apply_alpha():
        """Apply alpha to the basemap AxesImage if needed."""
        if alpha < 1.0:
            for child in ax.get_children():
                if isinstance(child, mpimg.AxesImage):
                    child.set_alpha(alpha)

    try:
        ctx.add_basemap(ax, crs=crs, source=source, attribution=False, zoom=zoom)
        _apply_alpha()
    except Exception as e:
        print(f"Warning: Could not add basemap (zoom={zoom}): {e}")
        if zoom == 'auto':
            try:
                print("Retrying with fixed zoom=15...")
                ctx.add_basemap(ax, crs=crs, source=source, attribution=False, zoom=15)
                _apply_alpha()
            except Exception as e2:
                print(f"Retry failed: {e2}")


# =============================================================================
# North Arrow
# =============================================================================
def _add_north_arrow_vector(ax) -> None:
    """
    Draw a vector North Arrow in the bottom right corner with circular background.
    This is the original matplotlib-based north arrow.
    """
    arrow_x = 0.93
    arrow_y = 0.06

    # Semi-transparent white circle background
    ax.scatter(
        [arrow_x], [arrow_y],
        s=2500,
        transform=ax.transAxes,
        c='white', edgecolors='black', linewidths=1.5, alpha=0.7,
        zorder=19
    )

    # 'N' text
    ax.text(
        arrow_x, arrow_y + 0.025, "N",
        transform=ax.transAxes,
        ha='center', va='center', fontsize=14, weight='bold',
        zorder=20
    )

    # Arrow pointing up
    ax.annotate(
        '', xy=(arrow_x, arrow_y + 0.01), xytext=(arrow_x, arrow_y - 0.035),
        xycoords='axes fraction',
        arrowprops=dict(facecolor='black', width=1.5, headwidth=8, headlength=8),
        zorder=20
    )


def _draw_north_arrow_image(ax, img_array: np.ndarray) -> None:
    """Draw a pre-rendered north arrow image in the bottom-right corner."""
    arrow_size = 0.12
    img_height, img_width = img_array.shape[:2]
    aspect = img_width / img_height
    arrow_width = arrow_size * aspect * (MAP_HEIGHT / MAP_WIDTH)
    arrow_height = arrow_size

    x_right = 0.98
    y_bottom = 0.02
    x_left = x_right - arrow_width
    y_top = y_bottom + arrow_height

    ax.imshow(
        img_array,
        extent=[x_left, x_right, y_bottom, y_top],
        transform=ax.transAxes,
        zorder=20,
        aspect='auto'
    )


def _add_north_arrow_svg(ax) -> None:
    """
    Draw a QGIS-style SVG North Arrow in the bottom right corner.
    Uses svglib to render the SVG to an image, then embeds it in the axes.
    The background is made transparent using chroma key technique.
    """
    img_array = None

    try:
        from PIL import Image

        if SVG_SUPPORT and os.path.exists(SVG_NORTH_ARROW_PATH):
            drawing = svg2rlg(SVG_NORTH_ARROW_PATH)

            if drawing is None:
                raise ValueError(f"Could not parse SVG north arrow: {SVG_NORTH_ARROW_PATH}")

            scale_factor = 4
            drawing.width *= scale_factor
            drawing.height *= scale_factor
            drawing.scale(scale_factor, scale_factor)

            chroma_gray = 100
            chroma_hex = (chroma_gray << 16) | (chroma_gray << 8) | chroma_gray
            img = renderPM.drawToPIL(drawing, bg=chroma_hex)
            img = img.convert('RGBA')
            pixels = img.load()
            width, height = img.size

            for y in range(height):
                for x in range(width):
                    r, g, b, a = pixels[x, y]
                    is_gray = (abs(r - g) < 15 and abs(g - b) < 15 and abs(r - b) < 15)
                    gray_distance = ((r - chroma_gray)**2 + (g - chroma_gray)**2 + (b - chroma_gray)**2) ** 0.5
                    is_near_chroma = gray_distance < 80
                    is_mid_gray = (is_gray and 40 < r < 160 and 40 < g < 160 and 40 < b < 160)

                    if is_near_chroma or is_mid_gray:
                        pixels[x, y] = (0, 0, 0, 0)

            img_array = np.array(img)

        elif os.path.exists(PNG_NORTH_ARROW_PATH):
            with Image.open(PNG_NORTH_ARROW_PATH) as png_img:
                img_array = np.array(png_img.convert('RGBA'))
        else:
            _add_north_arrow_vector(ax)
            return

        _draw_north_arrow_image(ax, img_array)

    except Exception as e:
        if os.path.exists(PNG_NORTH_ARROW_PATH):
            try:
                from PIL import Image

                with Image.open(PNG_NORTH_ARROW_PATH) as png_img:
                    img_array = np.array(png_img.convert('RGBA'))

                _draw_north_arrow_image(ax, img_array)
                print(
                    "Warning: Could not render SVG north arrow "
                    f"({SVG_NORTH_ARROW_PATH}): {e}. Using bundled PNG fallback."
                )
                return
            except Exception as png_error:
                print(
                    "Warning: Could not render SVG north arrow "
                    f"({SVG_NORTH_ARROW_PATH}): {e}. "
                    f"PNG fallback also failed ({PNG_NORTH_ARROW_PATH}): {png_error}"
                )
        else:
            print(
                "Warning: Could not render SVG north arrow "
                f"({SVG_NORTH_ARROW_PATH}): {e}. "
                f"PNG fallback not found ({PNG_NORTH_ARROW_PATH})."
            )
        _add_north_arrow_vector(ax)


def _add_north_arrow(ax) -> None:
    """
    Add a North Arrow to the map axes.

    Uses NORTH_ARROW_STYLE constant to determine which style to use:
    - 'svg': QGIS-style SVG compass arrow
    - 'vector': Original matplotlib vector arrow

    To revert to the original arrow, change NORTH_ARROW_STYLE to 'vector'.
    """
    if NORTH_ARROW_STYLE == 'svg':
        _add_north_arrow_svg(ax)
    else:
        _add_north_arrow_vector(ax)


# =============================================================================
# Scale Bar
# =============================================================================
def _add_scale_bar(ax, eng_scale: int, scale_factor: float) -> None:
    """
    Add engineering-style scale bar to axis.

    Creates a 2" scale bar with markers at 0, scale, and 2x scale.
    Left half is filled black, right half is white with black outline.

    Args:
        ax: Matplotlib axes.
        eng_scale: Engineering scale in feet per inch.
        scale_factor: Mercator projection scale factor (unused, kept for compatibility).
    """
    # Scale bar dimensions (2" total width)
    # Map area is 7.5" wide, so 2" = 2/7.5 of axes width
    bar_width = 2.0 / MAP_WIDTH  # ~0.267 in axes fraction
    bar_height = 0.015  # Height of the bar in axes fraction

    # Position (lower left with padding)
    x_start = 0.02
    y_start = 0.02

    # Background box with symmetric padding
    bg_padding = 0.008  # Padding on left/right/top/bottom
    text_extension = 0.025  # Extra width for "ft" text extending past bar end

    # Height calculation for symmetric padding:
    # - bar_height = 0.015 (the scale bar itself)
    # - tick_height = 0.008 (tick marks above bar)
    # - label_space = 0.005 (gap between tick and label)
    # - text_height = 0.018 (approximate height of labels)
    # Total content height above y_start: 0.015 + 0.008 + 0.005 + 0.018 = 0.046
    content_height = bar_height + 0.008 + 0.005 + 0.018  # 0.046

    bg_rect = Rectangle(
        (x_start - bg_padding, y_start - bg_padding),
        bar_width + bg_padding + text_extension,  # Left padding + bar + right padding for text
        content_height + 2 * bg_padding,  # Content + top/bottom padding
        transform=ax.transAxes,
        facecolor='white',
        edgecolor='none',
        alpha=0.85,
        zorder=18
    )
    ax.add_patch(bg_rect)

    # Left half - filled black
    left_rect = Rectangle(
        (x_start, y_start),
        bar_width / 2,
        bar_height,
        transform=ax.transAxes,
        facecolor='black',
        edgecolor='black',
        linewidth=0.5,
        zorder=19
    )
    ax.add_patch(left_rect)

    # Right half - white with black outline
    right_rect = Rectangle(
        (x_start + bar_width / 2, y_start),
        bar_width / 2,
        bar_height,
        transform=ax.transAxes,
        facecolor='white',
        edgecolor='black',
        linewidth=0.5,
        zorder=19
    )
    ax.add_patch(right_rect)

    # Tick marks
    tick_height = 0.008
    tick_y = y_start + bar_height
    for x_pos in [x_start, x_start + bar_width / 2, x_start + bar_width]:
        ax.plot(
            [x_pos, x_pos],
            [tick_y, tick_y + tick_height],
            color='black',
            linewidth=0.5,
            transform=ax.transAxes,
            zorder=20
        )

    # Labels
    label_y = y_start + bar_height + tick_height + 0.005
    font_props = {'fontsize': 7, 'fontfamily': 'Arial', 'fontweight': 'bold'}

    # "0" label
    ax.text(
        x_start, label_y,
        "0",
        transform=ax.transAxes,
        ha='center', va='bottom',
        zorder=20,
        **font_props
    )

    # Middle label (scale value)
    ax.text(
        x_start + bar_width / 2, label_y,
        str(eng_scale),
        transform=ax.transAxes,
        ha='center', va='bottom',
        zorder=20,
        **font_props
    )

    # Right label (2x scale + "ft")
    ax.text(
        x_start + bar_width, label_y,
        f"{eng_scale * 2} ft",
        transform=ax.transAxes,
        ha='center', va='bottom',
        zorder=20,
        **font_props
    )


# =============================================================================
# Logo Image
# =============================================================================
def _add_logo_image(
    fig,
    logo_path: Optional[str] = None,
    fallback_text: str = "ATWELL"
) -> None:
    """
    Add company logo image to title block logo area.

    Falls back to text if logo file not found.

    Args:
        fig: Matplotlib figure.
        logo_path: Path to PNG logo file (uses default if None).
        fallback_text: Text to display if logo not found.
    """
    logo_width_norm = 2.5 / PAGE_WIDTH
    logo_height_norm = TITLE_BLOCK_HEIGHT / PAGE_HEIGHT

    # Logo area bounds (left section of title block)
    logo_left = MARGIN / PAGE_WIDTH
    logo_bottom = MARGIN / PAGE_HEIGHT

    img = _load_logo_image_with_fallback(logo_path)

    if img is None:
        _add_logo_text_fallback(fig, fallback_text, logo_width_norm, logo_left, logo_bottom, logo_height_norm)
        return

    img_height, img_width = img.shape[:2]
    img_aspect = img_width / img_height

    padding = 0.01
    avail_width = logo_width_norm - (2 * padding)
    avail_height = logo_height_norm - (2 * padding)

    avail_width_in = avail_width * PAGE_WIDTH
    avail_height_in = avail_height * PAGE_HEIGHT
    avail_aspect = avail_width_in / avail_height_in

    if img_aspect > avail_aspect:
        ax_width = avail_width
        ax_height = (avail_width * PAGE_WIDTH / img_aspect) / PAGE_HEIGHT
    else:
        ax_height = avail_height
        ax_width = (avail_height * PAGE_HEIGHT * img_aspect) / PAGE_WIDTH

    ax_left = logo_left + padding + (avail_width - ax_width) / 2
    ax_bottom = logo_bottom + padding + (avail_height - ax_height) / 2

    logo_ax = fig.add_axes([ax_left, ax_bottom, ax_width, ax_height])
    logo_ax.imshow(img)
    logo_ax.set_axis_off()


def _iter_logo_sources(logo_path: Optional[str]) -> List[str]:
    """Return candidate logo sources in priority order."""
    sources: List[str] = []

    if logo_path and str(logo_path).strip():
        sources.append(str(logo_path).strip())

    default_path = os.path.normcase(os.path.abspath(DEFAULT_LOGO_PATH))
    if not sources:
        sources.append(DEFAULT_LOGO_PATH)
        return sources

    first_path = sources[0]
    if not _is_url(first_path):
        first_normalized = os.path.normcase(os.path.abspath(first_path))
        if first_normalized == default_path:
            return sources

    sources.append(DEFAULT_LOGO_PATH)
    return sources


def _is_url(path: str) -> bool:
    """Return whether a string looks like an HTTP(S) URL."""
    parsed = urlparse(path)
    return parsed.scheme in {"http", "https"} and bool(parsed.netloc)


def _read_image_from_response(content: bytes, source: str) -> np.ndarray:
    """Read an image from HTTP response bytes using a format hint when available."""
    parsed = urlparse(source)
    ext = os.path.splitext(parsed.path)[1].lstrip(".").lower()
    format_hint = ext if ext in {"png", "jpg", "jpeg"} else None
    return mpimg.imread(io.BytesIO(content), format=format_hint)


def _load_logo_image(source: str) -> Optional[np.ndarray]:
    """Load a logo image from a local path or URL."""
    try:
        if _is_url(source):
            response = requests.get(source, timeout=30)
            response.raise_for_status()
            return _read_image_from_response(response.content, source)

        if os.path.exists(source):
            return mpimg.imread(source)
    except Exception as e:
        print(f"Warning: Could not load logo image from {source}: {e}")

    return None


def _load_logo_image_with_fallback(logo_path: Optional[str]) -> Optional[np.ndarray]:
    """Load the requested logo and fall back to the bundled logo before text."""
    for source in _iter_logo_sources(logo_path):
        img = _load_logo_image(source)
        if img is not None:
            return img

    return None


def _add_logo_text_fallback(
    fig,
    text: str,
    logo_width_norm: float,
    logo_left: float,
    logo_bottom: float,
    logo_height_norm: float
) -> None:
    """Add text fallback when logo image is not available."""
    fig.text(
        logo_left + (logo_width_norm / 2),
        logo_bottom + (logo_height_norm / 2),
        text,
        transform=fig.transFigure,
        fontsize=24, weight='bold', color='#8B0000',
        ha='center', va='center'
    )


# =============================================================================
# Title Block
# =============================================================================
def _setup_title_block(
    fig,
    metadata: Dict[str, Any],
    logo_path: Optional[str] = None
) -> None:
    """
    Draw the title block and borders with logo support.

    Args:
        fig: Matplotlib figure.
        metadata: Dict with project_name, project_no, exhibit_name, etc.
        logo_path: Optional path to logo PNG file.
    """
    # Draw outer border
    rect = Rectangle(
        (MARGIN / PAGE_WIDTH, MARGIN / PAGE_HEIGHT),
        (PAGE_WIDTH - 2 * MARGIN) / PAGE_WIDTH,
        (PAGE_HEIGHT - 2 * MARGIN) / PAGE_HEIGHT,
        transform=fig.transFigure, figure=fig,
        facecolor='none', edgecolor='black', linewidth=1
    )
    fig.patches.append(rect)

    # Title block horizontal separator
    tb_y_norm = (MARGIN + TITLE_BLOCK_HEIGHT) / PAGE_HEIGHT
    line = plt.Line2D(
        [MARGIN / PAGE_WIDTH, (PAGE_WIDTH - MARGIN) / PAGE_WIDTH],
        [tb_y_norm, tb_y_norm],
        transform=fig.transFigure, color='black', linewidth=1
    )
    fig.lines.append(line)

    # Logo Area divider
    logo_width_norm = 2.5 / PAGE_WIDTH
    logo_line_x = (MARGIN / PAGE_WIDTH) + logo_width_norm
    vline1 = plt.Line2D(
        [logo_line_x, logo_line_x],
        [MARGIN / PAGE_HEIGHT, tb_y_norm],
        transform=fig.transFigure, color='black', linewidth=1
    )
    fig.lines.append(vline1)

    # Add logo image or text
    company_name = metadata.get("company_name", "ATWELL")
    _add_logo_image(fig, logo_path, company_name)

    # Metadata Area
    meta_width_norm = 2.0 / PAGE_WIDTH
    meta_start_x = (PAGE_WIDTH - MARGIN) / PAGE_WIDTH - meta_width_norm

    vline2 = plt.Line2D(
        [meta_start_x, meta_start_x],
        [MARGIN / PAGE_HEIGHT, tb_y_norm],
        transform=fig.transFigure, color='black', linewidth=1
    )
    fig.lines.append(vline2)

    # Metadata text
    labels = [
        f"PROJECT NO: {metadata.get('project_no', 'TBD')}",
        f"DATE: {datetime.now().strftime('%m/%d/%Y')}",
        f"SCALE: {metadata.get('scale_text', 'N/A')}",
        f"DRAWN BY: {metadata.get('drawn_by', 'AI')}"
    ]

    num_labels = len(labels)
    row_height = (TITLE_BLOCK_HEIGHT / PAGE_HEIGHT) / num_labels
    meta_end_x = (PAGE_WIDTH - MARGIN) / PAGE_WIDTH

    for i, label in enumerate(labels):
        row_top = tb_y_norm - (i * row_height)
        row_bottom = row_top - row_height
        row_center_y = (row_top + row_bottom) / 2

        fig.text(
            meta_start_x + 0.01, row_center_y,
            label,
            transform=fig.transFigure, fontsize=7, fontfamily='Arial', weight='bold',
            va='center'
        )

        if i < num_labels - 1:
            divider = plt.Line2D(
                [meta_start_x, meta_end_x],
                [row_bottom, row_bottom],
                transform=fig.transFigure, color='black', linewidth=0.5
            )
            fig.lines.append(divider)

    # Center area (Project Info)
    center_x = (logo_line_x + meta_start_x) / 2

    project_name = metadata.get("project_name", "DUE DILIGENCE REPORT").upper()
    exhibit_name = metadata.get("exhibit_name", "EXHIBIT - LOCATION MAP").upper()

    center_divider_y = tb_y_norm - (TITLE_BLOCK_HEIGHT / PAGE_HEIGHT) * 0.5
    center_divider = plt.Line2D(
        [logo_line_x, meta_start_x],
        [center_divider_y, center_divider_y],
        transform=fig.transFigure, color='black', linewidth=0.5
    )
    fig.lines.append(center_divider)

    fig.text(
        center_x, tb_y_norm - (TITLE_BLOCK_HEIGHT / PAGE_HEIGHT) * 0.25,
        project_name,
        transform=fig.transFigure, ha='center', va='center',
        fontsize=14, weight='bold'
    )

    fig.text(
        center_x, tb_y_norm - (TITLE_BLOCK_HEIGHT / PAGE_HEIGHT) * 0.75,
        exhibit_name,
        transform=fig.transFigure, ha='center', va='center',
        fontsize=12, weight='bold'
    )


# =============================================================================
# Legend Box
# =============================================================================
def _draw_legend_box(
    ax,
    items: List[Dict[str, Any]],
    title: str = "LEGEND",
    position: str = "upper_left"
) -> None:
    """
    Draw a legend box with multiple items including optional acreage values.

    Args:
        ax: Matplotlib axes.
        items: List of dicts with keys:
               - color: Hex color string
               - label: Text label
               - value: Optional value string (e.g., "10.5 ac (25%)")
               - style: 'fill' or 'outline' (default: 'fill')
        title: Legend title.
        position: 'upper_left' or 'lower_left'.
    """
    num_items = len(items)
    row_height = 0.032
    title_height = 0.035
    legend_h = title_height + (num_items * row_height) + 0.01
    legend_w = 0.32

    # Position
    if position == "upper_left":
        box_x, box_y = 0.0, 1.0 - legend_h
    else:
        box_x, box_y = 0.0, 0.0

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
        if style == 'line':
            # Draw horizontal line for line-based features (e.g., contours)
            line_y = y_pos
            ax.plot(
                [box_x + 0.01, box_x + 0.035],
                [line_y, line_y],
                color=item['color'],
                linewidth=item.get('linewidth', 1.5),
                transform=ax.transAxes,
                zorder=20
            )
        else:
            swatch_rect = Rectangle(
                (box_x + 0.01, y_pos - 0.01), 0.025, 0.02,
                transform=ax.transAxes,
                facecolor=item['color'] if style != 'outline' else 'none',
                edgecolor=item['color'],
                linewidth=2 if style == 'outline' else 0.5,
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
