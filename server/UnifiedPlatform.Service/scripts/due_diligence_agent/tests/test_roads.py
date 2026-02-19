"""
Tests for TIGER roads service helpers.
"""

import os

import geopandas as gpd
from shapely.geometry import LineString, box

from due_diligence_agent.services import roads


def test_deduplicate_features_prefers_stable_ids():
    features = [
        {"properties": {"LINEARID": "A", "_layer_id": 1}},
        {"properties": {"LINEARID": "A", "_layer_id": 2}},
        {"properties": {"LINEARID": "B", "_layer_id": 1}},
    ]
    unique = roads._deduplicate_features(features)
    assert len(unique) == 2


def test_normalize_feature_paths_to_linestring():
    feature = {
        "geometry": {"paths": [[[0, 0], [1, 1]]]},
        "properties": {"NAME": "Test"},
    }
    normalized = roads._normalize_feature(feature)
    assert normalized["geometry"]["type"] == "LineString"


def test_download_roads_data_no_features(tmp_path, monkeypatch):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")

    monkeypatch.setattr(roads, "validate_aoi", lambda *_: aoi_gdf)
    monkeypatch.setattr(roads, "_buffer_geometry", lambda *_: gpd.GeoSeries([aoi_gdf.geometry.union_all()], crs="EPSG:4326"))
    monkeypatch.setattr(roads, "_build_esri_polygon", lambda *_: {"dummy": True})
    monkeypatch.setattr(roads, "_query_tiger_layer_all", lambda *_: [])
    monkeypatch.setattr(roads, "_LAYER_IDS", [1])

    result = roads.download_roads_data(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        buffer_ft=0,
        output_format="gpkg"
    )

    assert result["feature_count"] == 0
    assert result["roads_path"] is None


def test_download_roads_data_writes_output(tmp_path, monkeypatch):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    roads_gdf = gpd.GeoDataFrame(
        {"LINEARID": ["ABC"], "_layer_id": [1]},
        geometry=[LineString([(0, 0), (1, 1)])],
        crs="EPSG:4326"
    )

    feature = {
        "type": "Feature",
        "geometry": {"type": "LineString", "coordinates": [(0, 0), (1, 1)]},
        "properties": {"LINEARID": "ABC"},
    }

    monkeypatch.setattr(roads, "validate_aoi", lambda *_: aoi_gdf)
    monkeypatch.setattr(roads, "_buffer_geometry", lambda *_: gpd.GeoSeries([aoi_gdf.geometry.union_all()], crs="EPSG:4326"))
    monkeypatch.setattr(roads, "_build_esri_polygon", lambda *_: {"dummy": True})
    monkeypatch.setattr(roads, "_query_tiger_layer_all", lambda *_: [feature])
    monkeypatch.setattr(roads, "_LAYER_IDS", [1])
    monkeypatch.setattr(gpd.GeoDataFrame, "from_features", lambda *args, **kwargs: roads_gdf)

    def _touch(self, path, driver=None):
        with open(path, "w", encoding="utf-8") as f:
            f.write("ok")

    monkeypatch.setattr(gpd.GeoDataFrame, "to_file", _touch)

    result = roads.download_roads_data(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        buffer_ft=0,
        output_format="gpkg"
    )

    assert result["feature_count"] == 1
    assert result["roads_path"] is not None
    assert os.path.exists(result["roads_path"])
