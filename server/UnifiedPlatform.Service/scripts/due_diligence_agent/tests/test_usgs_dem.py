"""
Tests for the USGS 3DEP DEM downloader module.

Tests cover:
- URL parsing and coordinate extraction
- Tile filtering logic
- API query handling (success, empty, error)
- Download handling (success, existing, error, partial files)
- Mosaic creation
- AOI validation (missing CRS, non-polygon geometries)
"""

import json
import os
import tempfile
import warnings
from unittest.mock import MagicMock, patch

import geopandas as gpd
import pytest
from shapely.geometry import LineString, Point, Polygon, box

from due_diligence_agent.services.usgs_dem import (
    _detect_utm_zone,
    _filter_tiles_by_aoi,
    _get_tile_urls_from_workunit,
    _parse_tile_coords,
    _query_3dep_index,
    download_usgs_dem,
)


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def sample_aoi_gdf():
    """Create a sample AOI GeoDataFrame in WGS84."""
    # Small polygon in Arizona (UTM Zone 12N)
    polygon = box(-111.5, 33.4, -111.4, 33.5)
    gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
    return gdf


@pytest.fixture
def sample_esri_geom():
    """Create a sample Esri geometry dict."""
    return {
        "rings": [[[-111.5, 33.4], [-111.4, 33.4], [-111.4, 33.5], [-111.5, 33.5], [-111.5, 33.4]]],
        "spatialReference": {"wkid": 4326},
    }


@pytest.fixture
def sample_workunit():
    """Create a sample workunit metadata dict."""
    return {
        "workunit": "AZ_Maricopa_2020",
        "project": "3DEP",
        "ql": "QL2",
        "dem_gsd_meters": 1,
        "sourcedem_link": "https://example.com?prefix=USGS_LPC_AZ_Maricopa_2020",
        "metadata_link": "https://example.com/metadata",
    }


@pytest.fixture
def temp_dir():
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


# ============================================================================
# Unit Tests: URL Parsing and Coordinate Extraction
# ============================================================================


class TestParseTileCoords:
    """Tests for _parse_tile_coords function."""

    def test_valid_filename_extracts_coords(self):
        """Test that valid OPR filename extracts correct coordinates."""
        filename = "USGS_OPR_AZ_Maricopa_2020_w0366n3737.tif"
        result = _parse_tile_coords(filename)
        assert result == (366000, 3737000)

    def test_valid_filename_lowercase(self):
        """Test that lowercase filenames are handled."""
        filename = "usgs_opr_az_maricopa_2020_w0400n3700.tif"
        result = _parse_tile_coords(filename)
        assert result == (400000, 3700000)

    def test_invalid_filename_returns_none(self):
        """Test that invalid filenames return None."""
        filename = "some_random_file.tif"
        result = _parse_tile_coords(filename)
        assert result is None

    def test_empty_filename_returns_none(self):
        """Test that empty filename returns None."""
        result = _parse_tile_coords("")
        assert result is None

    def test_partial_match_returns_none(self):
        """Test that partial coordinate patterns return None."""
        filename = "USGS_OPR_w0366.tif"
        result = _parse_tile_coords(filename)
        assert result is None

    def test_numeric_trailing_coords(self):
        """Test that trailing numeric coordinate patterns are handled."""
        filename = "USGS_OPR_demo_dem_254500_3833000.tif"
        result = _parse_tile_coords(filename)
        assert result == (254500, 3833000)

    def test_compact_digit_coords(self):
        """Test that compact coordinate strings are parsed with scaling."""
        filename = "USGS_OPR_CA_LosAngeles_B23_11SLU034000381900.tif"
        result = _parse_tile_coords(filename)
        assert result == (340000, 3819000)


# ============================================================================
# Unit Tests: UTM Zone Detection
# ============================================================================


