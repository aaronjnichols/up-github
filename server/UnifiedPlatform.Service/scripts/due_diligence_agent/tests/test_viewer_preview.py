"""Tests for AOI preview and viewer manifest generation."""

import json
import os
import sys

import geopandas as gpd
import numpy as np
import rasterio
from rasterio.transform import from_origin
from shapely.geometry import LineString, box, mapping

from due_diligence_agent.cli import preview_aoi
from due_diligence_agent.utils.manifest import ManifestWriter


def _write_gpkg(gdf: gpd.GeoDataFrame, path: str) -> str:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    gdf.to_file(path, driver="GPKG", layer="data")
    return path


def _write_dem(path: str) -> str:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = np.arange(1, 10, dtype=np.float32).reshape(3, 3)
    transform = from_origin(0, 3, 1, 1)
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
    return path


def _write_geojson_geometry(path: str, geometry, properties=None) -> str:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    feature = {
        "type": "Feature",
        "properties": properties or {},
        "geometry": mapping(geometry),
    }
    with open(path, "w", encoding="utf-8") as f:
        json.dump({"type": "FeatureCollection", "features": [feature]}, f, indent=2)
    return path


def _create_source_bundle(source_dir: str) -> str:
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    aoi_path = _write_gpkg(aoi_gdf, os.path.join(source_dir, "aoi.gpkg"))

    fema_gdf = gpd.GeoDataFrame(
        {"FLD_ZONE": ["AE", "X"], "ZONE_SUBTY": ["", "FLOODWAY"]},
        geometry=[box(0, 0, 0.6, 0.6), box(0.4, 0.4, 0.9, 0.9)],
        crs="EPSG:4326",
    )
    _write_gpkg(fema_gdf, os.path.join(source_dir, "fema", "flood_hazard_zones.gpkg"))

    wetlands_gdf = gpd.GeoDataFrame(
        {"WETLAND_TYPE": ["Riverine"]},
        geometry=[box(0.1, 0.1, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    _write_gpkg(wetlands_gdf, os.path.join(source_dir, "nwi", "nwi_wetlands.gpkg"))

    soils_gdf = gpd.GeoDataFrame(
        {"hsg": ["A"]},
        geometry=[box(0.2, 0.2, 0.7, 0.7)],
        crs="EPSG:4326",
    )
    _write_gpkg(soils_gdf, os.path.join(source_dir, "ssurgo", "ssurgo_soils.gpkg"))

    roads_gdf = gpd.GeoDataFrame(
        {"RTTYP": ["I"], "FULLNAME": ["I-10"], "MTFCC": ["S1100"]},
        geometry=[LineString([(0, 0.2), (1, 0.2)])],
        crs="EPSG:4326",
    )
    _write_gpkg(roads_gdf, os.path.join(source_dir, "roads", "roads.gpkg"))

    habitat_gdf = gpd.GeoDataFrame(
        {"LISTING_ST": ["Endangered"], "COMNAME": ["Bog Turtle"]},
        geometry=[box(0.3, 0.3, 0.8, 0.8)],
        crs="EPSG:4326",
    )
    _write_gpkg(habitat_gdf, os.path.join(source_dir, "endangered_species", "critical_habitat.gpkg"))

    _write_dem(os.path.join(source_dir, "dem", "opr_dem_mosaic_feet.tif"))

    writer = ManifestWriter(source_dir, aoi_path)
    writer.add_dataset_entry("fema", os.path.join(source_dir, "fema", "flood_hazard_zones.gpkg"), "gpkg", metadata={"layer": "Flood Hazard Zones"})
    writer.add_dataset_entry("nwi", os.path.join(source_dir, "nwi", "nwi_wetlands.gpkg"), "gpkg")
    writer.add_dataset_entry("ssurgo", os.path.join(source_dir, "ssurgo", "ssurgo_soils.gpkg"), "gpkg")
    writer.add_dataset_entry("roads", os.path.join(source_dir, "roads", "roads.gpkg"), "gpkg")
    writer.add_dataset_entry("endangered_species", os.path.join(source_dir, "endangered_species", "critical_habitat.gpkg"), "gpkg")
    writer.add_dataset_entry("dem", os.path.join(source_dir, "dem", "opr_dem_mosaic_feet.tif"), "tif")
    writer.write()

    analysis_results = {
        "fema": {
            "zones": [
                {"zone_code": "AE", "acres": 1.0, "pct": 25.0},
                {"zone_code": "FLOODWAY", "acres": 0.5, "pct": 12.5},
            ]
        },
        "wetlands": {
            "types": [
                {"wetland_type": "Riverine", "acres": 0.4, "pct": 10.0},
            ]
        },
        "soils": {
            "hsg_summary": {
                "A": {"acres": 1.2, "pct": 30.0},
            }
        },
        "endangered_species": {
            "species": [
                {"common_name": "Bog Turtle", "listing_status": "Endangered", "acres": 0.2, "pct": 5.0},
            ]
        },
    }

    with open(os.path.join(source_dir, "analysis_results.json"), "w", encoding="utf-8") as f:
        json.dump(analysis_results, f, indent=2)

    return aoi_path


def _create_null_metadata_source_bundle(source_dir: str) -> str:
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    aoi_path = _write_gpkg(aoi_gdf, os.path.join(source_dir, "aoi.gpkg"))

    roads_gdf = gpd.GeoDataFrame(
        {
            "RTTYP": [None],
            "FULLNAME": [None],
            "NAME": [None],
            "PRETYPEABRV": [None],
            "PRETYP": [None],
            "SUFTYPEABRV": [None],
            "SUFTYP": [None],
            "MTFCC": [None],
        },
        geometry=[LineString([(0, 0.2), (1, 0.2)])],
        crs="EPSG:4326",
    )
    _write_gpkg(roads_gdf, os.path.join(source_dir, "roads", "roads.gpkg"))

    writer = ManifestWriter(source_dir, aoi_path)
    writer.add_dataset_entry("roads", os.path.join(source_dir, "roads", "roads.gpkg"), "gpkg")
    writer.write()

    return aoi_path


def test_preview_cli_writes_aoi_preview_and_viewer_manifest(tmp_path, monkeypatch):
    source_dir = os.path.join(str(tmp_path), "source")
    preview_dir = os.path.join(str(tmp_path), "preview")
    os.makedirs(source_dir, exist_ok=True)
    aoi_path = _create_source_bundle(source_dir)

    monkeypatch.setattr(sys, "argv", [
        "preview_aoi",
        aoi_path,
        "--output",
        preview_dir,
        "--source-output-dir",
        source_dir,
    ])

    exit_code = preview_aoi.main()

    assert exit_code == 0

    aoi_geojson = os.path.join(preview_dir, "normalized_aoi.geojson")
    bounds_json = os.path.join(preview_dir, "aoi_bounds.json")
    viewer_manifest_path = os.path.join(preview_dir, "viewer_manifest.json")

    assert os.path.exists(aoi_geojson)
    assert os.path.exists(bounds_json)
    assert os.path.exists(viewer_manifest_path)

    with open(viewer_manifest_path, "r", encoding="utf-8") as f:
        viewer_manifest = json.load(f)

    layer_map = {layer["id"]: layer for layer in viewer_manifest["layers"]}
    assert layer_map["aoi"]["status"] == "available"
    assert not os.path.isabs(layer_map["fema_flood_zones"]["geojson_path"])
    assert os.path.exists(os.path.join(preview_dir, layer_map["fema_flood_zones"]["geojson_path"]))
    assert os.path.exists(os.path.join(preview_dir, layer_map["wetlands"]["geojson_path"]))
    assert os.path.exists(os.path.join(preview_dir, layer_map["soils"]["geojson_path"]))
    assert os.path.exists(os.path.join(preview_dir, layer_map["roads"]["geojson_path"]))
    assert os.path.exists(os.path.join(preview_dir, layer_map["endangered_species"]["geojson_path"]))
    assert os.path.exists(os.path.join(preview_dir, layer_map["contours"]["geojson_path"]))

    assert any(item["label"] == "ZONE AE" for item in layer_map["fema_flood_zones"]["legend_items"])
    assert any(item["label"] == "RIVERINE" for item in layer_map["wetlands"]["legend_items"])
    assert any(item["label"] == "HSG A" for item in layer_map["soils"]["legend_items"])
    assert any("ENDANGERED" in item["label"] for item in layer_map["endangered_species"]["legend_items"])

    with open(os.path.join(preview_dir, layer_map["contours"]["geojson_path"]), "r", encoding="utf-8") as f:
        contours = json.load(f)
    assert contours["type"] == "FeatureCollection"
    assert len(contours["features"]) > 0


def test_preview_cli_accepts_polygon_feature_collection_input(tmp_path, monkeypatch):
    source_dir = os.path.join(str(tmp_path), "source")
    preview_dir = os.path.join(str(tmp_path), "preview")
    os.makedirs(source_dir, exist_ok=True)

    aoi_path = _write_geojson_geometry(
        os.path.join(source_dir, "drawn-aoi.geojson"),
        box(0, 0, 1, 1),
        {"drawn": None},
    )

    monkeypatch.setattr(sys, "argv", [
        "preview_aoi",
        aoi_path,
        "--output",
        preview_dir,
    ])

    exit_code = preview_aoi.main()

    assert exit_code == 0
    assert os.path.exists(os.path.join(preview_dir, "normalized_aoi.geojson"))
    assert os.path.exists(os.path.join(preview_dir, "viewer_manifest.json"))


def test_preview_cli_polygonizes_closed_linework_rectangle(tmp_path):
    source_dir = os.path.join(str(tmp_path), "source")
    preview_dir = os.path.join(str(tmp_path), "preview")
    os.makedirs(source_dir, exist_ok=True)

    linework = gpd.GeoDataFrame(
        geometry=[
            LineString(
                [
                    (0, 0),
                    (1, 0),
                    (1, 1),
                    (0, 1),
                    (0, 0),
                ]
            )
        ],
        crs="EPSG:4326",
    )
    aoi_path = _write_gpkg(linework, os.path.join(source_dir, "drawn-linework.gpkg"))

    result = preview_aoi.build_viewer_preview(aoi_path=aoi_path, output_dir=preview_dir)

    assert result["was_polygonized"] is True
    assert os.path.exists(result["normalized_aoi_path"])
    assert os.path.exists(result["viewer_manifest_path"])


def test_preview_cli_handles_null_metadata_in_source_layers(tmp_path):
    source_dir = os.path.join(str(tmp_path), "source")
    preview_dir = os.path.join(str(tmp_path), "preview")
    os.makedirs(source_dir, exist_ok=True)

    aoi_path = _create_null_metadata_source_bundle(source_dir)

    result = preview_aoi.build_viewer_preview(
        aoi_path=aoi_path,
        output_dir=preview_dir,
        source_output_dir=source_dir,
    )

    layer_map = {layer["id"]: layer for layer in result["layers"]}
    assert layer_map["roads"]["status"] == "available"
    assert os.path.exists(os.path.join(preview_dir, layer_map["roads"]["geojson_path"]))


def test_preview_cli_ignores_null_geometry_rows(tmp_path):
    source_dir = os.path.join(str(tmp_path), "source")
    preview_dir = os.path.join(str(tmp_path), "preview")
    os.makedirs(source_dir, exist_ok=True)

    aoi_gdf = gpd.GeoDataFrame(
        {"label": ["blank", "valid"]},
        geometry=[None, box(0, 0, 1, 1)],
        crs="EPSG:4326",
    )
    aoi_path = _write_gpkg(aoi_gdf, os.path.join(source_dir, "aoi.gpkg"))

    result = preview_aoi.build_viewer_preview(aoi_path=aoi_path, output_dir=preview_dir)

    assert result["was_polygonized"] is False
    with open(result["aoi_bounds_path"], "r", encoding="utf-8") as f:
        bounds = json.load(f)
    assert bounds["feature_count"] == 1
