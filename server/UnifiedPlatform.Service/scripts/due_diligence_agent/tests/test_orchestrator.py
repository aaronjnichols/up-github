"""
Tests for orchestrator pipeline behavior and CLI handling.
"""

import json
import os

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent import orchestrator


def _make_aoi_gdf() -> gpd.GeoDataFrame:
    return gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")


def test_normalize_fema_layers_handles_strings_and_lists():
    assert orchestrator._normalize_fema_layers(None) is None
    assert orchestrator._normalize_fema_layers("") is None
    assert orchestrator._normalize_fema_layers(" , ") is None
    assert orchestrator._normalize_fema_layers("A, B ,C") == ["A", "B", "C"]
    assert orchestrator._normalize_fema_layers(["A", " ", None, "B", "A"]) == ["A", "B"]


def test_get_capabilities_has_expected_sections():
    caps = orchestrator.get_capabilities()
    assert "datasets" in caps
    assert "exhibits" in caps
    assert "metadata" in caps
    assert caps["metadata"]["ProjectName"]["type"] == "str"


def test_run_pipeline_records_failure_and_writes_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    monkeypatch.setattr(orchestrator, "validate_aoi", lambda *_: aoi_gdf)
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})

    def _raise_noaa(*args, **kwargs):
        raise RuntimeError("NOAA down")

    monkeypatch.setattr(orchestrator, "download_noaa_atlas14", _raise_noaa)

    results = orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=True,
        include_dem=False,
        include_nwi=False,
        include_roads=False,
        include_ssurgo=False,
        include_endangered_species=False,
        generate_vicinity_map=False,
        generate_location_map=False,
        generate_soils_exhibit=False,
        generate_wetlands_exhibit=False,
        generate_fema_exhibit=False,
        generate_fema_flood_zones_exhibit=False,
        generate_contour_exhibit=False,
        generate_endangered_species_exhibit=False,
        generate_report=False,
        write_manifest=True
    )

    assert results == {"location": {"city": "Test", "source": "unit"}}
    manifest_path = os.path.join(str(tmp_path), "manifest.json")
    assert os.path.exists(manifest_path)

    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    error_steps = [err["step"] for err in manifest["errors"]]
    assert "noaa" in error_steps
    assert manifest["success"] is False


def test_main_returns_failure_on_config_error(monkeypatch):
    import sys

    monkeypatch.setattr(orchestrator, "parse_config_file", lambda *_: (_ for _ in ()).throw(ValueError("bad")))
    monkeypatch.setattr(orchestrator, "run_pipeline", lambda *args, **kwargs: {})
    monkeypatch.setattr(sys, "argv", ["prog", "--config", "bad.json", "--json"])

    exit_code = orchestrator.main()
    assert exit_code == orchestrator.EXIT_TOTAL_FAILURE