class TestDetectUtmZone:
    """Tests for _detect_utm_zone function."""

    def test_arizona_returns_zone_12n(self, sample_aoi_gdf):
        """Test that Arizona coordinates return UTM Zone 12N."""
        result = _detect_utm_zone(sample_aoi_gdf)
        assert result == "EPSG:32612"

    def test_california_returns_zone_11n(self):
        """Test that California coordinates return UTM Zone 11N."""
        polygon = box(-118.5, 34.0, -118.4, 34.1)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        result = _detect_utm_zone(gdf)
        assert result == "EPSG:32611"

    def test_southern_hemisphere(self):
        """Test that southern hemisphere coordinates return correct zone."""
        polygon = box(-70.0, -33.5, -69.9, -33.4)
        gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
        result = _detect_utm_zone(gdf)
        # Should be zone 19S (32719)
        assert result == "EPSG:32719"


# ============================================================================
# Unit Tests: Tile Filtering
# ============================================================================


class TestFilterTilesByAoi:
    """Tests for _filter_tiles_by_aoi function."""

    @patch("due_diligence_agent.services.usgs_dem._read_raster_tile_info")
    def test_filters_intersecting_tiles(self, mock_read, sample_aoi_gdf):
        """Test that only intersecting tiles are returned."""
        # Create tile URLs with coordinates that may or may not intersect
        tile_urls = [
            "https://example.com/USGS_OPR_w0400n3700.tif",  # May intersect
            "https://example.com/USGS_OPR_w0001n0001.tif",  # Won't intersect
        ]

        info_map = {
            tile_urls[0]: {
                "url": tile_urls[0],
                "crs": "EPSG:4326",
                "bounds": (-111.45, 33.45, -111.44, 33.46),
                "tile_size": 0.01,
            },
            tile_urls[1]: {
                "url": tile_urls[1],
                "crs": "EPSG:4326",
                "bounds": (0.0, 0.0, 1.0, 1.0),
                "tile_size": 1.0,
            },
        }

        mock_read.side_effect = lambda url: info_map.get(url)

        result = _filter_tiles_by_aoi(tile_urls, sample_aoi_gdf)

        assert set(result) == {tile_urls[0]}

    def test_empty_input_returns_empty(self, sample_aoi_gdf):
        """Test that empty input returns empty list."""
        result = _filter_tiles_by_aoi([], sample_aoi_gdf)
        assert result == []

    def test_empty_input_returns_tuple_when_requested(self, sample_aoi_gdf):
        """Test that empty input returns tuple when return_tile_info=True."""
        result = _filter_tiles_by_aoi([], sample_aoi_gdf, return_tile_info=True)
        assert result == ([], [])

    @patch("due_diligence_agent.services.usgs_dem._read_raster_tile_info")
    def test_no_metadata_returns_empty(self, mock_read, sample_aoi_gdf):
        """Test that missing metadata returns empty list."""
        tile_urls = [
            "https://example.com/random_file.tif",
            "https://example.com/another_file.tif",
        ]
        mock_read.return_value = None
        result = _filter_tiles_by_aoi(tile_urls, sample_aoi_gdf)
        assert result == []

    @patch("due_diligence_agent.services.usgs_dem._read_laz_tile_info")
    def test_filters_laz_tiles_by_header(self, mock_read, sample_aoi_gdf):
        """Test that LAZ header bounds are used for filtering."""
        tile_urls = [
            "https://example.com/tile1.laz",
            "https://example.com/tile2.laz",
        ]

        info_map = {
            tile_urls[0]: {
                "url": tile_urls[0],
                "bounds": (-111.45, 33.45, -111.44, 33.46),
            },
            tile_urls[1]: {
                "url": tile_urls[1],
                "bounds": (0.0, 0.0, 1.0, 1.0),
            },
        }

        mock_read.side_effect = lambda url: info_map.get(url)

        result = _filter_tiles_by_aoi(
            tile_urls,
            sample_aoi_gdf,
            tile_crs_hint="EPSG:4326",
        )

        assert set(result) == {tile_urls[0]}


# ============================================================================
# Integration Tests: API Query Handling
# ============================================================================


