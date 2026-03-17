"""
Tests for the FEMA flood hazard analyzer module.

Tests cover:
- Zone area calculations
- Zone classification (SFHA, floodway, coastal)
- Zone description lookup
- Constraint flag generation
- FIRM panel extraction
- AOI validation (missing CRS, non-polygon geometries)
- Error handling (missing data, invalid paths)
"""

import os
import tempfile
import warnings

import geopandas as gpd
import pytest
from shapely.geometry import LineString, Point, Polygon, box

from due_diligence_agent.analyzers.flood_analyzer import (
    _build_constraints,
    _calculate_area_acres,
    _clip_to_aoi,
    _get_zone_description,
    _is_floodway,
    analyze_flood_hazards,
)
from due_diligence_agent.analyzers._flood_constants import (
    COASTAL_ZONES,
    SFHA_ZONES,
    ZONE_DESCRIPTIONS,
)


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def sample_aoi_gdf():
    """Create a sample AOI GeoDataFrame in WGS84."""
    polygon = box(-111.5, 33.4, -111.4, 33.5)
    gdf = gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")
    return gdf


@pytest.fixture
def sample_flood_zones_gdf():
    """Create sample flood zone data with various zone types."""
    # Create flood zones that intersect the sample AOI
    zones = [
        {
            "geometry": box(-111.48, 33.42, -111.42, 33.48),
            "FLD_ZONE": "AE",
            "ZONE_SUBTY": None,
            "SFHA_TF": "T",
        },
        {
            "geometry": box(-111.46, 33.44, -111.44, 33.46),
            "FLD_ZONE": "AE",
            "ZONE_SUBTY": "FLOODWAY",
            "SFHA_TF": "T",
        },
        {
            "geometry": box(-111.5, 33.4, -111.48, 33.42),
            "FLD_ZONE": "X",
            "ZONE_SUBTY": "0.2 PCT ANNUAL CHANCE FLOOD HAZARD",
            "SFHA_TF": "F",
        },
        {
            "geometry": box(-111.42, 33.48, -111.4, 33.5),
            "FLD_ZONE": "X",
            "ZONE_SUBTY": None,
            "SFHA_TF": "F",
        },
    ]
    gdf = gpd.GeoDataFrame(zones, crs="EPSG:4326")
    return gdf


@pytest.fixture
def sample_firm_panels_gdf():
    """Create sample FIRM panel data."""
    panels = [
        {
            "geometry": box(-112.0, 33.0, -111.0, 34.0),
            "FIRM_PAN": "04013C1234H",
            "EFF_DATE": "2021-08-17",
        },
        {
            "geometry": box(-112.0, 33.0, -111.0, 34.0),
            "FIRM_PAN": "04013C1235H",
            "EFF_DATE": "2021-08-17",
        },
    ]
    gdf = gpd.GeoDataFrame(panels, crs="EPSG:4326")
    return gdf


@pytest.fixture
def temp_dir():
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


@pytest.fixture
def mock_fema_data(temp_dir, sample_aoi_gdf, sample_flood_zones_gdf, sample_firm_panels_gdf):
    """Create mock FEMA data files and return paths dict."""
    # Save AOI
    aoi_path = os.path.join(temp_dir, "aoi.shp")
    sample_aoi_gdf.to_file(aoi_path)

    # Save flood zones
    flood_path = os.path.join(temp_dir, "flood_hazard_zones.shp")
    sample_flood_zones_gdf.to_file(flood_path)

    # Save FIRM panels
    firm_path = os.path.join(temp_dir, "firm_panels.shp")
    sample_firm_panels_gdf.to_file(firm_path)

    return {
        "aoi_path": aoi_path,
        "fema_data_paths": {
            "Flood Hazard Zones": flood_path,
            "FIRM Panels": firm_path,
        },
    }


# ============================================================================
# Unit Tests: Area Calculations
# ============================================================================


