"""
Tests for config file parsing utilities.
"""

import json
import os
import tempfile
from json import JSONDecodeError
from typing import Generator

import pytest

from due_diligence_agent.utils.config import (
    ParsedConfig,
    parse_config_file,
    get_default_metadata,
    merge_metadata,
    get_default_global_options,
)


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


@pytest.fixture
def minimal_config(temp_dir):
    """Create a minimal config file."""
    config = {
        "aoi_path": "/path/to/aoi.shp",
        "output_dir": "/path/to/output"
    }
    config_path = os.path.join(temp_dir, "minimal_config.json")
    with open(config_path, "w") as f:
        json.dump(config, f)
    return config_path


@pytest.fixture
def full_config(temp_dir):
    """Create a full config file with all options (portal format)."""
    config = {
        "aoi_path": "/path/to/aoi.shp",
        "output_dir": "/path/to/output",
        "ProjectName": "Test Project",
        "ProjectNumber": "2024-001",
        "CompanyName": "Test Company",
        "DrawnBy": "JD",
        "LogoUrl": "/path/to/logo.png",
        "MapScale": 100,
        "IncludeReport": True,
        "datasets": [
            {"code": "FEMA_NFHL", "enabled": True, "options": None},
            {"code": "NWI", "enabled": False},
            {
                "code": "USGS_TOPO",
                "enabled": True,
                "options": {
                    "INCLUDE_LAZ": False,
                    "CLIP_TO_AOI": True
                }
            }
        ],
        "exhibits": [
            {"code": "LOCATION_MAP", "enabled": True},
            {
                "code": "TOPO_MAP",
                "enabled": True,
                "options": {
                    "MINOR_CONTOUR": 2,
                    "MAJOR_CONTOUR": 10
                }
            }
        ]
    }
    config_path = os.path.join(temp_dir, "full_config.json")
    with open(config_path, "w") as f:
        json.dump(config, f)
    return config_path


# ============================================================================
# Tests: parse_config_file
# ============================================================================


