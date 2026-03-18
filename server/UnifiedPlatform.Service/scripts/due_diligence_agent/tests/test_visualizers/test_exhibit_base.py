import numpy as np

from due_diligence_agent.visualizers import _exhibit_base


def test_iter_logo_sources_uses_default_when_logo_not_supplied():
    sources = _exhibit_base._iter_logo_sources("")

    assert sources == [_exhibit_base.DEFAULT_LOGO_PATH]


def test_iter_logo_sources_falls_back_to_default_for_custom_source():
    sources = _exhibit_base._iter_logo_sources("https://example.test/logo.png")

    assert sources == ["https://example.test/logo.png", _exhibit_base.DEFAULT_LOGO_PATH]


def test_load_logo_image_with_fallback_uses_default_for_invalid_custom_path(monkeypatch):
    expected = np.zeros((2, 4, 4), dtype=np.uint8)

    def _fake_load(source: str):
        if source == _exhibit_base.DEFAULT_LOGO_PATH:
            return expected
        return None

    monkeypatch.setattr(_exhibit_base, "_load_logo_image", _fake_load)

    result = _exhibit_base._load_logo_image_with_fallback("C:\\missing\\logo.png")

    assert result is expected


def test_load_logo_image_reads_url(monkeypatch):
    expected = np.zeros((2, 4, 4), dtype=np.uint8)

    class _Response:
        content = b"logo-bytes"

        def raise_for_status(self):
            return None

    monkeypatch.setattr(_exhibit_base.requests, "get", lambda *args, **kwargs: _Response())
    monkeypatch.setattr(_exhibit_base, "_read_image_from_response", lambda content, source: expected)

    result = _exhibit_base._load_logo_image("https://example.test/logo.png")

    assert result is expected