class TestQuery3depIndex:
    """Tests for _query_3dep_index function."""

    @patch("due_diligence_agent.services.usgs_dem.requests.post")
    def test_successful_query_returns_workunits(self, mock_post, sample_esri_geom):
        """Test that successful API response returns workunits."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "features": [
                {
                    "attributes": {
                        "workunit": "AZ_Test_2020",
                        "project": "3DEP",
                        "ql": "QL2",
                        "dem_gsd_meters": 1,
                        "sourcedem_link": "https://example.com?prefix=test",
                        "metadata_link": "https://example.com/meta",
                    }
                }
            ]
        }
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = _query_3dep_index(sample_esri_geom)

        assert len(result) == 1
        assert result[0]["workunit"] == "AZ_Test_2020"

    @patch("due_diligence_agent.services.usgs_dem.requests.post")
    def test_empty_response_returns_empty_list(self, mock_post, sample_esri_geom):
        """Test that empty API response returns empty list."""
        mock_response = MagicMock()
        mock_response.json.return_value = {"features": []}
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = _query_3dep_index(sample_esri_geom)

        assert result == []

    @patch("due_diligence_agent.services.usgs_dem.requests.post")
    def test_api_error_raises_runtime_error(self, mock_post, sample_esri_geom):
        """Test that API error response raises RuntimeError."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "error": {"message": "Invalid geometry", "details": []}
        }
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        with pytest.raises(RuntimeError, match="USGS 3DEP API error"):
            _query_3dep_index(sample_esri_geom)

    @patch("due_diligence_agent.services.usgs_dem.requests.post")
    def test_network_error_retries_and_raises(self, mock_post, sample_esri_geom):
        """Test that network errors trigger retries and eventually raise."""
        import requests as req

        mock_post.side_effect = req.exceptions.Timeout("Connection timed out")

        with pytest.raises(RuntimeError, match="Failed to query USGS 3DEP API"):
            _query_3dep_index(sample_esri_geom)

        # Should have retried 3 times
        assert mock_post.call_count == 3

    @patch("due_diligence_agent.services.usgs_dem.requests.post")
    def test_filters_workunits_without_sourcedem_link(self, mock_post, sample_esri_geom):
        """Test that workunits without sourcedem_link are filtered out."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "features": [
                {
                    "attributes": {
                        "workunit": "AZ_NoLink",
                        "project": "3DEP",
                        "ql": "QL2",
                        "dem_gsd_meters": 1,
                        "sourcedem_link": None,
                        "metadata_link": "https://example.com/meta",
                    }
                },
                {
                    "attributes": {
                        "workunit": "AZ_WithLink",
                        "project": "3DEP",
                        "ql": "QL2",
                        "dem_gsd_meters": 1,
                        "sourcedem_link": "https://example.com?prefix=test",
                        "metadata_link": "https://example.com/meta",
                    }
                },
            ]
        }
        mock_response.raise_for_status = MagicMock()
        mock_post.return_value = mock_response

        result = _query_3dep_index(sample_esri_geom)

        assert len(result) == 1
        assert result[0]["workunit"] == "AZ_WithLink"


# ============================================================================
# Integration Tests: Tile URL Retrieval
# ============================================================================


class TestGetTileUrlsFromWorkunit:
    """Tests for _get_tile_urls_from_workunit function."""

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_successful_fetch_returns_urls(self, mock_get, sample_workunit):
        """Test that successful fetch returns tile URLs."""
        mock_response = MagicMock()
        mock_response.text = (
            "https://example.com/tile1.tif\n"
            "https://example.com/tile2.tif\n"
            "https://example.com/metadata.xml\n"
        )
        mock_response.raise_for_status = MagicMock()
        mock_get.return_value = mock_response

        result = _get_tile_urls_from_workunit(sample_workunit)

        assert len(result) == 2
        assert all(url.endswith(".tif") for url in result)

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_network_error_returns_empty(self, mock_get, sample_workunit):
        """Test that network errors return empty list gracefully."""
        import requests as req

        mock_get.side_effect = req.exceptions.ConnectionError("Network error")

        result = _get_tile_urls_from_workunit(sample_workunit)

        assert result == []

    def test_missing_prefix_returns_empty(self):
        """Test that workunit without prefix returns empty list."""
        workunit = {
            "sourcedem_link": "https://example.com/no-prefix-here",
        }
        result = _get_tile_urls_from_workunit(workunit)
        assert result == []


# ============================================================================
# Integration Tests: Download Handling
# ============================================================================


class TestDownloadUsgsdem:
    """Tests for download_usgs_dem main function."""

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_successful_download_returns_results(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """Test that successful download returns expected results dict."""
        # Setup mocks
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "metadata_link": "https://example.com/meta",
            }
        ]
        mock_get_urls.return_value = ["https://example.com/tile1.tif"]
        mock_filter.return_value = (["https://example.com/tile1.tif"], [])
        mock_download.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        result = download_usgs_dem("fake_aoi.shp", temp_dir)

        assert "tiles" in result
        assert "mosaic" in result
        assert "tiles_folder" in result
        assert "mosaic_path" in result
        assert "manifest_path" in result

    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_no_workunits_raises_value_error(
        self, mock_validate, mock_query, sample_aoi_gdf, temp_dir
    ):
        """Test that no workunits found raises ValueError."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = []

        with pytest.raises(ValueError, match="No OPR workunits found"):
            download_usgs_dem("fake_aoi.shp", temp_dir)

    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_no_intersecting_tiles_raises_value_error(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        sample_aoi_gdf,
        temp_dir,
    ):
        """Test that no intersecting tiles raises ValueError."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "metadata_link": "https://example.com/meta",
            }
        ]
        mock_get_urls.return_value = ["https://example.com/tile1.tif"]
        mock_filter.return_value = ([], [])  # No tiles intersect

        with pytest.raises(ValueError, match="No tiles intersect the AOI"):
            download_usgs_dem("fake_aoi.shp", temp_dir)

    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_api_failure_raises_runtime_error(
        self, mock_validate, mock_query, sample_aoi_gdf, temp_dir
    ):
        """Test that API failure propagates as RuntimeError."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.side_effect = RuntimeError("API is down")

        with pytest.raises(RuntimeError, match="API is down"):
            download_usgs_dem("fake_aoi.shp", temp_dir)

    def test_missing_crs_raises_value_error(self, temp_dir):
        """Test that AOI without CRS raises ValueError in full pipeline."""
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
            download_usgs_dem(aoi_path, temp_dir)

    def test_linestring_aoi_raises_value_error(self, temp_dir):
        """Test that LineString AOI raises ValueError in full pipeline."""
        line = LineString([(-111.5, 33.4), (-111.4, 33.5)])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "line_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="could not be converted to polygon geometry"):
            download_usgs_dem(aoi_path, temp_dir)

    def test_point_aoi_raises_value_error(self, temp_dir):
        """Test that Point AOI raises ValueError in full pipeline."""
        point = Point(-111.5, 33.4)
        gdf = gpd.GeoDataFrame({"geometry": [point]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "point_aoi.shp")
        gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="polygon geometries or closed polyline boundaries"):
            download_usgs_dem(aoi_path, temp_dir)


