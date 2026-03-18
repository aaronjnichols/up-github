"""
Tests for endangered species analyzer.
"""

import os

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.analyzers import endangered_species_analyzer


def _write_gpkg(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="GPKG", layer="data")
    return path


def _write_shp(gdf: gpd.GeoDataFrame, path: str) -> str:
    gdf.to_file(path, driver="ESRI Shapefile")
    return path


def test_analyze_critical_habitat_missing_file_raises(tmp_path):
    with pytest.raises(FileNotFoundError):
        endangered_species_analyzer.analyze_critical_habitat(
            habitat_path=os.path.join(str(tmp_path), "missing.gpkg"),
            aoi_gdf=gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
        )


def test_analyze_critical_habitat_missing_columns(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    habitat_gdf = gpd.GeoDataFrame(
        {"STATUS": ["Endangered"]},
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326"
    )
    habitat_path = _write_gpkg(habitat_gdf, os.path.join(str(tmp_path), "habitat.gpkg"))

    result = endangered_species_analyzer.analyze_critical_habitat(habitat_path, aoi_gdf)
    assert result["summary"]["species_count"] == 1
    assert result["species"][0]["common_name"] == "Unknown Species"


def test_analyze_critical_habitat_reads_shapefile_safe_fields(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    habitat_gdf = gpd.GeoDataFrame(
        {
            "COMNAME": ["Bog Turtle"],
            "SCINAME": ["Glyptemys muhlenbergii"],
            "LISTING_ST": ["Endangered"],
            "HABITAT_ST": ["Final"],
        },
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326"
    )
    habitat_path = _write_shp(habitat_gdf, os.path.join(str(tmp_path), "habitat.shp"))

    result = endangered_species_analyzer.analyze_critical_habitat(habitat_path, aoi_gdf)

    assert result["summary"]["species_count"] == 1
    assert result["species"][0]["common_name"] == "Bog Turtle"
    assert result["species"][0]["scientific_name"] == "Glyptemys muhlenbergii"
    assert result["species"][0]["listing_status"] == "Endangered"


def test_analyze_critical_habitat_keeps_gpkg_compatibility(tmp_path):
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    habitat_gdf = gpd.GeoDataFrame(
        {
            "comname": ["Bog Turtle"],
            "sciname": ["Glyptemys muhlenbergii"],
            "listing_status": ["Endangered"],
        },
        geometry=[box(0, 0, 0.5, 0.5)],
        crs="EPSG:4326"
    )
    habitat_path = _write_gpkg(habitat_gdf, os.path.join(str(tmp_path), "habitat.gpkg"))

    result = endangered_species_analyzer.analyze_critical_habitat(habitat_path, aoi_gdf)

    assert result["summary"]["species_count"] == 1
    assert result["species"][0]["common_name"] == "Bog Turtle"
    assert result["species"][0]["scientific_name"] == "Glyptemys muhlenbergii"
    assert result["species"][0]["listing_status"] == "Endangered"