class TestParseConfigFile:
    """Tests for parse_config_file function."""

    def test_parse_minimal_config(self, minimal_config):
        """Test parsing minimal config with just required fields."""
        result = parse_config_file(minimal_config)

        assert isinstance(result, ParsedConfig)
        assert result.aoi_path == "/path/to/aoi.shp"
        assert result.output_dir == "/path/to/output"

    def test_parse_missing_aoi_path_raises(self, temp_dir):
        """Test that missing aoi_path raises ValueError."""
        config = {"output_dir": "/path/to/output"}
        config_path = os.path.join(temp_dir, "bad_config.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="aoi_path"):
            parse_config_file(config_path)

    def test_parse_missing_output_dir_raises(self, temp_dir):
        """Test that missing output_dir raises ValueError."""
        config = {"aoi_path": "/path/to/aoi.shp"}
        config_path = os.path.join(temp_dir, "bad_config.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="output_dir"):
            parse_config_file(config_path)

    def test_parse_nonexistent_file_raises(self):
        """Test that nonexistent file raises FileNotFoundError."""
        with pytest.raises(FileNotFoundError):
            parse_config_file("/nonexistent/config.json")

    def test_parse_invalid_json_raises(self, temp_dir):
        """Test that invalid JSON raises JSONDecodeError."""
        config_path = os.path.join(temp_dir, "invalid.json")
        with open(config_path, "w") as f:
            f.write("not valid json {{{")

        with pytest.raises(json.JSONDecodeError):
            parse_config_file(config_path)

    def test_parse_datasets_boolean(self, full_config):
        """Test parsing datasets with boolean values."""
        result = parse_config_file(full_config)

        # FEMA_NFHL: True -> (True, {})
        assert result.datasets["FEMA_NFHL"] == (True, {})
        # NWI: False -> (False, {})
        assert result.datasets["NWI"] == (False, {})

    def test_parse_datasets_with_options(self, full_config):
        """Test parsing datasets with nested options."""
        result = parse_config_file(full_config)

        # USGS_TOPO has options
        enabled, options = result.datasets["USGS_TOPO"]
        assert enabled is True
        assert options["INCLUDE_LAZ"] is False
        assert options["CLIP_TO_AOI"] is True

    def test_parse_exhibits_boolean(self, full_config):
        """Test parsing exhibits with boolean values."""
        result = parse_config_file(full_config)

        assert result.exhibits["LOCATION_MAP"] == (True, {})

    def test_parse_exhibits_with_options(self, full_config):
        """Test parsing exhibits with nested options."""
        result = parse_config_file(full_config)

        enabled, options = result.exhibits["TOPO_MAP"]
        assert enabled is True
        assert options["MINOR_CONTOUR"] == 2
        assert options["MAJOR_CONTOUR"] == 10

    def test_parse_map_scale(self, full_config):
        """Test parsing MapScale from top-level portal format."""
        result = parse_config_file(full_config)

        # MapScale 100 should be stored in global_options["scale"]
        assert result.global_options["scale"] == 100

    def test_parse_include_report(self, full_config):
        """Test parsing IncludeReport from top-level portal format."""
        result = parse_config_file(full_config)

        # IncludeReport true should enable report in global_options
        assert result.global_options["report"]["enabled"] is True

    def test_parse_report_prompts(self, temp_dir):
        """Test parsing portal-provided report prompts."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "ReportPrompts": {
                "system": "System prompt",
                "REPORT_GUIDE": "Report guide prompt"
            }
        }
        config_path = os.path.join(temp_dir, "report_prompts_config.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        result = parse_config_file(config_path)

        assert result.global_options["report"]["prompts"] == {
            "SYSTEM": "System prompt",
            "REPORT_GUIDE": "Report guide prompt"
        }

    def test_parse_metadata(self, full_config):
        """Test parsing metadata from top-level portal fields."""
        result = parse_config_file(full_config)

        assert result.metadata["ProjectName"] == "Test Project"
        assert result.metadata["ProjectNumber"] == "2024-001"
        assert result.metadata["CompanyName"] == "Test Company"
        assert result.metadata["DrawnBy"] == "JD"
        assert result.metadata["LogoUrl"] == "/path/to/logo.png"

    def test_defaults_for_missing_sections(self, minimal_config):
        """Test that missing sections get default empty values."""
        result = parse_config_file(minimal_config)

        assert result.datasets == {}
        assert result.exhibits == {}
        assert result.global_options == get_default_global_options()
        assert result.metadata == {}

    def test_rejects_global_options(self, temp_dir):
        """Test that config files cannot include global_options."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "global_options": {"scale": 100}
        }
        config_path = os.path.join(temp_dir, "bad_global_options.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="global_options"):
            parse_config_file(config_path)

    def test_rejects_dict_datasets(self, temp_dir):
        """Test that dict-style datasets are rejected."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "datasets": {"FEMA_NFHL": True}
        }
        config_path = os.path.join(temp_dir, "bad_datasets.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="datasets"):
            parse_config_file(config_path)

    def test_parse_invalid_map_scale_type(self, temp_dir):
        """Test that MapScale rejects non-integer types."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "MapScale": "100"
        }
        config_path = os.path.join(temp_dir, "bad_map_scale.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="MapScale"):
            parse_config_file(config_path)

    def test_parse_invalid_map_scale_bool(self, temp_dir):
        """Test that MapScale rejects boolean values."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "MapScale": True
        }
        config_path = os.path.join(temp_dir, "bad_map_scale_bool.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="MapScale"):
            parse_config_file(config_path)

    def test_parse_invalid_include_report_type(self, temp_dir):
        """Test that IncludeReport rejects invalid types."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "IncludeReport": "yes"
        }
        config_path = os.path.join(temp_dir, "bad_include_report.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="IncludeReport"):
            parse_config_file(config_path)

    def test_parse_duplicate_dataset_codes(self, temp_dir):
        """Test that duplicate dataset codes are rejected."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "datasets": [
                {"code": "FEMA_NFHL", "enabled": True},
                {"code": "FEMA_NFHL", "enabled": False}
            ]
        }
        config_path = os.path.join(temp_dir, "dup_datasets.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="Duplicate dataset code"):
            parse_config_file(config_path)

    def test_parse_invalid_options_type(self, temp_dir):
        """Test that options must be dictionaries."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "datasets": [
                {"code": "USGS_TOPO", "enabled": True, "options": ["bad"]}
            ]
        }
        config_path = os.path.join(temp_dir, "bad_options.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="options"):
            parse_config_file(config_path)

    def test_parse_invalid_metadata_type(self, temp_dir):
        """Test that metadata must be a dictionary."""
        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "metadata": "not a dict"
        }
        config_path = os.path.join(temp_dir, "bad_metadata.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        with pytest.raises(ValueError, match="metadata"):
            parse_config_file(config_path)


# ============================================================================
# Tests: get_default_metadata
# ============================================================================


class TestGetDefaultMetadata:
    """Tests for get_default_metadata function."""

    def test_returns_dict(self):
        """Test that get_default_metadata returns a dictionary."""
        result = get_default_metadata()
        assert isinstance(result, dict)

    def test_contains_expected_keys(self):
        """Test that default metadata contains expected keys (portal format)."""
        result = get_default_metadata()

        expected_keys = ["ProjectName", "ProjectNumber", "CompanyName", "DrawnBy"]
        for key in expected_keys:
            assert key in result


# ============================================================================
# Tests: merge_metadata
# ============================================================================


class TestMergeMetadata:
    """Tests for merge_metadata function."""

    def test_provided_overrides_defaults(self):
        """Test that provided values override defaults."""
        provided = {"ProjectName": "Custom Name"}
        defaults = {"ProjectName": "Default Name", "ProjectNumber": "000"}

        result = merge_metadata(provided, defaults)

        assert result["ProjectName"] == "Custom Name"
        assert result["ProjectNumber"] == "000"

    def test_defaults_fill_missing(self):
        """Test that defaults fill in missing values."""
        provided = {}
        defaults = {"ProjectName": "Default", "CompanyName": "Default Co"}

        result = merge_metadata(provided, defaults)

        assert result["ProjectName"] == "Default"
        assert result["CompanyName"] == "Default Co"

    def test_uses_get_default_metadata_when_no_defaults(self):
        """Test that it uses get_default_metadata when defaults not provided."""
        provided = {"ProjectName": "Custom"}

        result = merge_metadata(provided)

        assert result["ProjectName"] == "Custom"
        # Should have other keys from get_default_metadata
        assert "ProjectNumber" in result

    def test_empty_provided_uses_all_defaults(self):
        """Test that empty provided dict uses all defaults."""
        defaults = {"key1": "value1", "key2": "value2"}

        result = merge_metadata({}, defaults)

        assert result == defaults


# ============================================================================
# Tests: ParsedConfig dataclass
# ============================================================================


class TestParsedConfig:
    """Tests for ParsedConfig dataclass."""

    def test_create_instance(self):
        """Test creating a ParsedConfig instance."""
        config = ParsedConfig(
            aoi_path="/path/to/aoi.shp",
            output_dir="/path/to/output",
            datasets={},
            exhibits={},
            global_options={},
            metadata={}
        )

        assert config.aoi_path == "/path/to/aoi.shp"
        assert config.output_dir == "/path/to/output"

    def test_fields_are_accessible(self):
        """Test that all fields are accessible."""
        config = ParsedConfig(
            aoi_path="/aoi.shp",
            output_dir="/output",
            datasets={"FEMA_NFHL": (True, {})},
            exhibits={"LOCATION_MAP": (True, {})},
            global_options={"scale": "auto"},
            metadata={"project_name": "Test"}
        )

        assert config.aoi_path == "/aoi.shp"
        assert config.output_dir == "/output"
        assert config.datasets["FEMA_NFHL"] == (True, {})
        assert config.exhibits["LOCATION_MAP"] == (True, {})
        assert config.global_options["scale"] == "auto"
        assert config.metadata["project_name"] == "Test"
