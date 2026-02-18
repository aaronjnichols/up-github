"""USGS DEM analyzer for elevation summary stats."""

import os
from typing import Any, Dict, Optional

import numpy as np
import rasterio


def _iter_valid_values(src: rasterio.io.DatasetReader):
    """Yield valid elevation values per block window."""
    for _, window in src.block_windows(1):
        data = src.read(1, window=window, masked=True)
        if data.size == 0:
            continue
        if np.ma.is_masked(data):
            values = data.compressed()
        else:
            values = data.ravel()
        if values.size == 0:
            continue
        values = values[np.isfinite(values)]
        if values.size == 0:
            continue
        yield values


def analyze_usgs_dem(dem_data: Dict[str, Any]) -> Optional[Dict[str, Any]]:
    """
    Build elevation summary from USGS DEM mosaic file.

    Notes:
        The USGS DEM mosaic is already converted to feet during creation.
        This analysis reads the mosaic to compute stats (performance tradeoff).

    Args:
        dem_data: DEM result dictionary from the USGS service.

    Returns:
        Dict with elevation summary in feet, or None if unavailable.
    """
    if not dem_data:
        return None

    mosaic = dem_data.get("mosaic", {})
    mosaic_path = mosaic.get("output_path") or dem_data.get("mosaic_path")
    if not mosaic_path or not os.path.exists(mosaic_path):
        return None

    min_ft = None
    max_ft = None
    total = 0.0
    count = 0

    with rasterio.open(mosaic_path) as src:
        for values in _iter_valid_values(src):
            window_min = float(values.min())
            window_max = float(values.max())
            if min_ft is None or window_min < min_ft:
                min_ft = window_min
            if max_ft is None or window_max > max_ft:
                max_ft = window_max
            total += float(values.sum())
            count += int(values.size)

    if count == 0 or min_ft is None or max_ft is None:
        return None

    mean_ft = total / count

    return {
        "min_ft": round(min_ft, 1),
        "max_ft": round(max_ft, 1),
        "mean_ft": round(mean_ft, 1),
    }
