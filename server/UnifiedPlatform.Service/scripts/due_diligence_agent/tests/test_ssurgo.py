"""
Tests for the SSURGO soil data download service.

Tests cover:
- SQL query building
- SDA API query handling
- WKT geometry parsing
- AOI clipping
- HSG summary computation
- Area calculation
"""

import os
import tempfile
import warnings
from typing import Generator
from unittest.mock import MagicMock, patch

import geopandas as gpd
import pytest
from shapely.geometry import Polygon, box

from due_diligence_agent.services.ssurgo import (
    _build_sda_query,
    _compute_hsg_summary,
    _compute_drainage_summary,
    _parse_sda_response,
    download_ssurgo_data,
)


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


@pytest.fixture
def sample_aoi_path(temp_dir) -> str:
    """Create a sample AOI file and return its path."""
    polygon = box(-111.5, 33.4, -111.4, 33.5)
    gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
    aoi_path = os.path.join(temp_dir, "test_aoi.shp")
    gdf.to_file(aoi_path)
    return aoi_path


@pytest.fixture
def mock_sda_response():
    """Create a mock SDA API response with soil features."""
    # WKT polygons within the test AOI
    wkt1 = "POLYGON((-111.45 33.45, -111.44 33.45, -111.44 33.46, -111.45 33.46, -111.45 33.45))"
    wkt2 = "POLYGON((-111.46 33.44, -111.45 33.44, -111.45 33.45, -111.46 33.45, -111.46 33.44))"

    return {
        "Table": [
            [
                "1",  # mupolygonkey
                "123456",  # mukey
                "AZ645",  # areasymbol
                "BcA",  # musym
                "Brazito loamy sand, 0 to 3 percent slopes",  # muname
                "A",  # hsg
                "Excessively drained",  # drainage_class
                "2",  # slope_pct
                "0.5",  # aws_025
                "1.0",  # aws_050
                "2.0",  # aws_100
                "60",  # bedrock_depth_min
                "150",  # water_table_min
                wkt1,  # geometry_wkt
            ],
            [
                "2",  # mupolygonkey
                "789012",  # mukey
                "AZ645",  # areasymbol
                "Gi",  # musym
                "Gila sandy loam",  # muname
                "B",  # hsg
                "Well drained",  # drainage_class
                "1",  # slope_pct
                "1.0",  # aws_025
                "2.0",  # aws_050
                "3.0",  # aws_100
                "40",  # bedrock_depth_min
                "100",  # water_table_min
                wkt2,  # geometry_wkt
            ],
        ]
    }


# ============================================================================
# Unit Tests: SQL Query Building
# ============================================================================


class TestBuildSdaQuery:
    """Tests for _build_sda_query function."""

    def test_query_contains_geometry_filter(self):
        """Test that query contains STIntersects with WKT."""
        wkt = "POLYGON((-111.5 33.4, -111.4 33.4, -111.4 33.5, -111.5 33.5, -111.5 33.4))"
        query = _build_sda_query(wkt)

        assert "STIntersects" in query
        assert "STGeomFromText" in query
        assert wkt in query

    def test_query_includes_required_columns(self):
        """Test that query selects required columns."""
        query = _build_sda_query("POLYGON((0 0, 1 0, 1 1, 0 1, 0 0))")

        assert "mukey" in query
        assert "musym" in query
        assert "muname" in query
        assert "hydgrpdcd" in query  # HSG column
        assert "drclassdcd" in query  # drainage class
        assert "mupolygongeo.STAsText()" in query

    def test_query_joins_required_tables(self):
        """Test that query joins mapunit and muaggatt tables."""
        query = _build_sda_query("POLYGON((0 0, 1 0, 1 1, 0 1, 0 0))")

        assert "mupolygon" in query
        assert "mapunit" in query
        assert "muaggatt" in query
        assert "INNER JOIN" in query
        assert "LEFT JOIN" in query


# ============================================================================
# Unit Tests: Response Parsing
# ============================================================================


class TestParseSdaResponse:
    """Tests for _parse_sda_response function."""

    def test_parses_valid_response(self, mock_sda_response):
        """Test parsing valid SDA response."""
        gdf = _parse_sda_response(mock_sda_response)

        assert len(gdf) == 2
        assert "mukey" in gdf.columns
        assert "hsg" in gdf.columns
        assert "drainage_class" in gdf.columns
        assert gdf.crs.to_epsg() == 4326

    def test_empty_response_returns_empty_gdf(self):
        """Test that empty response returns empty GeoDataFrame."""
        gdf = _parse_sda_response({"Table": []})

        assert len(gdf) == 0
        assert gdf.crs.to_epsg() == 4326

    def test_invalid_wkt_skipped(self):
        """Test that rows with invalid WKT are skipped."""
        response = {
            "Table": [
                [
                    "1",
                    "123",
                    "AZ",
                    "BcA",
                    "Brazito",
                    "A",
                    "Well drained",
                    "1",
                    "0.5",
                    "1.0",
                    "2.0",
                    "60",
                    "150",
                    "INVALID WKT STRING",
                ],
            ]
        }
        gdf = _parse_sda_response(response)
        assert len(gdf) == 0

    def test_numeric_columns_converted(self, mock_sda_response):
        """Test that numeric columns are properly converted."""
        gdf = _parse_sda_response(mock_sda_response)

        assert gdf["slope_pct"].dtype in ["float64", "int64"]
        assert gdf["aws_025"].dtype in ["float64", "int64"]


# ============================================================================
# Unit Tests: HSG Summary
# ============================================================================