class TestCalculateAreaAcres:
    """Tests for _calculate_area_acres function."""

    def test_calculates_correct_area(self, sample_aoi_gdf):
        """Test that area calculation returns positive value."""
        area = _calculate_area_acres(sample_aoi_gdf)
        assert area > 0

    def test_empty_gdf_returns_zero(self):
        """Test that empty GeoDataFrame returns 0."""
        empty_gdf = gpd.GeoDataFrame({"geometry": []}, crs="EPSG:4326")
        area = _calculate_area_acres(empty_gdf)
        assert area == 0.0


# ============================================================================
# Unit Tests: Clipping
# ============================================================================


class TestClipToAoi:
    """Tests for _clip_to_aoi function."""

    def test_clips_data_to_aoi(self, sample_aoi_gdf, sample_flood_zones_gdf):
        """Test that data is clipped to AOI boundary."""
        clipped = _clip_to_aoi(sample_flood_zones_gdf, sample_aoi_gdf)
        assert not clipped.empty
        # All clipped geometries should be within the AOI
        aoi_geom = sample_aoi_gdf.geometry.union_all()
        for geom in clipped.geometry:
            assert geom.within(aoi_geom) or geom.intersects(aoi_geom)

    def test_handles_different_crs(self, sample_aoi_gdf, sample_flood_zones_gdf):
        """Test that different CRS are handled by reprojection."""
        # Project flood data to a different CRS
        flood_proj = sample_flood_zones_gdf.to_crs("EPSG:32612")
        clipped = _clip_to_aoi(flood_proj, sample_aoi_gdf)
        # Should still work and return results
        assert not clipped.empty


# ============================================================================
# Unit Tests: Zone Classification
# ============================================================================


class TestIsFloodway:
    """Tests for _is_floodway function."""

    def test_floodway_subtype_returns_true(self):
        """Test that FLOODWAY subtype returns True."""
        assert _is_floodway("FLOODWAY") is True
        assert _is_floodway("REGULATORY FLOODWAY") is True

    def test_floodway_case_insensitive(self):
        """Test that floodway detection is case insensitive."""
        assert _is_floodway("floodway") is True
        assert _is_floodway("Floodway") is True

    def test_non_floodway_returns_false(self):
        """Test that non-floodway subtypes return False."""
        assert _is_floodway("0.2 PCT ANNUAL CHANCE FLOOD HAZARD") is False
        assert _is_floodway(None) is False
        assert _is_floodway("") is False


class TestGetZoneDescription:
    """Tests for _get_zone_description function."""

    def test_known_zone_returns_description(self):
        """Test that known zones return descriptions."""
        desc = _get_zone_description("AE", None)
        assert "1% annual chance" in desc.lower()

    def test_x_zone_shaded(self):
        """Test that X zone with 0.2% subtype returns shaded description."""
        desc = _get_zone_description("X", "0.2 PCT ANNUAL CHANCE")
        assert "0.2%" in desc or "500-year" in desc.lower()

    def test_x_zone_unshaded(self):
        """Test that X zone without subtype returns unshaded description."""
        desc = _get_zone_description("X", None)
        assert "outside" in desc.lower()

    def test_floodway_subtype_description(self):
        """Test that floodway subtype returns floodway description."""
        desc = _get_zone_description("AE", "FLOODWAY")
        assert "floodway" in desc.lower()


# ============================================================================
# Unit Tests: Constraint Building
# ============================================================================


