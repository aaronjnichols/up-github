import matplotlib

matplotlib.use("Agg")

import matplotlib.pyplot as plt

from due_diligence_agent.visualizers import _exhibit_base as exhibit_base


class _DummyDrawing:
    width = 61
    height = 79

    def scale(self, *_args):
        return None


def test_add_north_arrow_svg_uses_png_when_svg_render_fails(monkeypatch):
    fig, ax = plt.subplots()
    vector_called = {"value": False}

    monkeypatch.setattr(exhibit_base, "SVG_SUPPORT", True)
    monkeypatch.setattr(exhibit_base, "svg2rlg", lambda _path: _DummyDrawing(), raising=False)
    monkeypatch.setattr(
        exhibit_base,
        "renderPM",
        type("RenderPmStub", (), {"drawToPIL": staticmethod(lambda *_args, **_kwargs: (_ for _ in ()).throw(RuntimeError("svg failed")))})(),
        raising=False,
    )
    monkeypatch.setattr(exhibit_base, "_add_north_arrow_vector", lambda _ax: vector_called.__setitem__("value", True))

    exhibit_base._add_north_arrow_svg(ax)

    assert len(ax.images) == 1
    assert vector_called["value"] is False

    plt.close(fig)


def test_add_north_arrow_uses_png_when_svg_support_is_unavailable(monkeypatch):
    fig, ax = plt.subplots()
    vector_called = {"value": False}

    monkeypatch.setattr(exhibit_base, "SVG_SUPPORT", False)
    monkeypatch.setattr(exhibit_base, "_add_north_arrow_vector", lambda _ax: vector_called.__setitem__("value", True))

    exhibit_base._add_north_arrow(ax)

    assert len(ax.images) == 1
    assert vector_called["value"] is False

    plt.close(fig)


def test_add_north_arrow_svg_falls_back_to_vector_when_assets_are_unavailable(monkeypatch):
    fig, ax = plt.subplots()
    vector_called = {"value": False}

    monkeypatch.setattr(exhibit_base, "SVG_SUPPORT", False)
    monkeypatch.setattr(exhibit_base, "SVG_NORTH_ARROW_PATH", "missing.svg")
    monkeypatch.setattr(exhibit_base, "PNG_NORTH_ARROW_PATH", "missing.png")
    monkeypatch.setattr(exhibit_base, "_add_north_arrow_vector", lambda _ax: vector_called.__setitem__("value", True))

    exhibit_base._add_north_arrow_svg(ax)

    assert len(ax.images) == 0
    assert vector_called["value"] is True

    plt.close(fig)
