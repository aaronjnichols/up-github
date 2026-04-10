"""
Tests for dataset and exhibit registries.
"""

import pytest

from due_diligence_agent.services import _registry as services_registry
from due_diligence_agent.services._registry import (
    OptionInfo,
    DatasetInfo,
    get_all_datasets,
    get_dataset,
    get_capabilities_datasets,
)
from due_diligence_agent.visualizers import _registry as visualizers_registry
from due_diligence_agent.visualizers._registry import (
    ExhibitInfo,
    get_all_exhibits,
    get_exhibit,
    get_capabilities_exhibits,
    check_exhibit_dependencies,
)


# ============================================================================
# Tests: Dataset Registry
# ============================================================================


class TestDatasetRegistry:
    """Tests for dataset registry functionality."""

    def test_get_all_datasets_returns_dict(self):
        """Test that get_all_datasets returns a dictionary."""
        datasets = get_all_datasets()
        assert isinstance(datasets, dict)

    def test_known_datasets_registered(self):
        """Test that expected datasets are registered."""
        datasets = get_all_datasets()
        expected_ids = ["FEMA_NFHL", "NWI", "NLCD_LAND_COVER", "SSURGO_SOILS", "USGS_TOPO", "NOAA_ATLAS14", "BLM_PLSS_SECTIONS", "TIGER_ROADS"]

        for dataset_id in expected_ids:
            assert dataset_id in datasets, f"Expected dataset '{dataset_id}' to be registered"

    def test_dataset_info_structure(self):
        """Test that DatasetInfo has expected fields."""
        datasets = get_all_datasets()

        # Check at least one dataset
        assert len(datasets) > 0

        for dataset_id, info in datasets.items():
            assert isinstance(info, DatasetInfo)
            assert isinstance(info.id, str) and info.id
            assert isinstance(info.name, str) and info.name
            assert isinstance(info.description, str)
            assert isinstance(info.default_enabled, bool)
            assert callable(info.download_func)
            assert isinstance(info.options, list)
            assert isinstance(info.result_keys, list)

    def test_get_dataset_returns_correct_info(self):
        """Test that get_dataset returns correct DatasetInfo."""
        info = get_dataset("FEMA_NFHL")

        assert info is not None
        assert info.id == "FEMA_NFHL"
        assert "FEMA" in info.name or "Flood" in info.name

    def test_get_dataset_returns_none_for_unknown(self):
        """Test that get_dataset returns None for unknown ID."""
        info = get_dataset("nonexistent_dataset")
        assert info is None

    def test_get_capabilities_datasets_format(self):
        """Test that capabilities output is properly formatted."""
        caps = get_capabilities_datasets()

        assert isinstance(caps, list)
        assert len(caps) > 0

        for item in caps:
            assert "id" in item
            assert "name" in item
            assert "description" in item
            assert "default_enabled" in item
            assert "options" in item

    def test_dem_dataset_has_options(self):
        """Test that DEM dataset has expected options."""
        info = get_dataset("USGS_TOPO")

        assert info is not None
        assert len(info.options) > 0

        option_names = [opt.name for opt in info.options]
        assert "INCLUDE_LAZ" in option_names or "CLIP_TO_AOI" in option_names

    def test_nlcd_dataset_has_expected_options(self):
        """Test that NLCD dataset exposes year and cache options."""
        info = get_dataset("NLCD_LAND_COVER")

        assert info is not None
        option_names = [opt.name for opt in info.options]
        assert "YEAR" in option_names
        assert "CACHE_SOURCE_RASTER" in option_names

    def test_option_info_structure(self):
        """Test that OptionInfo has expected fields."""
        info = get_dataset("USGS_TOPO")

        assert info is not None
        for opt in info.options:
            assert isinstance(opt, OptionInfo)
            assert isinstance(opt.name, str) and opt.name
            assert opt.type in ("bool", "str", "int", "float", "list")
            assert isinstance(opt.description, str)


# ============================================================================
# Tests: Exhibit Registry
# ============================================================================


