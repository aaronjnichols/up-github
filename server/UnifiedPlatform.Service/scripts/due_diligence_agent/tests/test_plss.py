import json
from unittest.mock import MagicMock, patch

import pytest
from shapely.geometry import Polygon

from due_diligence_agent.services import plss


def test_resolve_out_fields_missing_gisacre():
    with patch.object(plss, "_get_plss_layer_fields") as mock_fields:
        mock_fields.return_value = ["PLSSID", "FRSTDIVNO", "FRSTDIVLAB", "Shape.STArea()"]
        out_fields, area_field = plss._resolve_out_fields(  # pylint: disable=protected-access
            "https://example.com/query",
            ["PLSSID", "FRSTDIVNO", "FRSTDIVLAB", "GISACRE"],
        )
        assert "Shape.STArea()" in out_fields
        assert "GISACRE" not in out_fields
        assert area_field == "Shape.STArea()"


def test_request_plss_get_then_post_fallback():
    url = "https://example.com/query"
    params = {"geometry": json.dumps({"rings": []})}
    success_payload = {"features": [{"attributes": {"PLSSID": "X", "FRSTDIVNO": "1"}}]}

    mock_get = MagicMock()
    mock_get.json.return_value = {"error": {"message": "Failed to execute query"}}

    mock_post = MagicMock()
    mock_post.json.return_value = success_payload

    with patch("due_diligence_agent.services.plss.requests.get", return_value=mock_get) as get_call:
        with patch("due_diligence_agent.services.plss.requests.post", return_value=mock_post) as post_call:
            result = plss._request_plss_with_fallback(  # pylint: disable=protected-access
                {"rings": []},
                url,
                return_geometry=False,
                response_format="json",
                out_fields="PLSSID,FRSTDIVNO",
            )
            assert result == success_payload
            assert get_call.called
            assert post_call.called


def test_split_polygon_exact_preserves_area():
    polygon = Polygon([(0, 0), (2, 0), (2, 2), (0, 2)])
    pieces = plss._split_polygon_exact(polygon, max_depth=1)  # pylint: disable=protected-access

    assert len(pieces) == 4
    total_area = sum(piece.area for piece in pieces)
    assert abs(total_area - polygon.area) < 1e-6


def test_dedupe_features_json():
    features = [
        {"attributes": {"PLSSID": "A", "FRSTDIVNO": "1"}},
        {"attributes": {"PLSSID": "A", "FRSTDIVNO": "1"}},
        {"attributes": {"PLSSID": "B", "FRSTDIVNO": "2"}},
    ]
    unique = plss._dedupe_features(features, "json")  # pylint: disable=protected-access
    assert len(unique) == 2


def test_dedupe_features_skips_missing_keys():
    features = [
        {"attributes": {"PLSSID": "A", "FRSTDIVNO": "1"}},
        {"attributes": {"PLSSID": "A"}},
        {"attributes": {"FRSTDIVNO": "2"}},
        {"attributes": {}},
    ]
    unique = plss._dedupe_features(features, "json")  # pylint: disable=protected-access
    assert len(unique) == 1


def test_extract_acres_from_area_field():
    attrs = {"Shape.STArea()": 4046.8564224}  # 1 acre in m^2
    acres = plss._extract_acres(attrs, "Shape.STArea()")  # pylint: disable=protected-access
    assert abs(acres - 1.0) < 0.01
