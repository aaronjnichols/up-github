"""
Tests for shared geospatial utilities in utils/geo.py.
"""

import os
import tempfile
import warnings
from typing import Generator

import geopandas as gpd
import pytest
from shapely.geometry import LineString, MultiLineString, Point, Polygon, box
from shapely.geometry.multipolygon import MultiPolygon

import due_diligence_agent.utils.geo as geo_utils
from due_diligence_agent.utils.geo import normalize_aoi_path, validate_aoi


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


def _write_kml(temp_dir: str, file_name: str, placemark_xml: str) -> str:
    """Write a minimal KML document and return its path."""
    aoi_path = os.path.join(temp_dir, file_name)
    with open(aoi_path, "w", encoding="utf-8") as file_handle:
        file_handle.write(
            f"""<?xml version="1.0" encoding="UTF-8"?>
<kml xmlns="http://www.opengis.net/kml/2.2">
  <Document>
    {placemark_xml}
  </Document>
</kml>
"""
        )
    return aoi_path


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

    def test_valid_geojson_aoi_passes(self, temp_dir):
        """Test that valid GeoJSON AOI passes validation."""
        polygon = box(-111.5, 33.4, -111.4, 33.5)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "valid_aoi.geojson")
        gdf.to_file(aoi_path, driver="GeoJSON")

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert result.crs.to_epsg() == 4326
        assert result.geometry.iloc[0].geom_type == "Polygon"

    def test_valid_polygon_kml_aoi_passes(self, temp_dir):
        """Test that valid polygon KML AOI passes validation."""
        aoi_path = _write_kml(
            temp_dir,
            "valid_aoi.kml",
            """
<Placemark>
  <Polygon>
    <outerBoundaryIs>
      <LinearRing>
        <coordinates>
          -111.5,33.4,0 -111.4,33.4,0 -111.4,33.5,0 -111.5,33.5,0 -111.5,33.4,0
        </coordinates>
      </LinearRing>
    </outerBoundaryIs>
  </Polygon>
</Placemark>
""",
        )

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert result.crs.to_epsg() == 4326
        assert set(result.geometry.geom_type) == {"Polygon"}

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

    def test_closed_linestring_geometry_is_polygonized(self, temp_dir):
        """Test that closed LineString geometry is converted to polygon AOI."""
        line = LineString([
            (-111.5, 33.4),
            (-111.4, 33.4),
            (-111.4, 33.5),
            (-111.5, 33.5),
            (-111.5, 33.4),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "closed_line_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert result.geometry.iloc[0].area > 0

    def test_closed_linestring_kml_geometry_is_polygonized(self, temp_dir):
        """Test that closed KML linework is converted to polygon AOI."""
        aoi_path = _write_kml(
            temp_dir,
            "closed_line_aoi.kml",
            """
<Placemark>
  <LineString>
    <coordinates>
      -111.5,33.4,0 -111.4,33.4,0 -111.4,33.5,0 -111.5,33.5,0 -111.5,33.4,0
    </coordinates>
  </LineString>
</Placemark>
""",
        )

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert result.geometry.iloc[0].area > 0

    def test_closed_multilinestring_geometry_is_polygonized(self, temp_dir):
        """Test that closed MultiLineString geometry is converted to polygon AOI."""
        multiline = MultiLineString([
            [(-111.5, 33.4), (-111.4, 33.4)],
            [(-111.4, 33.4), (-111.4, 33.5)],
            [(-111.4, 33.5), (-111.5, 33.5)],
            [(-111.5, 33.5), (-111.5, 33.4)],
        ])
        gdf = gpd.GeoDataFrame({"geometry": [multiline]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "closed_multiline_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}

    def test_closed_linework_with_hole_is_polygonized_with_interior_ring(self, temp_dir):
        """Test that nested closed linework preserves interior holes during polygonization."""
        outer_boundary = LineString([
            (-111.5, 33.4),
            (-111.4, 33.4),
            (-111.4, 33.5),
            (-111.5, 33.5),
            (-111.5, 33.4),
        ])
        inner_boundary = LineString([
            (-111.49, 33.41),
            (-111.41, 33.41),
            (-111.41, 33.49),
            (-111.49, 33.49),
            (-111.49, 33.41),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [outer_boundary, inner_boundary]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "closed_line_donut_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert len(result.geometry.iloc[0].interiors) == 1

    def test_closed_linestring_z_geometry_is_polygonized_as_2d(self, temp_dir):
        """Test that closed 3D LineString geometry is converted to a 2D polygon AOI."""
        line = LineString([
            (-111.5, 33.4, 0.0),
            (-111.4, 33.4, 0.0),
            (-111.4, 33.5, 0.0),
            (-111.5, 33.5, 0.0),
            (-111.5, 33.4, 0.0),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "closed_line_z_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert all(not geom.has_z for geom in result.geometry)

    def test_polygon_z_geometry_is_forced_to_2d(self, temp_dir):
        """Test that 3D polygon geometry is returned as 2D after validation."""
        polygon = Polygon([
            (-111.5, 33.4, 0.0),
            (-111.4, 33.4, 0.0),
            (-111.4, 33.5, 0.0),
            (-111.5, 33.5, 0.0),
            (-111.5, 33.4, 0.0),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "polygon_z_aoi.shp")
        gdf.to_file(aoi_path)

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert all(not geom.has_z for geom in result.geometry)

    def test_polygon_kml_z_geometry_is_forced_to_2d(self, temp_dir):
        """Test that 3D polygon KML geometry is returned as 2D after validation."""
        aoi_path = _write_kml(
            temp_dir,
            "polygon_z_aoi.kml",
            """
<Placemark>
  <Polygon>
    <outerBoundaryIs>
      <LinearRing>
        <coordinates>
          -111.5,33.4,10 -111.4,33.4,20 -111.4,33.5,30 -111.5,33.5,40 -111.5,33.4,10
        </coordinates>
      </LinearRing>
    </outerBoundaryIs>
  </Polygon>
</Placemark>
""",
        )

        result = validate_aoi(aoi_path)

        assert len(result) == 1
        assert set(result.geometry.geom_type) == {"Polygon"}
        assert all(not geom.has_z for geom in result.geometry)

    def test_open_linestring_geometry_raises_value_error(self, temp_dir):
        """Test that open LineString geometry raises ValueError with helpful message."""
        line = LineString([(-111.5, 33.4), (-111.4, 33.5)])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "open_line_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="could not be converted to polygon geometry"):
            validate_aoi(aoi_path)

    def test_point_geometry_raises_value_error(self, temp_dir):
        """Test that Point geometry raises ValueError with helpful message."""
        point = Point(-111.5, 33.4)
        gdf = gpd.GeoDataFrame({"geometry": [point]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "point_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="polygon geometries or closed polyline boundaries"):
            validate_aoi(aoi_path)

    def test_point_kml_geometry_raises_value_error(self, temp_dir):
        """Test that unsupported KML point geometry raises ValueError with helpful message."""
        aoi_path = _write_kml(
            temp_dir,
            "point_aoi.kml",
            """
<Placemark>
  <Point>
    <coordinates>-111.5,33.4,0</coordinates>
  </Point>
</Placemark>
""",
        )

        with pytest.raises(ValueError, match="polygon geometries or closed polyline boundaries"):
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

    def test_normalize_aoi_path_writes_shapefile_when_polygonized(self, temp_dir):
        """Test that normalized AOI linework is written as a shapefile."""
        line = LineString([
            (-111.5, 33.4, 0.0),
            (-111.49, 33.4, 0.0),
            (-111.49, 33.41, 0.0),
            (-111.5, 33.41, 0.0),
            (-111.5, 33.4, 0.0),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "cad_boundary.shp")
        gdf.to_file(aoi_path)

        normalized_path, normalized_gdf, was_polygonized = normalize_aoi_path(
            aoi_path,
            os.path.join(temp_dir, "normalized"),
        )

        assert was_polygonized is True
        assert normalized_path.endswith("normalized_aoi.shp")
        assert os.path.exists(normalized_path)
        assert os.path.exists(normalized_path.replace(".shp", ".dbf"))
        assert os.path.exists(normalized_path.replace(".shp", ".shx"))
        assert normalized_gdf.crs.to_epsg() == 4326
        assert all(not geom.has_z for geom in normalized_gdf.geometry)

    def test_normalize_aoi_path_writes_shapefile_for_kml_input(self, temp_dir):
        """Test that KML AOI input is canonicalized to a shapefile."""
        aoi_path = _write_kml(
            temp_dir,
            "valid_aoi.kml",
            """
<Placemark>
  <Polygon>
    <outerBoundaryIs>
      <LinearRing>
        <coordinates>
          -111.5,33.4,0 -111.49,33.4,0 -111.49,33.41,0 -111.5,33.41,0 -111.5,33.4,0
        </coordinates>
      </LinearRing>
    </outerBoundaryIs>
  </Polygon>
</Placemark>
""",
        )

        normalized_path, normalized_gdf, was_polygonized = normalize_aoi_path(
            aoi_path,
            os.path.join(temp_dir, "normalized"),
        )

        assert was_polygonized is False
        assert normalized_path.endswith("normalized_aoi.shp")
        assert os.path.exists(normalized_path)
        assert os.path.exists(normalized_path.replace(".shp", ".dbf"))
        assert normalized_gdf.crs.to_epsg() == 4326
        assert set(normalized_gdf.geometry.geom_type) == {"Polygon"}

    def test_normalize_aoi_path_rejects_oversize_polygon_aoi(self, temp_dir):
        """Test that oversize polygon AOIs are rejected after normalization."""
        polygon = box(-111.5, 33.4, -111.4, 33.5)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "oversize_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(
            ValueError,
            match="The Due Diligence tool supports AOIs up to 10,000 acres",
        ):
            normalize_aoi_path(aoi_path, os.path.join(temp_dir, "normalized"))

    def test_normalize_aoi_path_rejects_oversize_closed_line_aoi(self, temp_dir):
        """Test that oversize closed line AOIs are rejected after polygonization."""
        line = LineString([
            (-111.5, 33.4),
            (-111.4, 33.4),
            (-111.4, 33.5),
            (-111.5, 33.5),
            (-111.5, 33.4),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "oversize_boundary.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(
            ValueError,
            match="The Due Diligence tool supports AOIs up to 10,000 acres",
        ):
            normalize_aoi_path(aoi_path, os.path.join(temp_dir, "normalized"))

    def test_normalize_aoi_path_allows_closed_line_donut_aoi_under_limit(self, temp_dir):
        """Test that donut-shaped closed line AOIs are sized by their net acreage."""
        outer_boundary = LineString([
            (-111.5, 33.4),
            (-111.4, 33.4),
            (-111.4, 33.5),
            (-111.5, 33.5),
            (-111.5, 33.4),
        ])
        inner_boundary = LineString([
            (-111.49, 33.41),
            (-111.41, 33.41),
            (-111.41, 33.49),
            (-111.49, 33.49),
            (-111.49, 33.41),
        ])
        gdf = gpd.GeoDataFrame({"geometry": [outer_boundary, inner_boundary]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "donut_boundary.shp")
        gdf.to_file(aoi_path)

        normalized_path, normalized_gdf, was_polygonized = normalize_aoi_path(
            aoi_path,
            os.path.join(temp_dir, "normalized"),
        )

        assert was_polygonized is True
        assert normalized_path.endswith("normalized_aoi.shp")
        assert len(normalized_gdf) == 1
        assert len(normalized_gdf.geometry.iloc[0].interiors) == 1
        assert geo_utils._calculate_area_acres(normalized_gdf) < 10_000

    def test_kml_missing_driver_raises_clear_value_error(self, temp_dir, monkeypatch):
        """Test that missing KML driver support raises a clear error."""
        aoi_path = _write_kml(
            temp_dir,
            "valid_aoi.kml",
            """
<Placemark>
  <Polygon>
    <outerBoundaryIs>
      <LinearRing>
        <coordinates>
          -111.5,33.4,0 -111.4,33.4,0 -111.4,33.5,0 -111.5,33.5,0 -111.5,33.4,0
        </coordinates>
      </LinearRing>
    </outerBoundaryIs>
  </Polygon>
</Placemark>
""",
        )
        monkeypatch.setattr(geo_utils, "pyogrio", None)

        with pytest.raises(ValueError, match="KML AOI support is unavailable"):
            validate_aoi(aoi_path)
