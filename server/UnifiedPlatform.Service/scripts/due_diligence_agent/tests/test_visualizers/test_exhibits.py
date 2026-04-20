"""
Smoke tests for exhibit generators.
"""

import os

import geopandas as gpd
import numpy as np
import pytest
import rasterio
from matplotlib.axes import Axes
from rasterio.transform import from_origin
from rasterio.warp import transform_bounds
from shapely.geometry import LineString, box

from due_diligence_agent.visualizers import (
    contour_exhibit,
    endangered_species_exhibit,
    fema_exhibit,
    fema_flood_zones_exhibit,
    map_generator,
    nlcd_exhibit,
    roadway_exhibit,
    soils_exhibit,
    wetlands_exhibit,
)


def _write_gpkg(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="GPKG", layer="data")
    return path


def _write_shp(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="ESRI Shapefile")
    return path


def _make_aoi(tmp_path) -> str:
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    return _write_gpkg(aoi_gdf, os.path.join(str(tmp_path), "aoi.gpkg"))


def _patch_exhibit_base(monkeypatch, module) -> None:
    monkeypatch.setattr(module, "_add_basemap", lambda *args, **kwargs: None)
    monkeypatch.setattr(module, "_add_north_arrow", lambda *args, **kwargs: None)
    monkeypatch.setattr(module, "_add_scale_bar", lambda *args, **kwargs: None)
    monkeypatch.setattr(module, "_setup_title_block", lambda *args, **kwargs: None)
    if hasattr(module, "_draw_legend_box"):
        monkeypatch.setattr(module, "_draw_legend_box", lambda *args, **kwargs: None)


def _write_dem(path: str) -> None:
    data = np.arange(9, dtype=np.float32).reshape(3, 3)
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


def test_generate_vicinity_map_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    output_path = os.path.join(str(tmp_path), "vicinity.pdf")

    _patch_exhibit_base(monkeypatch, map_generator)
    result = map_generator.generate_vicinity_map(aoi_path, output_path)

    assert os.path.exists(result)


def test_generate_location_map_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    roads_gdf = gpd.GeoDataFrame(
        {"RTTYP": ["I"], "FULLNAME": ["I-1"], "MTFCC": ["S1100"]},
        geometry=[LineString([(0, 0), (1, 1)])],
        crs="EPSG:4326",
    )
    roads_path = _write_gpkg(roads_gdf, os.path.join(str(tmp_path), "roads.gpkg"))
    output_path = os.path.join(str(tmp_path), "location.pdf")

    _patch_exhibit_base(monkeypatch, roadway_exhibit)
    monkeypatch.setattr(roadway_exhibit, "_get_state_from_point", lambda *_: "TX")

    result = roadway_exhibit.generate_location_map(aoi_path, roads_path, output_path)
    assert os.path.exists(result)