class TestExhibitRegistry:
    """Tests for exhibit registry functionality."""

    def test_get_all_exhibits_returns_dict(self):
        """Test that get_all_exhibits returns a dictionary."""
        exhibits = get_all_exhibits()
        assert isinstance(exhibits, dict)

    def test_known_exhibits_registered(self):
        """Test that expected exhibits are registered."""
        exhibits = get_all_exhibits()
        # Note: vicinity_map is no longer registered (auto-generated always)
        expected_ids = [
            "LOCATION_MAP",
            "FEMA_NFHL_MAP",
            "FEMA_NFHL_SUMMARY_MAP",
            "NLCD_LAND_COVER_MAP",
            "SOILS_MAP",
            "WETLANDS_MAP",
            "TOPO_MAP",
        ]

        for exhibit_id in expected_ids:
            assert exhibit_id in exhibits, f"Expected exhibit '{exhibit_id}' to be registered"

    def test_exhibit_info_structure(self):
        """Test that ExhibitInfo has expected fields."""
        exhibits = get_all_exhibits()

        assert len(exhibits) > 0

        for exhibit_id, info in exhibits.items():
            assert isinstance(info, ExhibitInfo)
            assert isinstance(info.id, str) and info.id
            assert isinstance(info.name, str) and info.name
            assert isinstance(info.description, str)
            assert isinstance(info.default_enabled, bool)
            assert callable(info.generate_func)
            assert isinstance(info.requires_datasets, list)
            assert isinstance(info.options, list)
            assert isinstance(info.result_key, str)

    def test_get_exhibit_returns_correct_info(self):
        """Test that get_exhibit returns correct ExhibitInfo."""
        info = get_exhibit("TOPO_MAP")

        assert info is not None
        assert info.id == "TOPO_MAP"
        assert "Topographic" in info.name

    def test_get_exhibit_returns_none_for_unknown(self):
        """Test that get_exhibit returns None for unknown ID."""
        info = get_exhibit("nonexistent_exhibit")
        assert info is None

    def test_get_capabilities_exhibits_format(self):
        """Test that capabilities output is properly formatted."""
        caps = get_capabilities_exhibits()

        assert isinstance(caps, list)
        assert len(caps) > 0

        for item in caps:
            assert "id" in item
            assert "name" in item
            assert "description" in item
            assert "default_enabled" in item
            assert "requires_datasets" in item
            assert "options" in item

    def test_contour_exhibit_requires_dem(self):
        """Test that contour exhibit requires USGS_TOPO dataset."""
        info = get_exhibit("TOPO_MAP")

        assert info is not None
        assert "USGS_TOPO" in info.requires_datasets

    def test_wetlands_exhibit_requires_nwi(self):
        """Test that wetlands exhibit requires NWI dataset."""
        info = get_exhibit("WETLANDS_MAP")

        assert info is not None
        assert "NWI" in info.requires_datasets

    def test_soils_exhibit_requires_ssurgo(self):
        """Test that soils exhibit requires SSURGO_SOILS dataset."""
        info = get_exhibit("SOILS_MAP")

        assert info is not None
        assert "SSURGO_SOILS" in info.requires_datasets

    def test_nlcd_exhibit_requires_nlcd_dataset(self):
        """Test that NLCD exhibit requires the NLCD dataset."""
        info = get_exhibit("NLCD_LAND_COVER_MAP")

        assert info is not None
        assert "NLCD_LAND_COVER" in info.requires_datasets

    def test_contour_exhibit_has_options(self):
        """Test that contour exhibit has expected options."""
        info = get_exhibit("TOPO_MAP")

        assert info is not None
        assert len(info.options) > 0

        option_names = [opt.name for opt in info.options]
        assert "MINOR_CONTOUR" in option_names
        assert "MAJOR_CONTOUR" in option_names


# ============================================================================
# Tests: Exhibit Dependencies
# ============================================================================


class TestExhibitDependencies:
    """Tests for exhibit dependency checking."""

    def test_exhibit_with_no_deps_always_passes(self):
        """Test that exhibits with no dependencies always pass check."""
        # FEMA_NFHL_MAP has no dependencies (uses live imagery)
        result = check_exhibit_dependencies(
            "FEMA_NFHL_MAP",
            available_results={},
            enabled_datasets=[]
        )
        assert result is True

    def test_exhibit_with_satisfied_deps_passes(self):
        """Test that exhibits with satisfied dependencies pass check."""
        # TOPO_MAP requires "USGS_TOPO"
        result = check_exhibit_dependencies(
            "TOPO_MAP",
            available_results={"USGS_TOPO": "/path/to/dem.tif"},
            enabled_datasets=["USGS_TOPO"]
        )
        assert result is True

    def test_exhibit_with_unsatisfied_deps_fails(self):
        """Test that exhibits with unsatisfied dependencies fail check."""
        # TOPO_MAP requires "USGS_TOPO" but it's not enabled
        result = check_exhibit_dependencies(
            "TOPO_MAP",
            available_results={},
            enabled_datasets=[]
        )
        assert result is False

    def test_unknown_exhibit_returns_false(self):
        """Test that unknown exhibits return False (not found)."""
        result = check_exhibit_dependencies(
            "nonexistent_exhibit",
            available_results={},
            enabled_datasets=[]
        )
        assert result is False


def test_dataset_discovery_ignores_import_errors(monkeypatch):
    monkeypatch.setattr(services_registry, "_DATASET_REGISTRY", {})
    monkeypatch.setattr(services_registry, "_DISCOVERED", False)
    monkeypatch.setattr(services_registry.os, "listdir", lambda *_: ["bad_module.py"])

    def _raise_import(*args, **kwargs):
        raise ImportError("boom")

    monkeypatch.setattr(services_registry.importlib, "import_module", _raise_import)
    datasets = services_registry.get_all_datasets()
    assert datasets == {}


def test_exhibit_discovery_ignores_import_errors(monkeypatch):
    monkeypatch.setattr(visualizers_registry, "_EXHIBIT_REGISTRY", {})
    monkeypatch.setattr(visualizers_registry, "_DISCOVERED", False)
    monkeypatch.setattr(visualizers_registry.os, "listdir", lambda *_: ["bad_exhibit.py"])

    def _raise_import(*args, **kwargs):
        raise ImportError("boom")

    monkeypatch.setattr(visualizers_registry.importlib, "import_module", _raise_import)
    exhibits = visualizers_registry.get_all_exhibits()
    assert exhibits == {}
