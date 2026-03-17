"""
Tests for the NWI (National Wetlands Inventory) download service.

Tests cover:
- API query handling
- Pagination
- Output file generation
- Error handling
"""

import os
import tempfile
import warnings
from typing import Generator
from unittest.mock import MagicMock, patch

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.services.nwi import download_nwi_data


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
def mock_nwi_response():
    """Create a mock NWI API response with two wetland features."""
    return {
        "type": "FeatureCollection",
        "features": [
            {
                "type": "Feature",
                "geometry": {
                    "type": "Polygon",
                    "coordinates": [
                        [
                            [-111.45, 33.45],
                            [-111.44, 33.45],
                            [-111.44, 33.46],
                            [-111.45, 33.46],
                            [-111.45, 33.45],
                        ]
                    ],
                },
                "properties": {
                    "Wetlands.ATTRIBUTE": "PEM1A",
                    "Wetlands.WETLAND_TYPE": "Freshwater Emergent Wetland",
                    "Wetlands.ACRES": 5.25,
                },
            },
            {
                "type": "Feature",
                "geometry": {
                    "type": "Polygon",
                    "coordinates": [
                        [
                            [-111.46, 33.44],
                            [-111.45, 33.44],
                            [-111.45, 33.45],
                            [-111.46, 33.45],
                            [-111.46, 33.44],
                        ]
                    ],
                },
                "properties": {
                    "Wetlands.ATTRIBUTE": "PFO1A",
                    "Wetlands.WETLAND_TYPE": "Freshwater Forested/Shrub Wetland",
                    "Wetlands.ACRES": 12.50,
                },
            },
        ],
    }


# ============================================================================
# Integration Tests: Download Function
# ============================================================================


class TestDownloadNwiData:
    """Tests for download_nwi_data main function."""

    @patch("due_diligence_agent.services.nwi.requests.post")
    def test_successful_download(
        self, mock_post, sample_aoi_path, temp_dir, mock_nwi_response
    ):
        """Test successful NWI data download."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_nwi_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with patch("due_diligence_agent.services.nwi._query_nwi_count", return_value=2):
            result = download_nwi_data(sample_aoi_path, temp_dir)

        assert result["feature_count"] == 2
        assert result["wetlands_path"] is not None
        assert result["wetlands_path"].endswith(".shp")
        assert os.path.exists(result["wetlands_path"])
        assert "PEM1A" in result["wetland_types"]
        assert "PFO1A" in result["wetland_types"]
        assert result["total_acres"] == pytest.approx(17.75)
        assert result["bbox"] is not None

    @patch("due_diligence_agent.services.nwi.requests.post")
    def test_no_wetlands_returns_empty_result(self, mock_post, sample_aoi_path, temp_dir):
        """Test that areas with no wetlands return empty result."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = {"type": "FeatureCollection", "features": []}
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with patch("due_diligence_agent.services.nwi._query_nwi_count", return_value=0):
            result = download_nwi_data(sample_aoi_path, temp_dir)

        assert result["feature_count"] == 0
        assert result["wetlands_path"] is None
        assert result["wetland_types"] == []
        assert result["total_acres"] == 0.0
        assert result["bbox"] is not None

    @patch("due_diligence_agent.services.nwi.requests.post")
    def test_api_error_raises_runtime_error(self, mock_post, sample_aoi_path, temp_dir):
        """Test that API errors raise RuntimeError."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = {"error": {"message": "Service unavailable"}}
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with pytest.raises(RuntimeError, match="NWI API error"):
            download_nwi_data(sample_aoi_path, temp_dir)

    @patch("due_diligence_agent.services.nwi.requests.post")
    def test_gpkg_output_format(
        self, mock_post, sample_aoi_path, temp_dir, mock_nwi_response
    ):
        """Test GeoPackage output format."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_nwi_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with patch("due_diligence_agent.services.nwi._query_nwi_count", return_value=2):
            result = download_nwi_data(sample_aoi_path, temp_dir, output_format="gpkg")

        assert result["wetlands_path"].endswith(".gpkg")
        assert os.path.exists(result["wetlands_path"])

    @patch("due_diligence_agent.services.nwi.requests.post")
    def test_column_names_are_cleaned(
        self, mock_post, sample_aoi_path, temp_dir, mock_nwi_response
    ):
        """Test that output file has cleaned column names."""
        mock_response = MagicMock()
        mock_response.status_code = 200
        mock_response.json.return_value = mock_nwi_response
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with patch("due_diligence_agent.services.nwi._query_nwi_count", return_value=2):
            result = download_nwi_data(sample_aoi_path, temp_dir)

        # Read the output file and check column names
        output_gdf = gpd.read_file(result["wetlands_path"])
        assert "ATTRIBUTE" in output_gdf.columns
        assert "WET_TYPE" in output_gdf.columns
        assert output_gdf["WET_TYPE"].tolist() == [
            "Freshwater Emergent Wetland",
            "Freshwater Forested/Shrub Wetland",
        ]
        assert "WETLAND_TY" not in output_gdf.columns
        assert "Wetlands.ATTRIBUTE" not in output_gdf.columns


# ============================================================================
# Tests: AOI Validation
# ============================================================================


class TestAoiValidation:
    """Tests for AOI handling in NWI download."""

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

        with pytest.raises(ValueError, match="coordinate reference system"):
            download_nwi_data(aoi_path, temp_dir)