# ============================================================================
# Integration Tests: Partial Download Handling
# ============================================================================


class TestPartialDownloadHandling:
    """Tests for handling interrupted/partial downloads."""

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_partial_file_cleanup(self, mock_get, temp_dir):
        """Test that partial files are cleaned up on download error."""
        from due_diligence_agent.services.usgs_dem import _download_tile
        import requests as req

        # Simulate a connection error mid-download
        mock_response = MagicMock()
        mock_response.headers = {"content-length": "1000000"}
        mock_response.iter_content.side_effect = req.exceptions.ChunkedEncodingError(
            "Connection broken"
        )
        mock_response.raise_for_status = MagicMock()
        mock_get.return_value = mock_response

        local_path, status = _download_tile("https://example.com/tile.tif", temp_dir)

        assert status == "error"
        assert local_path is None
        # Partial file should be cleaned up
        partial_path = os.path.join(temp_dir, "tile.tif.part")
        assert not os.path.exists(partial_path)

    def test_existing_file_skipped(self, temp_dir):
        """Test that existing valid files are skipped."""
        from due_diligence_agent.services.usgs_dem import _download_tile

        # Create a fake existing file > 1MB
        tile_path = os.path.join(temp_dir, "existing_tile.tif")
        with open(tile_path, "wb") as f:
            f.write(b"x" * 1100000)  # 1.1 MB

        local_path, status = _download_tile(
            "https://example.com/existing_tile.tif", temp_dir
        )

        assert status == "exists"
        assert local_path == tile_path


# ============================================================================
# Integration Tests: Mosaic Creation
# ============================================================================


