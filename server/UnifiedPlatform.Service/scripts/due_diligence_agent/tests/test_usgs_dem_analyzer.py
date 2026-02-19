"""
Tests for USGS DEM analyzer.
"""

import os

import numpy as np
import rasterio
from rasterio.transform import from_origin

from due_diligence_agent.analyzers import usgs_dem_analyzer


def _write_dem(path: str) -> None:
    data = np.array([[1.0, 2.0], [3.0, 4.0]], dtype=np.float32)
    transform = from_origin(0, 2, 1, 1)
    with rasterio.open(
        path,
        "w",
        driver="GTiff",
        height=data.shape[0],
        width=data.shape[1],
        count=1,
        dtype=data.dtype,
        crs="EPSG:3857",
        transform=transform,
    ) as dst:
        dst.write(data, 1)


def test_analyze_usgs_dem_reads_stats(tmp_path):
    dem_path = os.path.join(str(tmp_path), "dem.tif")
    _write_dem(dem_path)

    result = usgs_dem_analyzer.analyze_usgs_dem(
        {"mosaic": {"output_path": dem_path}}
    )

    assert result == {"min_ft": 1.0, "max_ft": 4.0, "mean_ft": 2.5}


def test_analyze_usgs_dem_missing_file_returns_none():
    result = usgs_dem_analyzer.analyze_usgs_dem(
        {"mosaic": {"output_path": "missing.tif"}}
    )
    assert result is None
