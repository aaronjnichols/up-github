"""Tests for the Annual NLCD analyzer and summary writers."""

import json
import os

import geopandas as gpd
import pytest
import rasterio
from rasterio.mask import mask
from shapely.geometry import shape

from due_diligence_agent.analyzers.nlcd_analyzer import analyze_nlcd_land_cover
from due_diligence_agent.utils.nlcd import NLCD_NODATA, write_nlcd_summary_outputs


def _fixture_dir() -> str:
    return os.path.join(os.path.dirname(__file__), "data", "nlcd")


def _fixture_raster_path() -> str:
    return os.path.join(_fixture_dir(), "nlcd_fixture_2024.tif")


def _load_cases():
    with open(os.path.join(_fixture_dir(), "aoi_cases.json"), "r", encoding="utf-8") as file_handle:
        payload = json.load(file_handle)
    return payload["crs"], payload["cases"]


def _load_expected():
    with open(os.path.join(_fixture_dir(), "expected_summaries.json"), "r", encoding="utf-8") as file_handle:
        return json.load(file_handle)


def _write_case_clip(tmp_path, case_name: str) -> str:
    crs, cases = _load_cases()
    geometry = shape(cases[case_name]["geometry"])
    clip_path = os.path.join(str(tmp_path), f"{case_name}.tif")

    with rasterio.open(_fixture_raster_path()) as source:
        clipped_array, clipped_transform = mask(
            source,
            [geometry.__geo_interface__],
            crop=True,
            nodata=NLCD_NODATA,
            filled=True,
        )
        metadata = source.meta.copy()
        metadata.update(
            {
                "height": clipped_array.shape[1],
                "width": clipped_array.shape[2],
                "transform": clipped_transform,
                "compress": "lzw",
            }
        )

    with rasterio.open(clip_path, "w", **metadata) as destination:
        destination.write(clipped_array)
        destination.update_tags(year="2024")

    return clip_path


@pytest.mark.parametrize(
    "case_name",
    [
        "urban_infill",
        "agricultural",
        "forest_open_space",
        "wetland_adjacent",
        "multipart",
        "donut_hole",
        "very_small",
        "seam_edge",
    ],
)
def test_analyze_nlcd_land_cover_matches_golden_summary(tmp_path, case_name):
    clip_path = _write_case_clip(tmp_path, case_name)
    expected = _load_expected()[case_name]

    result = analyze_nlcd_land_cover(clip_path, year=2024)

    assert result == expected


def test_analyze_nlcd_land_cover_prefers_lower_code_on_tie(tmp_path):
    clip_path = _write_case_clip(tmp_path, "multipart")

    result = analyze_nlcd_land_cover(clip_path, year=2024)

    assert result["dominant_class"]["code"] == 21
    assert result["classes"][0]["code"] == 21
    assert result["classes"][1]["code"] == 82


def test_analyze_nlcd_land_cover_missing_file_raises(tmp_path):
    with pytest.raises(FileNotFoundError):
        analyze_nlcd_land_cover(os.path.join(str(tmp_path), "missing.tif"), year=2024)


def test_write_nlcd_summary_outputs_writes_json_and_csv(tmp_path):
    summary = _load_expected()["urban_infill"]

    output_paths = write_nlcd_summary_outputs(summary, str(tmp_path), 2024)

    assert os.path.exists(output_paths["summary_json_path"])
    assert os.path.exists(output_paths["summary_csv_path"])

    with open(output_paths["summary_json_path"], "r", encoding="utf-8") as file_handle:
        loaded_json = json.load(file_handle)
    assert loaded_json == summary

    with open(output_paths["summary_csv_path"], "r", encoding="utf-8") as file_handle:
        csv_lines = file_handle.read().strip().splitlines()
    assert csv_lines[0] == "code,label,acres,pct"
    assert len(csv_lines) == 2
