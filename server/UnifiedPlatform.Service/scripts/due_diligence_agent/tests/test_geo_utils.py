"""
Tests for shared geospatial utilities in utils/geo.py.
"""

import os
import tempfile
import warnings
from typing import Generator

import geopandas as gpd
import pytest
from shapely.geometry import LineString, Point, box
from shapely.geometry.multipolygon import MultiPolygon

from due_diligence_agent.utils.geo import validate_aoi


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


# ============================================================================
# Tests: AOI Validation
# ============================================================================


class TestValidateAoi:
    """Tests for validate_aoi function."""

    def test_valid_polygon_aoi_passes(self, temp_dir):
        """Test that valid polygon AOI passes validation."""
        polygon = box(-111.5, 33.4, -111.4, 33.5)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "valid_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert result.crs.to_epsg() == 4326

    def test_valid_multipolygon_aoi_passes(self, temp_dir):
        """Test that valid multipolygon AOI passes validation."""
        poly1 = box(-111.5, 33.4, -111.4, 33.5)
        poly2 = box(-111.3, 33.4, -111.2, 33.5)
        multipoly = MultiPolygon([poly1, poly2])
        gdf = gpd.GeoDataFrame({"geometry": [multipoly]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "multipolygon_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1

    def test_missing_crs_raises_value_error(self, temp_dir):
        """Test that AOI without CRS raises ValueError with helpful message."""
        polygon = box(-111.5, 33.4, -111.4, 33.5)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]})  # No CRS
        aoi_path = os.path.join(temp_dir, "no_crs_aoi.shp")
        with warnings.catch_warnings():
            warnings.filterwarnings(
                "ignore",
                message=".*'crs' was not provided.*",
                category=UserWarning
            )
            gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="no coordinate reference system"):
            validate_aoi(aoi_path)

    def test_linestring_geometry_raises_value_error(self, temp_dir):
        """Test that LineString geometry raises ValueError with helpful message."""
        line = LineString([(-111.5, 33.4), (-111.4, 33.5)])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "line_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="must contain polygon geometries"):
            validate_aoi(aoi_path)

    def test_point_geometry_raises_value_error(self, temp_dir):
        """Test that Point geometry raises ValueError with helpful message."""
        point = Point(-111.5, 33.4)
        gdf = gpd.GeoDataFrame({"geometry": [point]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "point_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="must contain polygon geometries"):
            validate_aoi(aoi_path)

    def test_empty_file_raises_value_error(self, temp_dir):
        """Test that empty AOI file raises ValueError."""
        gdf = gpd.GeoDataFrame({"geometry": []}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "empty_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="AOI file is empty"):
            validate_aoi(aoi_path)

    def test_non_wgs84_crs_gets_reprojected(self, temp_dir):
        """Test that non-WGS84 CRS is reprojected to WGS84."""
        # Create polygon in UTM Zone 12N
        polygon = box(400000, 3700000, 410000, 3710000)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:32612")
        aoi_path = os.path.join(temp_dir, "utm_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert result.crs.to_epsg() == 4326
