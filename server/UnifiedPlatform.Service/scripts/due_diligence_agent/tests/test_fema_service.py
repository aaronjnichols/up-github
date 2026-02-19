"""
Tests for FEMA service helpers and clipping behavior.
"""

from pathlib import Path

import geopandas as gpd
import pytest
from shapely.geometry import Polygon, box

from due_diligence_agent.services import fema as fema_service


class _FakeResponse:
    def __init__(self, payload):
        self._payload = payload

    def raise_for_status(self):
        return None

    def json(self):
        return self._payload


def _make_feature(geom: Polygon, properties=None):
    if properties is None:
        properties = {}
    return {
        "type": "Feature",
        "geometry": geom.__geo_interface__,
        "properties": properties,
    }


def test_download_layer_clips_features(monkeypatch, tmp_path):
    """_download_layer should return a path when clip keeps data."""
    poly_keep = box(0, 0, 2, 2)
    poly_drop = box(10, 10, 12, 12)
    payload = {
        "features": [
            _make_feature(poly_keep, {"id": 1}),
            _make_feature(poly_drop, {"id": 2}),
        ]
    }

    def _fake_post(*args, **kwargs):
        return _FakeResponse(payload)

    def _fake_clip(gdf, clip_mask):
        clip_geom = clip_mask.iloc[0]
        return gdf[gdf.intersects(clip_geom)].copy()

    monkeypatch.setattr(fema_service.requests, "post", _fake_post)
    monkeypatch.setattr(fema_service.gpd, "clip", _fake_clip)
    monkeypatch.setattr(gpd.GeoDataFrame, "to_file", lambda *args, **kwargs: None)

    clip_geom = box(-1, -1, 3, 3)
    out_path = tmp_path / "fema_layer.shp"
    saved = fema_service._download_layer(
        esri_geom={"dummy": True},
        layer_id=1,
        output_path=out_path,
        output_format="shp",
        clip_geom=clip_geom,
    )

    assert saved == str(out_path)


def test_download_layer_clip_removes_all_returns_none(monkeypatch, tmp_path):
    """_download_layer should return None when clip removes all data."""
    poly_keep = box(0, 0, 2, 2)
    payload = {"features": [_make_feature(poly_keep, {"id": 1})]}

    def _fake_post(*args, **kwargs):
        return _FakeResponse(payload)

    def _fake_clip(gdf, clip_mask):
        clip_geom = clip_mask.iloc[0]
        return gdf[gdf.intersects(clip_geom)].copy()

    monkeypatch.setattr(fema_service.requests, "post", _fake_post)
    monkeypatch.setattr(fema_service.gpd, "clip", _fake_clip)
    monkeypatch.setattr(gpd.GeoDataFrame, "to_file", lambda *args, **kwargs: None)

    clip_geom = box(10, 10, 12, 12)  # no overlap
    out_path = tmp_path / "fema_layer.shp"
    saved = fema_service._download_layer(
        esri_geom={"dummy": True},
        layer_id=1,
        output_path=out_path,
        output_format="shp",
        clip_geom=clip_geom,
    )

    assert saved is None


def test_download_fema_data_passes_clip_for_panel_layers(monkeypatch, tmp_path):
    """download_fema_data should pass clip geom for panel-dependent layers."""
    aoi_geom = box(0, 0, 2, 2)
    panel_geom = box(0, 0, 1, 1)
    panel_gdf = gpd.GeoDataFrame(geometry=[panel_geom], crs="EPSG:4326")

    monkeypatch.setattr(fema_service, "_load_wgs84_geometry", lambda *_: aoi_geom)
    monkeypatch.setattr(fema_service, "_build_esri_polygon", lambda *_: {"dummy": True})
    monkeypatch.setattr(fema_service, "_query_firm_panels", lambda *_: panel_gdf)

    captured = {}

    def _fake_download_layer(esri_geom, layer_id, output_path, output_format, clip_geom=None):
        key = Path(output_path).stem
        captured[key] = clip_geom
        return str(output_path)

    monkeypatch.setattr(fema_service, "_download_layer", _fake_download_layer)

    layers = [
        "Flood Hazard Zones",
        "Base Flood Elevations",
        "Political Jurisdictions",
    ]
    fema_service.download_fema_data(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        layers=layers,
        output_format="shp",
    )

    assert captured["flood_hazard_zones"] is not None
    assert captured["base_flood_elevations"] is not None
    assert captured["political_jurisdictions"] is None
    assert captured["flood_hazard_zones"].equals(panel_geom)
    assert captured["base_flood_elevations"].equals(panel_geom)


def test_extract_panel_ids_missing_column_returns_empty():
    """_extract_panel_ids should return empty when panel column missing."""
    gdf = gpd.GeoDataFrame(
        {"OTHER": [1]},
        geometry=[box(0, 0, 1, 1)],
        crs="EPSG:4326"
    )
    panels = fema_service._extract_panel_ids(gdf)
    assert panels == []


def test_extract_panel_ids_case_insensitive_columns():
    """_extract_panel_ids should honor case-insensitive panel/effective date columns."""
    gdf = gpd.GeoDataFrame(
        {"firm_pan": ["123456"], "eff_date": ["2020-01-01"]},
        geometry=[box(0, 0, 1, 1)],
        crs="EPSG:4326"
    )
    panels = fema_service._extract_panel_ids(gdf)
    assert panels == [{"panel_id": "123456", "effective_date": "2020-01-01"}]
