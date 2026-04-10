"""Opt-in live smoke tests for the Annual NLCD upstream service."""

import os

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.analyzers.nlcd_analyzer import analyze_nlcd_land_cover
from due_diligence_agent.services.nlcd import download_nlcd_land_cover

pytestmark = [
    pytest.mark.live,
    pytest.mark.skipif(
        os.getenv("RUN_NLCD_LIVE_TESTS") != "1",
        reason="Set RUN_NLCD_LIVE_TESTS=1 to enable live Annual NLCD smoke tests.",
    ),
]


def _write_live_aoi(tmp_path) -> str:
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(-111.95, 33.40, -111.92, 33.43)], crs="EPSG:4326")
    aoi_path = os.path.join(str(tmp_path), "live_aoi.gpkg")
    aoi_gdf.to_file(aoi_path, driver="GPKG", layer="aoi")
    return aoi_path


def test_live_nlcd_download_supports_latest_year_2024(tmp_path):
    aoi_path = _write_live_aoi(tmp_path)

    result = download_nlcd_land_cover(
        aoi_path=aoi_path,
        output_dir=os.path.join(str(tmp_path), "nlcd"),
        year=2024,
        cache_source_raster=False,
    )

    assert result["status"] == "ok"
    assert os.path.exists(result["nlcd_path"])

    summary = analyze_nlcd_land_cover(result["nlcd_path"], year=2024)
    assert summary["status"] == "ok"
    assert summary["pixel_count"] > 0


def test_live_nlcd_download_produces_clipped_raster(tmp_path):
    aoi_path = _write_live_aoi(tmp_path)

    result = download_nlcd_land_cover(
        aoi_path=aoi_path,
        output_dir=os.path.join(str(tmp_path), "nlcd"),
        year=2024,
        cache_source_raster=True,
    )

    assert result["status"] == "ok"
    assert os.path.exists(result["nlcd_path"])
    assert os.path.exists(result["source_raster_path"])