def test_generate_soils_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    soils_gdf = gpd.GeoDataFrame(
        {"hydgrpdcd": ["A"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    soils_path = _write_gpkg(soils_gdf, os.path.join(str(tmp_path), "soils.gpkg"))
    output_path = os.path.join(str(tmp_path), "soils.pdf")

    _patch_exhibit_base(monkeypatch, soils_exhibit)
    result = soils_exhibit.generate_soils_exhibit(
        aoi_path,
        soils_path,
        output_path,
        hsg_summary={"A": {"acres": 1.0, "pct": 10.0}},
    )
    assert os.path.exists(result)


def test_generate_wetlands_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    wetlands_gdf = gpd.GeoDataFrame(
        {"WETLAND_TYPE": ["Riverine"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    wetlands_path = _write_gpkg(wetlands_gdf, os.path.join(str(tmp_path), "wetlands.gpkg"))
    output_path = os.path.join(str(tmp_path), "wetlands.pdf")

    _patch_exhibit_base(monkeypatch, wetlands_exhibit)
    result = wetlands_exhibit.generate_wetlands_exhibit(
        aoi_path,
        wetlands_path,
        output_path,
        wetland_summary={"types": [{"wetland_type": "Riverine", "acres": 1.0, "pct": 10.0}]},
    )
    assert os.path.exists(result)


def test_generate_wetlands_exhibit_uses_truncated_shapefile_type_field(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    wetlands_gdf = gpd.GeoDataFrame(
        {"WETLAND_TYPE": ["Riverine", "Freshwater Pond"]},
        geometry=[box(0, 0, 0.5, 0.5), box(0.5, 0.5, 0.8, 0.8)],
        crs="EPSG:4326",
    )
    wetlands_path = _write_shp(wetlands_gdf, os.path.join(str(tmp_path), "wetlands.shp"))
    output_path = os.path.join(str(tmp_path), "wetlands_from_shp.pdf")
    captured = {}

    _patch_exhibit_base(monkeypatch, wetlands_exhibit)

    def _capture_legend(*args, **kwargs):
        captured["items"] = args[1]

    monkeypatch.setattr(wetlands_exhibit, "_draw_legend_box", _capture_legend)

    result = wetlands_exhibit.generate_wetlands_exhibit(
        aoi_path,
        wetlands_path,
        output_path,
    )

    assert os.path.exists(result)
    labels = [item["label"] for item in captured["items"]]
    assert "RIVERINE" in labels
    assert "POND" in labels
    assert "OTHER" not in labels


def test_generate_fema_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    output_path = os.path.join(str(tmp_path), "fema.pdf")

    _patch_exhibit_base(monkeypatch, fema_exhibit)
    monkeypatch.setattr(fema_exhibit, "_fetch_fema_map_image", lambda *_: np.zeros((10, 10, 4), dtype=np.uint8))

    result = fema_exhibit.generate_fema_exhibit(aoi_path, output_path)
    assert os.path.exists(result)


def test_generate_fema_flood_zones_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    flood_gdf = gpd.GeoDataFrame(
        {"FLD_ZONE": ["AE"], "ZONE_SUBTY": ["FLOODWAY"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    flood_path = _write_gpkg(flood_gdf, os.path.join(str(tmp_path), "flood_zones.gpkg"))
    output_path = os.path.join(str(tmp_path), "flood_zones.pdf")

    _patch_exhibit_base(monkeypatch, fema_flood_zones_exhibit)

    result = fema_flood_zones_exhibit.generate_fema_flood_zones_exhibit(
        aoi_path,
        flood_path,
        output_path,
        zone_breakdown=[{"zone_code": "AE", "subtype": None, "is_floodway": False, "area_acres": 1.0, "area_pct": 10.0}],
    )
    assert os.path.exists(result)


def test_generate_contour_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    dem_path = os.path.join(str(tmp_path), "dem.tif")
    _write_dem(dem_path)
    output_path = os.path.join(str(tmp_path), "contours.pdf")

    _patch_exhibit_base(monkeypatch, contour_exhibit)

    result = contour_exhibit.generate_contour_exhibit(
        aoi_path,
        dem_path,
        output_path,
        add_labels=False
    )
    assert os.path.exists(result)


def test_generate_endangered_species_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    habitat_gdf = gpd.GeoDataFrame(
        {"listing_status": ["Endangered"], "comname": ["Bog Turtle"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    habitat_path = _write_gpkg(habitat_gdf, os.path.join(str(tmp_path), "habitat.gpkg"))
    output_path = os.path.join(str(tmp_path), "habitat.pdf")

    _patch_exhibit_base(monkeypatch, endangered_species_exhibit)

    result = endangered_species_exhibit.generate_endangered_species_exhibit(
        aoi_path,
        habitat_path,
        output_path,
        habitat_summary={"species": [{"common_name": "Bog Turtle", "listing_status": "Endangered", "acres": 1.0, "pct": 5.0}]},
    )
    assert os.path.exists(result)


def test_generate_endangered_species_exhibit_reads_shapefile_safe_fields(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    habitat_gdf = gpd.GeoDataFrame(
        {"LISTING_ST": ["Endangered"], "COMNAME": ["Bog Turtle"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326",
    )
    habitat_path = _write_shp(habitat_gdf, os.path.join(str(tmp_path), "habitat.shp"))
    output_path = os.path.join(str(tmp_path), "habitat_from_shp.pdf")
    captured = {}

    _patch_exhibit_base(monkeypatch, endangered_species_exhibit)

    def _capture_legend(*args, **kwargs):
        captured["items"] = args[1]

    monkeypatch.setattr(endangered_species_exhibit, "_draw_legend_box", _capture_legend)

    result = endangered_species_exhibit.generate_endangered_species_exhibit(
        aoi_path,
        habitat_path,
        output_path,
        habitat_summary={"species": [{"common_name": "Bog Turtle", "listing_status": "Endangered", "acres": 1.0, "pct": 5.0}]},
    )

    assert os.path.exists(result)
    labels = [item["label"] for item in captured["items"]]
    assert any(label.startswith("Bog Turtle (ENDANGERED)") for label in labels)


def test_generate_nlcd_exhibit_smoke(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    raster_path = os.path.join(str(tmp_path), "nlcd.tif")
    output_path = os.path.join(str(tmp_path), "nlcd.pdf")
    data = np.array([[21, 21], [82, 90]], dtype=np.uint8)
    transform = from_origin(0, 2, 1, 1)

    with rasterio.open(
        raster_path,
        "w",
        driver="GTiff",
        height=data.shape[0],
        width=data.shape[1],
        count=1,
        dtype=data.dtype,
        crs="EPSG:3857",
        transform=transform,
        nodata=250,
    ) as destination:
        destination.write(data, 1)

    _patch_exhibit_base(monkeypatch, nlcd_exhibit)

    result = nlcd_exhibit.generate_nlcd_exhibit(
        aoi_path,
        raster_path,
        output_path,
        nlcd_summary={
            "classes": [
                {"code": 21, "label": "Developed, Open Space", "acres": 1.0, "pct": 50.0},
                {"code": 82, "label": "Cultivated Crops", "acres": 0.5, "pct": 25.0},
                {"code": 90, "label": "Woody Wetlands", "acres": 0.5, "pct": 25.0},
            ]
        },
    )

    assert os.path.exists(result)


def test_generate_nlcd_exhibit_uses_imshow_extent_order(tmp_path, monkeypatch):
    aoi_path = _make_aoi(tmp_path)
    raster_path = os.path.join(str(tmp_path), "nlcd_extent.tif")
    output_path = os.path.join(str(tmp_path), "nlcd_extent.pdf")
    data = np.array([[21, 21], [82, 90]], dtype=np.uint8)
    transform = from_origin(0, 2, 1, 1)
    captured = {}

    with rasterio.open(
        raster_path,
        "w",
        driver="GTiff",
        height=data.shape[0],
        width=data.shape[1],
        count=1,
        dtype=data.dtype,
        crs="EPSG:3857",
        transform=transform,
        nodata=250,
    ) as destination:
        destination.write(data, 1)

    _patch_exhibit_base(monkeypatch, nlcd_exhibit)
    original_imshow = Axes.imshow

    def _capture_imshow(self, *args, **kwargs):
        captured["extent"] = kwargs.get("extent")
        captured["interpolation"] = kwargs.get("interpolation")
        return original_imshow(self, *args, **kwargs)

    monkeypatch.setattr(Axes, "imshow", _capture_imshow)

    result = nlcd_exhibit.generate_nlcd_exhibit(
        aoi_path,
        raster_path,
        output_path,
        nlcd_summary={"classes": [{"code": 21, "label": "Developed, Open Space", "acres": 1.0, "pct": 100.0}]},
    )

    assert os.path.exists(result)
    assert captured["extent"] == (0.0, 2.0, 0.0, 2.0)
    assert captured["interpolation"] == "nearest"


def test_load_and_reproject_nlcd_projects_5070_raster_to_web_mercator(tmp_path):
    raster_path = os.path.join(str(tmp_path), "nlcd_5070.tif")
    data = np.array([[21, 21], [82, 90]], dtype=np.uint8)
    transform = from_origin(-2361915.0, 1887465.0, 30.0, 30.0)

    with rasterio.open(
        raster_path,
        "w",
        driver="GTiff",
        height=data.shape[0],
        width=data.shape[1],
        count=1,
        dtype=data.dtype,
        crs="EPSG:5070",
        transform=transform,
        nodata=250,
    ) as destination:
        destination.write(data, 1)

    raster_rgb, raster_extent = nlcd_exhibit._load_and_reproject_nlcd(raster_path)
    expected_extent = transform_bounds(
        "EPSG:5070",
        "EPSG:3857",
        -2361915.0,
        1887405.0,
        -2361855.0,
        1887465.0,
    )

    assert raster_rgb.shape[2] == 4
    assert raster_extent[0] == pytest.approx(expected_extent[0], abs=30)
    assert raster_extent[1] == pytest.approx(expected_extent[1], abs=30)
    assert raster_extent[2] == pytest.approx(expected_extent[2], abs=30)
    assert raster_extent[3] == pytest.approx(expected_extent[3], abs=30)
