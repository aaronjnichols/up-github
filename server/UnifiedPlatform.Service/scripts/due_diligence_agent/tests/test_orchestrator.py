"""
Tests for orchestrator pipeline behavior and CLI handling.
"""

import json
import os
import sys

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent import orchestrator
from due_diligence_agent.utils.config import ParsedConfig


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


def test_coerce_bool_handles_portal_string_values():
    assert orchestrator._coerce_bool(True) is True
    assert orchestrator._coerce_bool(False) is False
    assert orchestrator._coerce_bool("true") is True
    assert orchestrator._coerce_bool("false") is False
    assert orchestrator._coerce_bool("1") is True
    assert orchestrator._coerce_bool("0") is False
    assert orchestrator._coerce_bool(None, default=True) is True


def test_run_pipeline_records_failure_and_writes_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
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
    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    assert os.path.exists(manifest_path)
    assert os.path.exists(os.path.join(str(tmp_path), "logs", "analysis_results.json"))

    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    error_steps = [err["step"] for err in manifest["errors"]]
    assert "noaa" in error_steps
    assert manifest["success"] is False


def test_run_pipeline_uses_normalized_aoi_path_for_downstream_steps(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    normalized_path = os.path.join(str(tmp_path), "aoi", "normalized_aoi.shp")
    captured = {}

    monkeypatch.setattr(
        orchestrator,
        "normalize_aoi_path",
        lambda *args, **kwargs: (normalized_path, aoi_gdf, True),
    )
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})

    def _capture_noaa(aoi_path, output_dir):
        captured["aoi_path"] = aoi_path
        captured["output_dir"] = output_dir
        return {"excel_path": os.path.join(output_dir, "atlas14.xlsx")}

    monkeypatch.setattr(orchestrator, "download_noaa_atlas14", _capture_noaa)

    orchestrator.run_pipeline(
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
        write_manifest=True,
    )

    assert captured["aoi_path"] == normalized_path


def test_run_pipeline_normalizes_kml_aoi_for_downstream_steps(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    normalized_path = os.path.join(str(tmp_path), "aoi", "normalized_aoi.shp")
    captured = {}

    monkeypatch.setattr(
        orchestrator,
        "normalize_aoi_path",
        lambda aoi_path, *_: (normalized_path, aoi_gdf, False),
    )
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})

    def _capture_noaa(aoi_path, output_dir):
        captured["aoi_path"] = aoi_path
        captured["output_dir"] = output_dir
        return {"excel_path": os.path.join(output_dir, "atlas14.xlsx")}

    monkeypatch.setattr(orchestrator, "download_noaa_atlas14", _capture_noaa)

    orchestrator.run_pipeline(
        aoi_path="site.kml",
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
        write_manifest=True,
    )

    assert captured["aoi_path"] == normalized_path


