"""
Tests for wetlands analyzer.
"""

import os

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.analyzers import wetlands_analyzer


def _write_gpkg(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="GPKG", layer="data")
    return path


def _write_shp(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="ESRI Shapefile")
    return path


def test_analyze_wetlands_missing_file_raises(tmp_path):
    with pytest.raises(FileNotFoundError):
        wetlands_analyzer.analyze_wetlands(
            wetlands_path=os.path.join(str(tmp_path), "missing.gpkg"),
            aoi_gdf=gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
        )


def test_analyze_wetlands_handles_missing_type_column(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    wetlands_gdf = gpd.GeoDataFrame(
        {"NAME": ["Wetland"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326"
    )
    wetlands_path = _write_gpkg(wetlands_gdf, os.path.join(str(tmp_path), "wetlands.gpkg"))

    result = wetlands_analyzer.analyze_wetlands(wetlands_path, aoi_gdf)
    assert result["summary"]["total_acres"] > 0
    assert result["types"][0]["wetland_type"] == "Other"


def test_analyze_wetlands_empty_aoi_returns_zero(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[], crs="EPSG:4326")
    wetlands_gdf = gpd.GeoDataFrame(
        {"WETLAND_TYPE": ["Riverine"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326"
    )
    wetlands_path = _write_gpkg(wetlands_gdf, os.path.join(str(tmp_path), "wetlands_empty_aoi.gpkg"))

    result = wetlands_analyzer.analyze_wetlands(wetlands_path, aoi_gdf)
    assert result["summary"]["total_acres"] == 0.0
    assert result["types"] == []


def test_analyze_wetlands_reads_truncated_shapefile_type_field(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    wetlands_gdf = gpd.GeoDataFrame(
        {"WETLAND_TYPE": ["Riverine", "Freshwater Pond"]},
        geometry=[box(0, 0, 0.5, 0.5), box(0.5, 0.5, 0.8, 0.8)],
        crs="EPSG:4326"
    )
    wetlands_path = _write_shp(wetlands_gdf, os.path.join(str(tmp_path), "wetlands.shp"))

    result = wetlands_analyzer.analyze_wetlands(wetlands_path, aoi_gdf)

    wetland_types = {item["wetland_type"] for item in result["types"]}
    assert "Riverine" in wetland_types
    assert "Freshwater Pond" in wetland_types
    assert "Other" not in wetland_types