class TestBuildConstraints:
    """Tests for _build_constraints function."""

    def test_detects_sfha(self):
        """Test that SFHA zones trigger in_sfha constraint."""
        zone_breakdown = [{"zone_code": "AE", "is_sfha": True, "is_floodway": False}]
        constraints = _build_constraints(zone_breakdown)
        assert constraints["in_sfha"] is True

    def test_detects_floodway(self):
        """Test that floodway zones trigger in_floodway constraint."""
        zone_breakdown = [{"zone_code": "AE", "is_sfha": True, "is_floodway": True}]
        constraints = _build_constraints(zone_breakdown)
        assert constraints["in_floodway"] is True

    def test_detects_coastal(self):
        """Test that V/VE zones trigger in_coastal_zone constraint."""
        zone_breakdown = [{"zone_code": "VE", "is_sfha": True, "is_floodway": False}]
        constraints = _build_constraints(zone_breakdown)
        assert constraints["in_coastal_zone"] is True

    def test_no_constraints_when_only_x_zone(self):
        """Test that X zone only returns no high-risk constraints."""
        zone_breakdown = [{"zone_code": "X", "is_sfha": False, "is_floodway": False}]
        constraints = _build_constraints(zone_breakdown)
        assert constraints["in_sfha"] is False
        assert constraints["in_floodway"] is False
        assert constraints["in_coastal_zone"] is False


# ============================================================================
# Integration Tests: Main Analyzer Function
# ============================================================================


class TestAnalyzeFloodHazards:
    """Tests for analyze_flood_hazards main function."""

    def test_valid_aoi_returns_results(self, mock_fema_data):
        """Test that valid AOI with flood data returns complete results."""
        result = analyze_flood_hazards(
            aoi_path=mock_fema_data["aoi_path"],
            fema_data_paths=mock_fema_data["fema_data_paths"],
        )

        # Check structure
        assert "summary" in result
        assert "zone_breakdown" in result
        assert "firm_panels" in result
        assert "constraints" in result

        # Check summary fields
        summary = result["summary"]
        assert "aoi_area_acres" in summary
        assert "sfha_area_acres" in summary
        assert "sfha_pct" in summary
        assert "floodway_area_acres" in summary
        assert "floodway_pct" in summary

        # AOI area should be positive
        assert summary["aoi_area_acres"] > 0

    def test_detects_sfha_and_floodway(self, mock_fema_data):
        """Test that SFHA and floodway are detected in sample data."""
        result = analyze_flood_hazards(
            aoi_path=mock_fema_data["aoi_path"],
            fema_data_paths=mock_fema_data["fema_data_paths"],
        )

        # Sample data includes AE zones (SFHA) and FLOODWAY
        assert result["constraints"]["in_sfha"] is True
        assert result["constraints"]["in_floodway"] is True

    def test_zone_breakdown_has_required_fields(self, mock_fema_data):
        """Test that zone breakdown entries have required fields."""
        result = analyze_flood_hazards(
            aoi_path=mock_fema_data["aoi_path"],
            fema_data_paths=mock_fema_data["fema_data_paths"],
        )

        for zone in result["zone_breakdown"]:
            assert "zone_code" in zone
            assert "subtype" in zone
            assert "is_sfha" in zone
            assert "is_floodway" in zone
            assert "area_acres" in zone
            assert "area_pct" in zone
            assert "description" in zone

    def test_firm_panels_extracted(self, mock_fema_data):
        """Test that FIRM panels are extracted correctly."""
        result = analyze_flood_hazards(
            aoi_path=mock_fema_data["aoi_path"],
            fema_data_paths=mock_fema_data["fema_data_paths"],
        )

        assert len(result["firm_panels"]) > 0
        for panel in result["firm_panels"]:
            assert "panel_id" in panel
            assert "effective_date" in panel

    def test_missing_flood_zones_raises_value_error(self, temp_dir, sample_aoi_gdf):
        """Test that missing Flood Hazard Zones layer raises ValueError."""
        aoi_path = os.path.join(temp_dir, "aoi.shp")
        sample_aoi_gdf.to_file(aoi_path)

        with pytest.raises(ValueError, match="Flood Hazard Zones layer path is required"):
            analyze_flood_hazards(
                aoi_path=aoi_path,
                fema_data_paths={},
            )

    def test_nonexistent_flood_file_raises_file_not_found(self, temp_dir, sample_aoi_gdf):
        """Test that nonexistent flood zones file raises FileNotFoundError."""
        aoi_path = os.path.join(temp_dir, "aoi.shp")
        sample_aoi_gdf.to_file(aoi_path)

        with pytest.raises(FileNotFoundError, match="Flood Hazard Zones file not found"):
            analyze_flood_hazards(
                aoi_path=aoi_path,
                fema_data_paths={"Flood Hazard Zones": "/nonexistent/path.shp"},
            )

    def test_missing_firm_panels_still_works(self, temp_dir, sample_aoi_gdf, sample_flood_zones_gdf):
        """Test that missing FIRM panels doesn't break analysis."""
        aoi_path = os.path.join(temp_dir, "aoi.shp")
        sample_aoi_gdf.to_file(aoi_path)

        flood_path = os.path.join(temp_dir, "flood_hazard_zones.shp")
        sample_flood_zones_gdf.to_file(flood_path)

        result = analyze_flood_hazards(
            aoi_path=aoi_path,
            fema_data_paths={"Flood Hazard Zones": flood_path},
        )

        assert result["firm_panels"] == []
        assert "summary" in result