def test_run_pipeline_extracts_zip_aoi_before_normalization(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    extracted_path = os.path.join(str(tmp_path), "aoi", "site.shp")
    captured = {}

    def _extract(zip_path, extract_dir):
        captured["zip_path"] = zip_path
        captured["extract_dir"] = extract_dir
        return extracted_path

    def _normalize(aoi_path, *_):
        captured["normalized_input_path"] = aoi_path
        return aoi_path, aoi_gdf, False

    def _capture_noaa(aoi_path, output_dir):
        captured["downstream_aoi_path"] = aoi_path
        captured["output_dir"] = output_dir
        return {"excel_path": os.path.join(output_dir, "atlas14.xlsx")}

    monkeypatch.setattr(orchestrator, "_extract_aoi_zip", _extract)
    monkeypatch.setattr(orchestrator, "normalize_aoi_path", _normalize)
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(orchestrator, "download_noaa_atlas14", _capture_noaa)

    orchestrator.run_pipeline(
        aoi_path="site.zip",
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
        write_manifest=True,
    )

    assert captured["zip_path"] == "site.zip"
    assert captured["normalized_input_path"] == extracted_path
    assert captured["downstream_aoi_path"] == extracted_path


def test_main_returns_failure_on_config_error(monkeypatch):
    monkeypatch.setattr(orchestrator, "parse_config_file", lambda *_: (_ for _ in ()).throw(ValueError("bad")))
    monkeypatch.setattr(orchestrator, "run_pipeline", lambda *args, **kwargs: {})
    monkeypatch.setattr(sys, "argv", ["prog", "--config", "bad.json", "--json"])

    exit_code = orchestrator.main()
    assert exit_code == orchestrator.EXIT_TOTAL_FAILURE


def test_run_pipeline_records_ssurgo_no_data_in_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(
        orchestrator,
        "download_ssurgo_data",
        lambda *args, **kwargs: {
            "soils_path": None,
            "feature_count": 0,
            "map_unit_count": 0,
            "total_acres": 0.0,
            "bbox": (0, 0, 1, 1),
            "hsg_summary": {},
            "map_units": [],
            "drainage_summary": {},
        },
    )

    orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=False,
        include_dem=False,
        include_nwi=False,
        include_roads=False,
        include_ssurgo=True,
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
        write_manifest=True,
    )

    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    ssurgo_entries = [entry for entry in manifest["files"] if entry["id"] == "ssurgo"]
    assert len(ssurgo_entries) == 1
    assert ssurgo_entries[0]["success"] is True
    assert ssurgo_entries[0]["metadata"]["no_data"] is True


def test_main_accepts_singular_critical_habitat_dataset_code(monkeypatch):
    parsed_config = ParsedConfig(
        aoi_path="dummy.shp",
        output_dir="output",
        datasets={"USFWS_CRITICAL_HABITAT": (True, {})},
        exhibits={},
        global_options={"scale": None, "report": orchestrator.get_default_report_options()},
        metadata={},
    )
    captured = {}

    monkeypatch.setattr(orchestrator, "parse_config_file", lambda *_: parsed_config)
    monkeypatch.setattr(orchestrator, "merge_metadata", lambda metadata: metadata)

    def _capture_run_pipeline(*args, **kwargs):
        captured.update(kwargs)
        return {}

    monkeypatch.setattr(orchestrator, "run_pipeline", _capture_run_pipeline)
    monkeypatch.setattr(sys, "argv", ["prog", "--config", "ok.json"])

    exit_code = orchestrator.main()

    assert exit_code == orchestrator.EXIT_SUCCESS
    assert captured["include_endangered_species"] is True


def test_main_maps_nlcd_dataset_and_exhibit_config(monkeypatch):
    parsed_config = ParsedConfig(
        aoi_path="dummy.shp",
        output_dir="output",
        datasets={"NLCD_LAND_COVER": (True, {"YEAR": 2023, "CACHE_SOURCE_RASTER": False})},
        exhibits={"NLCD_LAND_COVER_MAP": (True, {})},
        global_options={"scale": None, "report": orchestrator.get_default_report_options()},
        metadata={},
    )
    captured = {}

    monkeypatch.setattr(orchestrator, "parse_config_file", lambda *_: parsed_config)
    monkeypatch.setattr(orchestrator, "merge_metadata", lambda metadata: metadata)

    def _capture_run_pipeline(*args, **kwargs):
        captured.update(kwargs)
        return {}

    monkeypatch.setattr(orchestrator, "run_pipeline", _capture_run_pipeline)
    monkeypatch.setattr(sys, "argv", ["prog", "--config", "ok.json"])

    exit_code = orchestrator.main()

    assert exit_code == orchestrator.EXIT_SUCCESS
    assert captured["include_nlcd"] is True
    assert captured["nlcd_year"] == 2023
    assert captured["nlcd_cache_source_raster"] is False
    assert captured["generate_nlcd_exhibit"] is True


