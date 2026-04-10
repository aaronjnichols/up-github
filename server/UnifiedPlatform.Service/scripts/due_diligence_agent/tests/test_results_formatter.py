"""
Tests for results formatting utilities.
"""

import geopandas as gpd
from shapely.geometry import box

from due_diligence_agent.utils import results_formatter


def test_convert_timestamp_to_date_handles_formats():
    assert results_formatter._convert_timestamp_to_date("01/31/2024") == "01/31/2024"
    assert results_formatter._convert_timestamp_to_date("2024-01-31") == "01/31/2024"
    assert results_formatter._convert_timestamp_to_date("1704067200") == "01/01/2024"
    assert results_formatter._convert_timestamp_to_date("1704067200000") == "01/01/2024"
    assert results_formatter._convert_timestamp_to_date("not-a-date") is None


def test_format_results_for_report_includes_available_sections():
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    raw_results = {
        "location": {"city": "Test", "county": "Test", "state": "TS"},
        "noaa_data": {
            "location": {"latitude": 1.0, "longitude": 2.0},
            "durations": ["5-min"],
            "return_periods": [2],
            "quantiles": [["1.0"]],
        },
        "dem_analysis": {"min_ft": 1, "max_ft": 2},
    }

    formatted = results_formatter.format_results_for_report(raw_results, aoi_gdf)
    assert "aoi" in formatted
    assert "location" in formatted
    assert "noaa" in formatted
    assert "elevation" in formatted


def test_format_results_for_report_omits_empty_endangered_species_section():
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    raw_results = {
        "endangered_species_analysis": {
            "summary": {"total_acres": 0.0, "total_pct": 0.0, "species_count": 0},
            "species": [],
        }
    }

    formatted = results_formatter.format_results_for_report(raw_results, aoi_gdf)

    assert "endangered_species" not in formatted


def test_format_results_for_report_omits_empty_wetlands_section():
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    raw_results = {
        "wetlands_analysis": {
            "summary": {"total_acres": 0.0, "total_pct": 0.0},
            "types": [],
        }
    }

    formatted = results_formatter.format_results_for_report(raw_results, aoi_gdf)

    assert "wetlands" not in formatted


def test_format_results_for_report_includes_nlcd_section():
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    raw_results = {
        "nlcd_analysis": {
            "status": "ok",
            "dataset": "Annual NLCD CONUS Collection 1.1 Land Cover",
            "collection_version": "1.1",
            "year": 2024,
            "pixel_count": 4,
            "classified_acres": 0.89,
            "unclassified_acres": 0.0,
            "dominant_class": {"code": 21, "label": "Developed, Open Space", "acres": 0.44, "pct": 50.0},
            "classes": [
                {"code": 21, "label": "Developed, Open Space", "acres": 0.44, "pct": 50.0},
                {"code": 82, "label": "Cultivated Crops", "acres": 0.44, "pct": 50.0},
            ],
        }
    }

    formatted = results_formatter.format_results_for_report(raw_results, aoi_gdf)

    assert "nlcd" in formatted
    assert formatted["nlcd"]["year"] == 2024
    assert formatted["nlcd"]["dominant_class"]["label"] == "Developed, Open Space"


def test_format_results_for_report_includes_nlcd_negative_finding():
    aoi_gdf = gpd.GeoDataFrame(geometry=[box(0, 0, 1, 1)], crs="EPSG:4326")
    raw_results = {
        "nlcd_analysis": {
            "status": "unsupported_coverage",
            "dataset": "Annual NLCD CONUS Collection 1.1 Land Cover",
            "collection_version": "1.1",
            "year": 2024,
            "message": "Unsupported coverage",
        }
    }

    formatted = results_formatter.format_results_for_report(raw_results, aoi_gdf)

    assert "nlcd" in formatted
    assert formatted["nlcd"]["status"] == "unsupported_coverage"
    assert formatted["nlcd"]["message"] == "Unsupported coverage"
