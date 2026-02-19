"""Filename parsing utilities for USGS DEM tiles."""

import re
from typing import List, Optional, Tuple


def _parse_tile_coords_raw(filename: str) -> Optional[Tuple[int, int]]:
    """
    Extract raw coordinate values from OPR tile filename.

    Args:
        filename: Tile filename (e.g., USGS_OPR_...w0366n3737.tif).

    Returns:
        Tuple of raw (w_value, n_value) from filename, or None if not parseable.
    """
    match = re.search(r"w(\d{4})n(\d{4})", filename.lower())
    if match:
        return (int(match.group(1)), int(match.group(2)))
    return None


def _parse_tile_coords(
    filename: str,
    easting_scale: int = 1000,
    northing_scale: int = 1000,
) -> Optional[Tuple[int, int]]:
    """
    Extract coordinates from OPR tile filename with configurable scale.

    Args:
        filename: Tile filename (e.g., USGS_OPR_...w0366n3737.tif).
        easting_scale: Multiplier for easting value (default 1000 = 1km).
        northing_scale: Multiplier for northing value (default 1000 = 1km).

    Returns:
        Tuple of (easting, northing) in meters, or None if not parseable.
    """
    # Pattern 1: w####n#### (scale-based)
    raw = _parse_tile_coords_raw(filename)
    if raw:
        return (raw[0] * easting_scale, raw[1] * northing_scale)

    # Pattern 2: trailing numeric easting/northing pairs (meters)
    match = re.search(
        r"(?:_|-)(\d{4,7})(?:_|-)(\d{4,7})\.(?:tif|tiff|laz|las)$",
        filename.lower(),
    )
    if match:
        return (int(match.group(1)), int(match.group(2)))

    # Pattern 3: trailing compact coordinate string (e.g., 034000381900)
    match = re.search(r"(\d{10,12})\.(?:tif|tiff|laz|las)$", filename.lower())
    if match:
        digits = match.group(1)
        half = len(digits) // 2
        easting = int(digits[:half])
        northing = int(digits[half:])
        # Heuristic: scale up if values look like 10m units
        if easting < 100000 and northing < 1000000:
            easting *= 10
            northing *= 10
        return (easting, northing)

    return None


def _infer_tile_size_from_coords(coords: List[Tuple[int, int]]) -> Optional[float]:
    """
    Infer tile size from coordinate deltas.

    Args:
        coords: List of (easting, northing) coordinate pairs.

    Returns:
        Inferred tile size or None if not enough data.
    """
    if not coords:
        return None

    eastings = sorted(set(coord[0] for coord in coords))
    northings = sorted(set(coord[1] for coord in coords))

    e_diffs = [eastings[i + 1] - eastings[i] for i in range(len(eastings) - 1)]
    n_diffs = [northings[i + 1] - northings[i] for i in range(len(northings) - 1)]
    diffs = [d for d in e_diffs + n_diffs if d > 0]

    if not diffs:
        return None

    return float(sorted(diffs)[0])