# ============================================================================
# Integration Tests: AOI Validation
# ============================================================================


class TestAoiValidation:
    """Tests for AOI validation in the analyzer."""

    def test_missing_crs_raises_value_error(self, temp_dir, sample_flood_zones_gdf):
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

        flood_path = os.path.join(temp_dir, "flood_hazard_zones.shp")
        sample_flood_zones_gdf.to_file(flood_path)

        with pytest.raises(ValueError, match="no coordinate reference system"):
            analyze_flood_hazards(
                aoi_path=aoi_path,
                fema_data_paths={"Flood Hazard Zones": flood_path},
            )

    def test_linestring_aoi_raises_value_error(self, temp_dir, sample_flood_zones_gdf):
        """Test that LineString AOI raises ValueError."""
        line = LineString([(-111.5, 33.4), (-111.4, 33.5)])
        gdf = gpd.GeoDataFrame({"geometry": [line]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "line_aoi.shp")
        gdf.to_file(aoi_path)

        flood_path = os.path.join(temp_dir, "flood_hazard_zones.shp")
        sample_flood_zones_gdf.to_file(flood_path)

        with pytest.raises(ValueError, match="could not be converted to polygon geometry"):
            analyze_flood_hazards(
                aoi_path=aoi_path,
                fema_data_paths={"Flood Hazard Zones": flood_path},
            )

    def test_point_aoi_raises_value_error(self, temp_dir, sample_flood_zones_gdf):
        """Test that Point AOI raises ValueError."""
        point = Point(-111.5, 33.4)
        gdf = gpd.GeoDataFrame({"geometry": [point]}, crs="EPSG:4326")
        aoi_path = os.path.join(temp_dir, "point_aoi.shp")
        gdf.to_file(aoi_path)

        flood_path = os.path.join(temp_dir, "flood_hazard_zones.shp")
        sample_flood_zones_gdf.to_file(flood_path)

        with pytest.raises(ValueError, match="polygon geometries or closed polyline boundaries"):
            analyze_flood_hazards(
                aoi_path=aoi_path,
                fema_data_paths={"Flood Hazard Zones": flood_path},
            )


# ============================================================================
# Unit Tests: Constants
# ============================================================================


class TestFloodConstants:
    """Tests for flood zone constants."""

    def test_sfha_zones_include_expected_codes(self):
        """Test that SFHA zones include expected zone codes."""
        expected = ["A", "AE", "AH", "AO", "V", "VE"]
        for zone in expected:
            assert zone in SFHA_ZONES

    def test_coastal_zones_are_v_codes(self):
        """Test that coastal zones are V-type codes."""
        assert "V" in COASTAL_ZONES
        assert "VE" in COASTAL_ZONES
        assert "AE" not in COASTAL_ZONES

    def test_zone_descriptions_not_empty(self):
        """Test that zone descriptions are defined."""
        assert len(ZONE_DESCRIPTIONS) > 0
        for zone, desc in ZONE_DESCRIPTIONS.items():
            assert len(desc) > 0