class TestCreateMosaic:
    """Tests for _create_mosaic function."""

    def test_no_valid_tiles_raises_value_error(self, temp_dir):
        """Test that no valid tiles raises ValueError."""
        from due_diligence_agent.services.usgs_dem import _create_mosaic

        results = [
            {"local_path": None, "status": "error", "dem_gsd_meters": 1},
            {"local_path": None, "status": "error", "dem_gsd_meters": 1},
        ]

        with pytest.raises(ValueError, match="No valid tiles to mosaic"):
            _create_mosaic(results, os.path.join(temp_dir, "mosaic.tif"))

    def test_all_error_tiles_raises_value_error(self, temp_dir):
        """Test that all error tiles raises ValueError."""
        from due_diligence_agent.services.usgs_dem import _create_mosaic

        results = [
            {
                "local_path": "/fake/path.tif",
                "status": "error",
                "dem_gsd_meters": 1,
            },
        ]

        with pytest.raises(ValueError, match="No valid tiles to mosaic"):
            _create_mosaic(results, os.path.join(temp_dir, "mosaic.tif"))


# ============================================================================
# Unit Tests: LAZ File Extension Filtering
# ============================================================================


class TestGetTileUrlsLazFiltering:
    """Tests for _get_tile_urls_from_workunit LAZ file filtering."""

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_laz_extension_returns_laz_files(self, mock_get):
        """Test that file_extension='laz' returns only LAZ files."""
        # Workunit with lpc_link for LAZ files
        workunit_with_lpc = {
            "workunit": "AZ_Test_2020",
            "sourcedem_link": "https://example.com?prefix=test",
            "lpc_link": "https://rockyweb.example.com/LPC/test",
        }
        mock_response = MagicMock()
        mock_response.text = (
            "https://example.com/tile1.laz\n"
            "https://example.com/tile2.laz\n"
            "https://example.com/metadata.xml\n"
        )
        mock_response.raise_for_status = MagicMock()
        mock_get.return_value = mock_response

        result = _get_tile_urls_from_workunit(workunit_with_lpc, file_extension="laz")

        assert len(result) == 2
        assert all(url.endswith(".laz") for url in result)

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_tif_extension_default_returns_tif_files(self, mock_get, sample_workunit):
        """Test that default file_extension returns only TIF files."""
        mock_response = MagicMock()
        mock_response.text = (
            "https://example.com/tile1.tif\n"
            "https://example.com/tile1.laz\n"
            "https://example.com/tile2.tif\n"
        )
        mock_response.raise_for_status = MagicMock()
        mock_get.return_value = mock_response

        result = _get_tile_urls_from_workunit(sample_workunit)

        assert len(result) == 2
        assert all(url.endswith(".tif") for url in result)

    @patch("due_diligence_agent.services.usgs_dem.requests.get")
    def test_no_laz_files_returns_empty(self, mock_get):
        """Test that no LAZ files in listing returns empty list."""
        workunit_with_lpc = {
            "workunit": "AZ_Test_2020",
            "sourcedem_link": "https://example.com?prefix=test",
            "lpc_link": "https://rockyweb.example.com/LPC/test",
        }
        mock_response = MagicMock()
        mock_response.text = (
            "https://example.com/tile1.tif\n"
            "https://example.com/tile2.tif\n"
        )
        mock_response.raise_for_status = MagicMock()
        mock_get.return_value = mock_response

        result = _get_tile_urls_from_workunit(workunit_with_lpc, file_extension="laz")

        assert result == []

    def test_missing_lpc_link_returns_empty(self, sample_workunit):
        """Test that workunit without lpc_link returns empty list for LAZ."""
        # sample_workunit doesn't have lpc_link
        result = _get_tile_urls_from_workunit(sample_workunit, file_extension="laz")
        assert result == []


# ============================================================================
# Integration Tests: LAZ Download with include_laz Parameter
# ============================================================================


