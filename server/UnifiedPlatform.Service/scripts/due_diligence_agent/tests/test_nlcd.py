"""Tests for the Annual NLCD land-cover service."""

import json
import os
import shutil

import geopandas as gpd
import pytest
import rasterio
from shapely.geometry import shape, box

from due_diligence_agent.analyzers.nlcd_analyzer import analyze_nlcd_land_cover
from due_diligence_agent.services import nlcd
from due_diligence_agent.utils.nlcd import NLCD_UNSUPPORTED_MESSAGE, load_nlcd_fixture_lookup


def _fixture_dir() -> str:
    return os.path.join(os.path.dirname(__file__), "data", "nlcd")


def _fixture_raster_path() -> str:
    return os.path.join(_fixture_dir(), "nlcd_fixture_2024.tif")


def _load_case(case_name: str):
    with open(os.path.join(_fixture_dir(), "aoi_cases.json"), "r", encoding="utf-8") as file_handle:
        payload = json.load(file_handle)
    geometry = shape(payload["cases"][case_name]["geometry"])
    return gpd.GeoDataFrame(geometry=[geometry], crs=payload["crs"])


def _write_aoi(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="GPKG", layer="aoi")
    return path


class _FakeResponse:
    def __init__(self, content: bytes, url: str):
        self.content = content
        self.headers = {"Content-Type": "image/tiff"}
        self.url = url
        self.status_code = 200
        self.text = ""

    def raise_for_status(self) -> None:
        return None


def test_download_wcs_subset_uses_expected_request_params(tmp_path, monkeypatch):
    aoi_gdf = _load_case("urban_infill")
    output_path = os.path.join(str(tmp_path), "subset.tif")
    captured = {}

    with open(_fixture_raster_path(), "rb") as file_handle:
        raster_bytes = file_handle.read()

    def _fake_get(url, params, timeout):
        captured["url"] = url
        captured["params"] = params
        captured["timeout"] = timeout
        return _FakeResponse(raster_bytes, f"{url}?year={params['time']}")

    monkeypatch.setattr(nlcd.requests, "get", _fake_get)

    request_info = nlcd._download_wcs_subset(aoi_gdf, output_path, 2024)

    assert os.path.exists(output_path)
    assert captured["url"] == nlcd.NLCD_WCS_URL
    assert captured["params"]["coverage"] == nlcd.NLCD_WCS_COVERAGE
    assert captured["params"]["time"] == "2024-01-01T00:00:00.000Z"
    assert captured["params"]["format"] == "GeoTIFF"
    assert request_info["request_url"].endswith("2024-01-01T00:00:00.000Z")


def test_download_nlcd_land_cover_clips_fixture_and_keeps_source_subset(tmp_path, monkeypatch):
    aoi_path = _write_aoi(_load_case("urban_infill"), os.path.join(str(tmp_path), "urban_infill.gpkg"))

    def _copy_fixture(aoi_gdf, output_path, year):
        shutil.copyfile(_fixture_raster_path(), output_path)
        return {"bbox": (-1, -1, 1, 1), "width": 2, "height": 2, "request_url": "fixture://nlcd"}

    monkeypatch.setattr(nlcd, "_download_wcs_subset", _copy_fixture)

    result = nlcd.download_nlcd_land_cover(
        aoi_path=aoi_path,
        output_dir=os.path.join(str(tmp_path), "nlcd"),
        year=2024,
        cache_source_raster=True,
    )

    assert result["status"] == "ok"
    assert os.path.exists(result["nlcd_path"])
    assert os.path.exists(result["source_raster_path"])

    summary = analyze_nlcd_land_cover(result["nlcd_path"], year=2024)
    assert summary["pixel_count"] == 4
    assert summary["dominant_class"]["code"] == 21

    with rasterio.open(result["nlcd_path"]) as dataset:
        assert dataset.width == 2
        assert dataset.height >= 2


def test_download_nlcd_land_cover_discards_source_subset_when_cache_disabled(tmp_path, monkeypatch):
    aoi_path = _write_aoi(_load_case("agricultural"), os.path.join(str(tmp_path), "agricultural.gpkg"))

    def _copy_fixture(aoi_gdf, output_path, year):
        shutil.copyfile(_fixture_raster_path(), output_path)
        return {"bbox": (-1, -1, 1, 1), "width": 2, "height": 2, "request_url": "fixture://nlcd"}

    monkeypatch.setattr(nlcd, "_download_wcs_subset", _copy_fixture)

    result = nlcd.download_nlcd_land_cover(
        aoi_path=aoi_path,
        output_dir=os.path.join(str(tmp_path), "nlcd"),
        year=2024,
        cache_source_raster=False,
    )

    assert result["status"] == "ok"
    assert result["source_raster_path"] is None
    assert os.path.exists(result["nlcd_path"])


def test_download_nlcd_land_cover_returns_unsupported_for_non_conus(tmp_path):
    alaska_gdf = gpd.GeoDataFrame(geometry=[box(-151.0, 60.0, -150.9, 60.1)], crs="EPSG:4326")
    aoi_path = _write_aoi(alaska_gdf, os.path.join(str(tmp_path), "alaska.gpkg"))

    result = nlcd.download_nlcd_land_cover(
        aoi_path=aoi_path,
        output_dir=os.path.join(str(tmp_path), "nlcd"),
        year=2024,
        cache_source_raster=True,
    )

    assert result["status"] == "unsupported_coverage"
    assert result["message"] == NLCD_UNSUPPORTED_MESSAGE
    assert result["nlcd_path"] is None


def test_runtime_lookup_matches_checked_in_fixture_lookup():
    with open(os.path.join(_fixture_dir(), "class_lookup.json"), "r", encoding="utf-8") as file_handle:
        fixture_lookup = json.load(file_handle)

    assert fixture_lookup == load_nlcd_fixture_lookup()
