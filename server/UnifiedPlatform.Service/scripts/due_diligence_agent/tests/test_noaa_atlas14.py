"""
Tests for NOAA Atlas 14 service helpers.
"""

import os

import pytest
from shapely.geometry import box

from due_diligence_agent.services import noaa_atlas14


class _FakeResponse:
    def __init__(self, status_code, text):
        self.status_code = status_code
        self.text = text


def test_extract_js_array_parses_values():
    content = "var quantiles = [['1','2'],['3','4']];"
    parsed = noaa_atlas14._extract_js_array(content, "quantiles")
    assert parsed == [["1", "2"], ["3", "4"]]


def test_download_noaa_data_parses_response(monkeypatch):
    content = (
        "quantiles = [['1','2']];"
        "upper = [['3','4']];"
        "lower = [['5','6']];"
    )

    def _fake_get(*args, **kwargs):
        return _FakeResponse(200, content)

    monkeypatch.setattr(noaa_atlas14.requests, "get", _fake_get)

    data = noaa_atlas14._download_noaa_data(10.0, -90.0)
    assert data["location"] == {"latitude": 10.0, "longitude": -90.0}
    assert data["quantiles"] == [["1", "2"]]
    assert data["upper_bounds"] == [["3", "4"]]
    assert data["lower_bounds"] == [["5", "6"]]


def test_download_noaa_data_access_denied(monkeypatch):
    def _fake_get(*args, **kwargs):
        return _FakeResponse(200, "ACCESS DENIED")

    monkeypatch.setattr(noaa_atlas14.requests, "get", _fake_get)

    with pytest.raises(RuntimeError, match="access denied"):
        noaa_atlas14._download_noaa_data(10.0, -90.0)


def test_download_noaa_atlas14_creates_reports(tmp_path, monkeypatch):
    monkeypatch.setattr(noaa_atlas14, "_load_wgs84_geometry", lambda *_: box(0, 0, 1, 1))

    fake_data = {
        "location": {"latitude": 0.5, "longitude": 0.5},
        "durations": ["5-min"],
        "return_periods": [2],
        "quantiles": [["1.0"]],
        "upper_bounds": [["1.1"]],
        "lower_bounds": [["0.9"]],
    }

    monkeypatch.setattr(noaa_atlas14, "_download_noaa_data", lambda *_: fake_data)

    def _touch(_data, output_file):
        with open(output_file, "w", encoding="utf-8") as f:
            f.write("ok")

    monkeypatch.setattr(noaa_atlas14, "_create_excel_report", _touch)
    monkeypatch.setattr(noaa_atlas14, "_create_pdf_report", _touch)

    result = noaa_atlas14.download_noaa_atlas14(
        aoi_path="dummy.shp",
        output_dir=str(tmp_path),
        generate_excel=True,
        generate_pdf=True
    )

    assert os.path.exists(result["excel_path"])
    assert os.path.exists(result["pdf_path"])