class TestDownloadUsgsdemWithLaz:
    """Tests for download_usgs_dem with include_laz parameter."""

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_downloads_laz_files(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """Test that include_laz=True downloads LAZ files."""
        # Setup mocks
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "metadata_link": "https://example.com/meta",
            }
        ]

        # Return different URLs based on file_extension parameter
        def get_urls_side_effect(wu, file_extension="tif"):
            if file_extension == "tif":
                return ["https://example.com/tile1.tif"]
            elif file_extension == "laz":
                return ["https://example.com/tile1.laz"]
            return []

        mock_get_urls.side_effect = get_urls_side_effect

        def filter_side_effect(urls, gdf, **kwargs):
            if kwargs.get("return_tile_info"):
                return (urls, [])
            return urls

        mock_filter.side_effect = filter_side_effect

        # Different download results for TIF and LAZ
        tif_result = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        laz_result = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.laz",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "laz_tiles", "tile1.laz"),
                "status": "downloaded",
            }
        ]
        mock_download.side_effect = [tif_result, laz_result]

        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        with patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._collect_tnm_laz_candidates_for_aoi",
            return_value=[],
        ), patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._filter_tnm_candidates_by_aoi",
            return_value=[],
        ):
            result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=True)

        # Verify LAZ results are included
        assert "laz_tiles" in result
        assert "laz_folder" in result
        assert "laz_manifest_path" in result
        assert len(result["laz_tiles"]) == 1
        assert result["laz_tiles"][0]["url"].endswith(".laz")

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_prefers_tnm_candidates(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """TNM candidates should be used for LAZ filtering before legacy listing."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "lpc_link": "https://example.com/lpc",
                "metadata_link": "https://example.com/meta",
            }
        ]

        def get_urls_side_effect(wu, file_extension="tif"):
            if file_extension == "tif":
                return ["https://example.com/tile1.tif"]
            return ["https://example.com/legacy_tile.laz"]

        mock_get_urls.side_effect = get_urls_side_effect

        tnm_urls = [
            "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/AZ_Project/AZ_Test_1/LAZ/candidate1.laz",
            "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/AZ_Project/AZ_Test_1/LAZ/candidate2.laz",
        ]

        def filter_side_effect(urls, gdf, **kwargs):
            if kwargs.get("return_tile_info"):
                return (
                    urls,
                    [
                        {
                            "url": urls[0],
                            "crs": "EPSG:4326",
                            "bounds": (-111.45, 33.45, -111.44, 33.46),
                            "tile_size": 0.01,
                        }
                    ],
                )
            return urls

        mock_filter.side_effect = filter_side_effect

        tif_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        laz_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": tnm_urls[0],
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "laz_tiles", "candidate1.laz"),
                "status": "downloaded",
            },
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": tnm_urls[1],
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "laz_tiles", "candidate2.laz"),
                "status": "downloaded",
            },
        ]
        mock_download.side_effect = [tif_result, laz_result]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        tnm_candidates = [
            {
                "url": tnm_urls[0],
                "bounding_box": (-111.45, 33.45, -111.44, 33.46),
                "project": "AZ_Project",
                "workunit": "AZ_Test_1",
            },
            {
                "url": tnm_urls[1],
                "bounding_box": (-111.45, 33.46, -111.44, 33.47),
                "project": "AZ_Project",
                "workunit": "AZ_Test_1",
            },
        ]

        with patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._collect_tnm_laz_candidates_for_aoi",
            return_value=tnm_candidates,
        ), patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._filter_tnm_candidates_by_aoi",
            return_value=tnm_candidates,
        ):
            result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=True)

        # Ensure LAZ calls used TNM candidate URLs.
        laz_filter_calls = [
            call
            for call in mock_filter.call_args_list
            if not call.kwargs.get("return_tile_info")
        ]
        assert any(call.args[0] == tnm_urls for call in laz_filter_calls)

        # Ensure legacy LAZ listing was not used.
        assert not any(
            call.kwargs.get("file_extension") == "laz"
            for call in mock_get_urls.call_args_list
        )

        assert len(result["laz_tiles"]) == 2
        assert result["laz_tiles"][0]["workunit"] == "AZ_Test_1"
        assert result["laz_tiles"][0]["project"] == "AZ_Project"

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_tnm_mapping_failure_falls_back_to_legacy(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """If TNM candidates cannot map to queried workunits, legacy LAZ listing is used."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "lpc_link": "https://example.com/lpc",
                "metadata_link": "https://example.com/meta",
            }
        ]

        def get_urls_side_effect(wu, file_extension="tif"):
            if file_extension == "tif":
                return ["https://example.com/tile1.tif"]
            return ["https://example.com/fallback_tile.laz"]

        mock_get_urls.side_effect = get_urls_side_effect

        def filter_side_effect(urls, gdf, **kwargs):
            if kwargs.get("return_tile_info"):
                return (
                    urls,
                    [
                        {
                            "url": urls[0],
                            "crs": "EPSG:4326",
                            "bounds": (-111.45, 33.45, -111.44, 33.46),
                            "tile_size": 0.01,
                        }
                    ],
                )
            return urls

        mock_filter.side_effect = filter_side_effect

        tif_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        laz_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/fallback_tile.laz",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "laz_tiles", "fallback_tile.laz"),
                "status": "downloaded",
            }
        ]
        mock_download.side_effect = [tif_result, laz_result]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        # Candidate project/workunit do not map to the queried workunit.
        tnm_candidates = [
            {
                "url": "https://example.com/unmapped_candidate.laz",
                "bounding_box": (-111.45, 33.45, -111.44, 33.46),
                "project": "OTHER_PROJECT",
                "workunit": "OTHER_WORKUNIT",
            }
        ]

        with patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._collect_tnm_laz_candidates_for_aoi",
            return_value=tnm_candidates,
        ), patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._filter_tnm_candidates_by_aoi",
            return_value=tnm_candidates,
        ):
            result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=True)

        assert any(
            call.kwargs.get("file_extension") == "laz"
            for call in mock_get_urls.call_args_list
        )
        assert result["laz_tiles"][0]["url"] == "https://example.com/fallback_tile.laz"

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_uses_tnm_candidates_for_workunit_without_dem_tiles(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """TNM LAZ candidates should still map for workunits with zero DEM tiles after AOI filtering."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_WithDEM",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=withdem",
                "lpc_link": "https://example.com/lpc_withdem",
                "metadata_link": "https://example.com/meta_withdem",
            },
            {
                "workunit": "AZ_NoDEM",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=nodem",
                "lpc_link": "https://example.com/lpc_nodem",
                "metadata_link": "https://example.com/meta_nodem",
            },
        ]

        def get_urls_side_effect(wu, file_extension="tif"):
            if file_extension == "tif":
                if wu["workunit"] == "AZ_WithDEM":
                    return ["https://example.com/withdem_tile.tif"]
                return ["https://example.com/nodem_tile.tif"]
            return []

        mock_get_urls.side_effect = get_urls_side_effect

        def filter_side_effect(urls, gdf, **kwargs):
            if kwargs.get("return_tile_info"):
                if urls and urls[0].endswith("nodem_tile.tif"):
                    return ([], [])
                return (
                    urls,
                    [
                        {
                            "url": urls[0],
                            "crs": "EPSG:4326",
                            "bounds": (-111.45, 33.45, -111.44, 33.46),
                            "tile_size": 0.01,
                        }
                    ],
                )
            return urls

        mock_filter.side_effect = filter_side_effect

        tnm_laz_url = (
            "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/"
            "Projects/AZ_Project/AZ_NoDEM/LAZ/candidate_nodem.laz"
        )
        tnm_candidates = [
            {
                "url": tnm_laz_url,
                "bounding_box": (-111.45, 33.45, -111.44, 33.46),
                "project": "AZ_Project",
                "workunit": "AZ_NoDEM",
            }
        ]

        tif_result = [
            {
                "workunit": "AZ_WithDEM",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/withdem_tile.tif",
                "metadata_link": "https://example.com/meta_withdem",
                "local_path": os.path.join(temp_dir, "tiles", "withdem_tile.tif"),
                "status": "downloaded",
            }
        ]
        laz_result = [
            {
                "workunit": "AZ_NoDEM",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": tnm_laz_url,
                "metadata_link": "https://example.com/meta_nodem",
                "local_path": os.path.join(
                    temp_dir, "laz_tiles", "candidate_nodem.laz"
                ),
                "status": "downloaded",
            }
        ]
        mock_download.side_effect = [tif_result, laz_result]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        with patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._collect_tnm_laz_candidates_for_aoi",
            return_value=tnm_candidates,
        ), patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._filter_tnm_candidates_by_aoi",
            return_value=tnm_candidates,
        ):
            result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=True)

        assert len(result["laz_tiles"]) == 1
        assert result["laz_tiles"][0]["url"] == tnm_laz_url
        assert result["laz_tiles"][0]["workunit"] == "AZ_NoDEM"

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_tnm_error_falls_back_to_legacy(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """TNM request errors should trigger legacy LAZ discovery."""
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "lpc_link": "https://example.com/lpc",
                "metadata_link": "https://example.com/meta",
            }
        ]

        def get_urls_side_effect(wu, file_extension="tif"):
            if file_extension == "tif":
                return ["https://example.com/tile1.tif"]
            return ["https://example.com/fallback_tile.laz"]

        mock_get_urls.side_effect = get_urls_side_effect

        def filter_side_effect(urls, gdf, **kwargs):
            if kwargs.get("return_tile_info"):
                return (
                    urls,
                    [
                        {
                            "url": urls[0],
                            "crs": "EPSG:4326",
                            "bounds": (-111.45, 33.45, -111.44, 33.46),
                            "tile_size": 0.01,
                        }
                    ],
                )
            return urls

        mock_filter.side_effect = filter_side_effect

        tif_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        laz_result = [
            {
                "workunit": "AZ_Test_1",
                "project": "AZ_Project",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/fallback_tile.laz",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "laz_tiles", "fallback_tile.laz"),
                "status": "downloaded",
            }
        ]
        mock_download.side_effect = [tif_result, laz_result]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        with patch(
            "due_diligence_agent.services.usgs_dem.laz_collection._collect_tnm_laz_candidates_for_aoi",
            side_effect=RuntimeError("TNM unavailable"),
        ):
            result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=True)

        assert any(
            call.kwargs.get("file_extension") == "laz"
            for call in mock_get_urls.call_args_list
        )
        assert result["laz_tiles"][0]["url"].endswith(".laz")

    @patch("due_diligence_agent.services.usgs_dem._create_mosaic")
    @patch("due_diligence_agent.services.usgs_dem._download_tiles")
    @patch("due_diligence_agent.services.usgs_dem._filter_tiles_by_aoi")
    @patch("due_diligence_agent.services.usgs_dem._get_tile_urls_from_workunit")
    @patch("due_diligence_agent.services.usgs_dem._query_3dep_index")
    @patch("due_diligence_agent.services.usgs_dem.validate_aoi")
    def test_include_laz_false_excludes_laz_keys(
        self,
        mock_validate,
        mock_query,
        mock_get_urls,
        mock_filter,
        mock_download,
        mock_mosaic,
        sample_aoi_gdf,
        temp_dir,
    ):
        """Test that include_laz=False does not include LAZ keys in result."""
        # Setup mocks
        mock_validate.return_value = sample_aoi_gdf
        mock_query.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "sourcedem_link": "https://example.com?prefix=test",
                "metadata_link": "https://example.com/meta",
            }
        ]
        mock_get_urls.return_value = ["https://example.com/tile1.tif"]
        mock_filter.return_value = (["https://example.com/tile1.tif"], [])
        mock_download.return_value = [
            {
                "workunit": "AZ_Test",
                "project": "3DEP",
                "ql": "QL2",
                "dem_gsd_meters": 1,
                "url": "https://example.com/tile1.tif",
                "metadata_link": "https://example.com/meta",
                "local_path": os.path.join(temp_dir, "tiles", "tile1.tif"),
                "status": "downloaded",
            }
        ]
        mock_mosaic.return_value = {
            "output_path": os.path.join(temp_dir, "mosaic.tif"),
            "shape": (1000, 1000),
            "crs": "EPSG:32612",
            "resolution": 1,
            "min_elevation": 300.0,
            "max_elevation": 500.0,
            "mean_elevation": 400.0,
            "file_size_mb": 10.0,
        }

        result = download_usgs_dem("fake_aoi.shp", temp_dir, include_laz=False)

        # Verify LAZ keys are not in result
        assert "laz_tiles" not in result
        assert "laz_folder" not in result
        assert "laz_manifest_path" not in result

        # Verify DEM keys are present
        assert "tiles" in result
        assert "mosaic" in result