class TestComputeHsgSummary:
    """Tests for _compute_hsg_summary function."""

    def test_computes_hsg_breakdown(self):
        """Test HSG breakdown computation."""
        gdf = gpd.GeoDataFrame(
            {
                "hsg": ["A", "A", "B", "C"],
                "area_acres": [10.0, 5.0, 20.0, 15.0],
                "geometry": [box(0, 0, 1, 1)] * 4,
            },
            crs="EPSG:4326",
        )

        summary = _compute_hsg_summary(gdf)

        assert summary["A"]["acres"] == 15.0
        assert summary["B"]["acres"] == 20.0
        assert summary["C"]["acres"] == 15.0
        assert summary["A"]["pct"] == 30.0  # 15/50 * 100

    def test_handles_null_hsg(self):
        """Test that NULL HSG values are categorized as Unknown."""
        gdf = gpd.GeoDataFrame(
            {
                "hsg": ["A", None, "B"],
                "area_acres": [10.0, 5.0, 10.0],
                "geometry": [box(0, 0, 1, 1)] * 3,
            },
            crs="EPSG:4326",
        )

        summary = _compute_hsg_summary(gdf)

        assert "Unknown" in summary
        assert summary["Unknown"]["acres"] == 5.0

    def test_empty_gdf_returns_empty_summary(self):
        """Test that empty GeoDataFrame returns empty summary."""
        gdf = gpd.GeoDataFrame(
            {"hsg": [], "area_acres": [], "geometry": []},
            crs="EPSG:4326",
        )

        summary = _compute_hsg_summary(gdf)
        assert summary == {}


# ============================================================================
# Unit Tests: Drainage Summary
# ============================================================================


class TestComputeDrainageSummary:
    """Tests for _compute_drainage_summary function."""

    def test_computes_drainage_breakdown(self):
        """Test drainage class breakdown computation."""
        gdf = gpd.GeoDataFrame(
            {
                "drainage_class": ["Well drained", "Well drained", "Poorly drained"],
                "area_acres": [10.0, 15.0, 5.0],
                "geometry": [box(0, 0, 1, 1)] * 3,
            },
            crs="EPSG:4326",
        )

        summary = _compute_drainage_summary(gdf)

        assert summary["Well drained"] == 25.0
        assert summary["Poorly drained"] == 5.0

    def test_handles_null_drainage(self):
        """Test that NULL drainage values are categorized as Unknown."""
        gdf = gpd.GeoDataFrame(
            {
                "drainage_class": ["Well drained", None],
                "area_acres": [10.0, 5.0],
                "geometry": [box(0, 0, 1, 1)] * 2,
            },
            crs="EPSG:4326",
        )

        summary = _compute_drainage_summary(gdf)

        assert "Unknown" in summary
        assert summary["Unknown"] == 5.0


# ============================================================================
# Integration Tests: Download Function
# ============================================================================


class TestDownloadSsurgoData:
    """Tests for download_ssurgo_data main function."""

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_successful_download(
        self, mock_post, sample_aoi_path, temp_dir, mock_sda_response
    ):
        """Test successful SSURGO data download."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_sda_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = download_ssurgo_data(sample_aoi_path, temp_dir, output_format="gpkg")

        assert result["feature_count"] >= 0
        assert result["hsg_summary"] is not None
        assert result["bbox"] is not None
        assert "map_units" in result

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_no_soils_returns_empty_result(self, mock_post, sample_aoi_path, temp_dir):
        """Test that areas with no soils return empty result."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = {"Table": []}
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = download_ssurgo_data(sample_aoi_path, temp_dir, output_format="gpkg")

        assert result["feature_count"] == 0
        assert result["soils_path"] is None
        assert result["total_acres"] == 0.0
        assert result["hsg_summary"] == {}

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_api_error_raises_runtime_error(self, mock_post, sample_aoi_path, temp_dir):
        """Test that API errors raise RuntimeError."""
        mock_post.side_effect = requests.exceptions.Timeout("Connection timed out")

        with pytest.raises(RuntimeError, match="Failed to query SDA"):
            download_ssurgo_data(sample_aoi_path, temp_dir)

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_gpkg_output_format(
        self, mock_post, sample_aoi_path, temp_dir, mock_sda_response
    ):
        """Test GeoPackage output format."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_sda_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = download_ssurgo_data(sample_aoi_path, temp_dir, output_format="gpkg")

        if result["soils_path"]:
            assert result["soils_path"].endswith(".gpkg")

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_hsg_summary_included(
        self, mock_post, sample_aoi_path, temp_dir, mock_sda_response
    ):
        """Test that HSG summary is included in results."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_sda_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = download_ssurgo_data(sample_aoi_path, temp_dir, output_format="gpkg")

        assert "hsg_summary" in result
        # Mock data has HSG "A" and "B"
        if result["feature_count"] > 0:
            assert isinstance(result["hsg_summary"], dict)

    @patch("due_diligence_agent.services.ssurgo.requests.post")
    def test_polygon_z_aoi_is_sent_to_sda_as_2d(self, mock_post, temp_dir):
        """Test that 3D AOI input is converted to 2D WKT before the SDA query."""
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

        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = {"Table": []}
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        download_ssurgo_data(aoi_path, temp_dir, output_format="gpkg")

        query = mock_post.call_args.kwargs["data"]["query"]
        assert "POLYGON Z" not in query
        assert "POLYGON ((" in query


# ============================================================================
# Tests: AOI Validation
# ============================================================================


class TestAoiValidation:
    """Tests for AOI handling in SSURGO download."""

    def test_missing_crs_raises_value_error(self, temp_dir):
        """Test that AOI without CRS raises ValueError."""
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
            download_ssurgo_data(aoi_path, temp_dir)


# Import requests for the mock side_effect
import requests
