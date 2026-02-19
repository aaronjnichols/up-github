"""
Tests for USFWS critical habitat service helpers.
"""

import os

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.services import endangered_species


def test_clean_feature_properties_strips_prefixes():
    features = [
        {
            "type": "Feature",
            "geometry": {"type": "Polygon", "coordinates": []},
            "properties": {"habitat.COMNAME": "Test Species", "status": "Final"},
        }
    ]
    cleaned = endangered_species._clean_feature_properties(features)
    assert cleaned[0]["properties"]["COMNAME"] == "Test Species"
    assert cleaned[0]["properties"]["status"] == "Final"


def test_download_endangered_species_no_features(tmp_path, monkeypatch):
    monkeypatch.setattr(endangered_species, "_load_wgs84_geometry", lambda *_: box(0, 0, 1, 1))
    monkeypatch.setattr(endangered_species, "_build_esri_polygon", lambda *_: {"dummy": True})
    monkeypatch.setattr(endangered_species, "_query_habitat_all", lambda *args, **kwargs: [])

    result = endangered_species.download_endangered_species_data(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_proposed=False,
        output_format="gpkg"
    )

    assert result["feature_count"] == 0
    assert result["habitat_path"] is None


def test_download_endangered_species_with_features(tmp_path, monkeypatch):
    features_final = [
        {
            "type": "Feature",
            "geometry": box(0, 0, 1, 1).__geo_interface__,
            "properties": {"COMNAME": "Species A", "ACRES": 10.0},
        }
    ]
    features_proposed = [
        {
            "type": "Feature",
            "geometry": box(1, 1, 2, 2).__geo_interface__,
            "properties": {"COMNAME": "Species B", "ACRES": 5.0},
        }
    ]

    def _fake_query(url, esri_geom, layer_name):
        if "Proposed" in layer_name:
            return features_proposed
        return features_final

    monkeypatch.setattr(endangered_species, "_load_wgs84_geometry", lambda *_: box(0, 0, 2, 2))
    monkeypatch.setattr(endangered_species, "_build_esri_polygon", lambda *_: {"dummy": True})
    monkeypatch.setattr(endangered_species, "_query_habitat_all", _fake_query)

    def _touch(self, path, driver=None):
        with open(path, "w", encoding="utf-8") as f:
            f.write("ok")

    monkeypatch.setattr(gpd.GeoDataFrame, "to_file", _touch)

    result = endangered_species.download_endangered_species_data(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        include_proposed=True,
        output_format="gpkg"
    )

    assert result["feature_count"] == 2
    assert sorted(result["species_list"]) == ["Species A", "Species B"]
    assert result["total_acres"] == pytest.approx(15.0)
    assert os.path.exists(result["habitat_path"])