def test_run_pipeline_records_endangered_species_shapefile_in_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    habitat_path = os.path.join(str(tmp_path), "endangered_species", "critical_habitat.shp")

    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(
        orchestrator,
        "download_endangered_species_data",
        lambda *args, **kwargs: {
            "habitat_path": habitat_path,
            "feature_count": 1,
            "species_list": ["Bog Turtle"],
            "total_acres": 1.0,
            "bbox": (0, 0, 1, 1),
        },
    )
    monkeypatch.setattr(
        orchestrator,
        "analyze_critical_habitat",
        lambda *args, **kwargs: {
            "summary": {"total_acres": 1.0, "total_pct": 5.0, "species_count": 1},
            "species": [{"common_name": "Bog Turtle", "listing_status": "Endangered", "acres": 1.0, "pct": 5.0}],
        },
    )

    orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=False,
        include_dem=False,
        include_nwi=False,
        include_roads=False,
        include_ssurgo=False,
        include_endangered_species=True,
        generate_vicinity_map=False,
        generate_location_map=False,
        generate_soils_exhibit=False,
        generate_wetlands_exhibit=False,
        generate_fema_exhibit=False,
        generate_fema_flood_zones_exhibit=False,
        generate_contour_exhibit=False,
        generate_endangered_species_exhibit=False,
        generate_report=False,
        write_manifest=True,
    )

    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    es_entries = [entry for entry in manifest["files"] if entry["id"] == "endangered_species"]
    assert len(es_entries) == 1
    assert es_entries[0]["path"] == habitat_path
    assert es_entries[0]["format"] == "shp"


def test_run_pipeline_records_endangered_species_no_data_as_shapefile_format(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()

    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(
        orchestrator,
        "download_endangered_species_data",
        lambda *args, **kwargs: {
            "habitat_path": None,
            "feature_count": 0,
            "species_list": [],
            "total_acres": 0.0,
            "bbox": (0, 0, 1, 1),
        },
    )

    orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=False,
        include_dem=False,
        include_nwi=False,
        include_roads=False,
        include_ssurgo=False,
        include_endangered_species=True,
        generate_vicinity_map=False,
        generate_location_map=False,
        generate_soils_exhibit=False,
        generate_wetlands_exhibit=False,
        generate_fema_exhibit=False,
        generate_fema_flood_zones_exhibit=False,
        generate_contour_exhibit=False,
        generate_endangered_species_exhibit=False,
        generate_report=False,
        write_manifest=True,
    )

    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    es_entries = [entry for entry in manifest["files"] if entry["id"] == "endangered_species"]
    assert len(es_entries) == 1
    assert es_entries[0]["format"] == "shp"
    assert es_entries[0]["success"] is True
    assert es_entries[0]["metadata"]["no_data"] is True


def test_run_pipeline_records_nlcd_outputs_in_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    nlcd_path = os.path.join(str(tmp_path), "nlcd", "nlcd_land_cover_2024.tif")
    summary_json_path = os.path.join(str(tmp_path), "nlcd", "nlcd_land_cover_2024_summary.json")
    summary_csv_path = os.path.join(str(tmp_path), "nlcd", "nlcd_land_cover_2024_summary.csv")

    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(
        orchestrator,
        "download_nlcd_land_cover",
        lambda *args, **kwargs: {
            "status": "ok",
            "year": 2024,
            "nlcd_path": nlcd_path,
            "source_raster_path": None,
        },
    )
    monkeypatch.setattr(
        orchestrator,
        "analyze_nlcd_land_cover",
        lambda *args, **kwargs: {
            "status": "ok",
            "dataset": "Annual NLCD CONUS Collection 1.1 Land Cover",
            "collection_version": "1.1",
            "year": 2024,
            "pixel_count": 4,
            "classified_acres": 0.89,
            "unclassified_acres": 0.0,
            "dominant_class": {"code": 21, "label": "Developed, Open Space", "acres": 0.44, "pct": 50.0},
            "classes": [{"code": 21, "label": "Developed, Open Space", "acres": 0.44, "pct": 50.0}],
        },
    )

    def _write_summary(summary, output_dir, year):
        os.makedirs(output_dir, exist_ok=True)
        with open(summary_json_path, "w", encoding="utf-8") as file_handle:
            json.dump(summary, file_handle)
        with open(summary_csv_path, "w", encoding="utf-8") as file_handle:
            file_handle.write("code,label,acres,pct\n21,Developed,0.44,50.0\n")
        return {
            "summary_json_path": summary_json_path,
            "summary_csv_path": summary_csv_path,
        }

    monkeypatch.setattr(orchestrator, "write_nlcd_summary_outputs", _write_summary)

    orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=False,
        include_dem=False,
        include_nwi=False,
        include_nlcd=True,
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
        generate_nlcd_exhibit=False,
        generate_endangered_species_exhibit=False,
        generate_report=False,
        write_manifest=True,
    )

    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    with open(manifest_path, "r", encoding="utf-8") as file_handle:
        manifest = json.load(file_handle)

    nlcd_dataset_entries = [entry for entry in manifest["files"] if entry["id"] == "nlcd_land_cover"]
    assert len(nlcd_dataset_entries) == 1
    assert nlcd_dataset_entries[0]["path"] == nlcd_path
    assert nlcd_dataset_entries[0]["format"] == "tif"

    analysis_entries = [entry for entry in manifest["files"] if entry["id"] == "nlcd_analysis"]
    csv_entries = [entry for entry in manifest["files"] if entry["id"] == "nlcd_analysis_csv"]
    assert len(analysis_entries) == 1
    assert analysis_entries[0]["path"] == summary_json_path
    assert len(csv_entries) == 1
    assert csv_entries[0]["path"] == summary_csv_path


