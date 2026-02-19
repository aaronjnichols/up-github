"""Unit tests for TNM Access LAZ candidate helpers."""

from unittest.mock import MagicMock, patch

import geopandas as gpd
import pytest
from shapely.geometry import box

from due_diligence_agent.services.usgs_dem.tnm_access import (
    _collect_tnm_laz_candidates_for_aoi,
    _filter_tnm_candidates_by_aoi,
    _parse_workunit_project_from_laz_url,
    _query_tnm_products,
)


@pytest.fixture
def sample_aoi_gdf() -> gpd.GeoDataFrame:
    """Create a sample AOI GeoDataFrame in WGS84."""
    polygon = box(-111.5, 33.4, -111.4, 33.5)
    return gpd.GeoDataFrame({"geometry": [polygon]}, crs="EPSG:4326")


@patch("due_diligence_agent.services.usgs_dem.tnm_access.requests.get")
def test_query_tnm_products_paginates(mock_get: MagicMock) -> None:
    """Query helper should collect all paged items."""
    resp1 = MagicMock()
    resp1.status_code = 200
    resp1.raise_for_status = MagicMock()
    resp1.json.return_value = {
        "total": 3,
        "items": [
            {"downloadURL": "https://example.com/a.laz"},
            {"downloadURL": "https://example.com/b.laz"},
        ],
        "errors": [],
    }

    resp2 = MagicMock()
    resp2.status_code = 200
    resp2.raise_for_status = MagicMock()
    resp2.json.return_value = {
        "total": 3,
        "items": [{"downloadURL": "https://example.com/c.laz"}],
        "errors": [],
    }

    mock_get.side_effect = [resp1, resp2]

    items = _query_tnm_products({"datasets": "Lidar Point Cloud (LPC)"})
    assert len(items) == 3
    assert items[0]["downloadURL"].endswith("a.laz")
    assert items[-1]["downloadURL"].endswith("c.laz")

    first_call_params = mock_get.call_args_list[0].kwargs["params"]
    second_call_params = mock_get.call_args_list[1].kwargs["params"]
    assert first_call_params["offset"] == "0"
    assert first_call_params["max"] == "1000"
    assert second_call_params["offset"] == "2"
    assert second_call_params["max"] == "1000"


def test_parse_workunit_project_from_laz_url() -> None:
    """Project/workunit parser should handle valid and invalid URL paths."""
    project, workunit = _parse_workunit_project_from_laz_url(
        "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/AZ_Project/AZ_Workunit/LAZ/file.laz"
    )
    assert project == "AZ_Project"
    assert workunit == "AZ_Workunit"

    project_none, workunit_none = _parse_workunit_project_from_laz_url(
        "https://example.com/no/projects/path/file.laz"
    )
    assert project_none is None
    assert workunit_none is None


@patch("due_diligence_agent.services.usgs_dem.tnm_access._query_tnm_products")
def test_collect_tnm_laz_candidates_normalizes_and_dedupes(
    mock_query: MagicMock, sample_aoi_gdf: gpd.GeoDataFrame
) -> None:
    """Candidate collector should pick best URL field and dedupe URLs."""
    laz_1 = (
        "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/"
        "Projects/AZ_Project/AZ_Workunit/LAZ/file1.laz"
    )
    laz_2 = (
        "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/"
        "Projects/AZ_Project/AZ_Workunit/LAZ/file2.laz"
    )
    laz_3 = (
        "https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/"
        "Projects/AZ_Project/AZ_Workunit/LAZ/file3.laz"
    )

    mock_query.return_value = [
        {
            "downloadLazURL": laz_1,
            "boundingBox": {"minX": -111.5, "minY": 33.4, "maxX": -111.4, "maxY": 33.5},
        },
        {
            "urls": {"LAZ": laz_2},
            "boundingBox": {"minX": -111.5, "minY": 33.4, "maxX": -111.4, "maxY": 33.5},
        },
        {
            "downloadURL": laz_3,
            "boundingBox": {"minX": -111.5, "minY": 33.4, "maxX": -111.4, "maxY": 33.5},
        },
        {
            "downloadURL": laz_2,
            "boundingBox": {"minX": -111.5, "minY": 33.4, "maxX": -111.4, "maxY": 33.5},
        },
        {"downloadURL": "https://example.com/not_laz.tif"},
    ]

    candidates = _collect_tnm_laz_candidates_for_aoi(sample_aoi_gdf)

    assert [candidate["url"] for candidate in candidates] == [laz_1, laz_2, laz_3]
    assert all(candidate["project"] == "AZ_Project" for candidate in candidates)
    assert all(candidate["workunit"] == "AZ_Workunit" for candidate in candidates)


def test_filter_tnm_candidates_by_aoi(sample_aoi_gdf: gpd.GeoDataFrame) -> None:
    """AOI filter should keep intersecting candidates and no-bbox candidates."""
    candidates = [
        {
            "url": "https://example.com/intersects.laz",
            "bounding_box": (-111.45, 33.45, -111.44, 33.46),
            "project": "A",
            "workunit": "W1",
        },
        {
            "url": "https://example.com/outside.laz",
            "bounding_box": (-120.0, 40.0, -119.0, 41.0),
            "project": "B",
            "workunit": "W2",
        },
        {
            "url": "https://example.com/no_bbox.laz",
            "bounding_box": None,
            "project": "C",
            "workunit": "W3",
        },
    ]

    filtered = _filter_tnm_candidates_by_aoi(candidates, sample_aoi_gdf)
    assert [candidate["url"] for candidate in filtered] == [
        "https://example.com/intersects.laz",
        "https://example.com/no_bbox.laz",
    ]