def test_run_pipeline_records_nlcd_unsupported_coverage_in_manifest(tmp_path, monkeypatch):
    aoi_gdf = _make_aoi_gdf()
    summary_json_path = os.path.join(str(tmp_path), "nlcd", "nlcd_land_cover_2024_summary.json")
    summary_csv_path = os.path.join(str(tmp_path), "nlcd", "nlcd_land_cover_2024_summary.csv")

    monkeypatch.setattr(orchestrator, "normalize_aoi_path", lambda *args, **kwargs: ("dummy.shp", aoi_gdf, False))
    monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
    monkeypatch.setattr(
        orchestrator,
        "download_nlcd_land_cover",
        lambda *args, **kwargs: {
            "status": "unsupported_coverage",
            "year": 2024,
            "nlcd_path": None,
            "source_raster_path": None,
            "message": "Unsupported coverage",
            "analysis_seed": {
                "status": "unsupported_coverage",
                "dataset": "Annual NLCD CONUS Collection 1.1 Land Cover",
                "collection_version": "1.1",
                "year": 2024,
                "pixel_count": 0,
                "classified_acres": 0.0,
                "unclassified_acres": 0.0,
                "dominant_class": None,
                "classes": [],
                "message": "Unsupported coverage",
            },
        },
    )

    def _write_summary(summary, output_dir, year):
        os.makedirs(output_dir, exist_ok=True)
        with open(summary_json_path, "w", encoding="utf-8") as file_handle:
            json.dump(summary, file_handle)
        with open(summary_csv_path, "w", encoding="utf-8") as file_handle:
            file_handle.write("code,label,acres,pct\n")
        return {
            "summary_json_path": summary_json_path,
            "summary_csv_path": summary_csv_path,
        }

    monkeypatch.setattr(orchestrator, "write_nlcd_summary_outputs", _write_summary)

    orchestrator.run_pipeline(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_plss=False,
        include_fema=False,
        include_noaa=False,
        include_dem=False,
        include_nwi=False,
        include_nlcd=True,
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
        generate_nlcd_exhibit=False,
        generate_endangered_species_exhibit=False,
        generate_report=False,
        write_manifest=True,
    )

    manifest_path = os.path.join(str(tmp_path), "logs", "manifest.json")
    with open(manifest_path, "r", encoding="utf-8") as file_handle:
        manifest = json.load(file_handle)

    nlcd_dataset_entries = [entry for entry in manifest["files"] if entry["id"] == "nlcd_land_cover"]
    assert len(nlcd_dataset_entries) == 1
    assert nlcd_dataset_entries[0]["success"] is True
    assert nlcd_dataset_entries[0]["metadata"]["status"] == "unsupported_coverage"
