"""
Tests for output manager and manifest writer utilities.
"""

import json
import os
import tempfile
from typing import Generator

import pytest

from due_diligence_agent.utils.output import OutputManager, StepStatus
from due_diligence_agent.utils.manifest import ManifestWriter


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


@pytest.fixture
def output_manager():
    """Create an OutputManager in non-JSON mode for testing."""
    return OutputManager(json_mode=False)


@pytest.fixture
def json_output_manager():
    """Create an OutputManager in JSON mode for testing."""
    return OutputManager(json_mode=True)


@pytest.fixture
def manifest_writer(temp_dir):
    """Create a ManifestWriter for testing."""
    return ManifestWriter(
        output_dir=temp_dir,
        aoi_path="/test/aoi.shp"
    )


# ============================================================================
# Tests: OutputManager
# ============================================================================


class TestOutputManager:
    """Tests for OutputManager class."""

    def test_init_default_non_json_mode(self):
        """Test that default mode is non-JSON."""
        mgr = OutputManager()
        assert mgr._json_mode is False

    def test_init_json_mode(self, json_output_manager):
        """Test that JSON mode can be enabled."""
        assert json_output_manager._json_mode is True

    def test_set_total_steps(self, output_manager):
        """Test setting total steps."""
        output_manager.set_total_steps(10)
        assert output_manager._total_steps == 10

    def test_progress_increments_completed_step(self, output_manager):
        """Test that progress COMPLETED increments completed steps."""
        output_manager.set_total_steps(5)
        output_manager.progress("test", StepStatus.COMPLETED)

        assert output_manager._completed_steps == 1

    def test_step_status_enum_values(self):
        """Test that StepStatus enum has expected values."""
        assert StepStatus.STARTED.value == "started"
        assert StepStatus.COMPLETED.value == "completed"
        assert StepStatus.FAILED.value == "failed"
        assert StepStatus.SKIPPED.value == "skipped"

    def test_json_mode_progress_format(self, json_output_manager, capsys):
        """Test that JSON mode outputs valid JSON."""
        json_output_manager.set_total_steps(2)
        json_output_manager.progress("fema", StepStatus.STARTED, "Downloading FEMA data")

        captured = capsys.readouterr()
        # JSON goes to stderr
        output = captured.err.strip()

        # Should be valid JSON
        data = json.loads(output)
        assert data["type"] == "progress"
        assert data["step"] == "fema"
        assert data["status"] == "started"
        assert data["message"] == "Downloading FEMA data"
        assert "pct" in data

    def test_json_mode_warning_format(self, json_output_manager, capsys):
        """Test that JSON mode outputs warnings as JSON."""
        json_output_manager.warning("Test warning", step="test_step")

        captured = capsys.readouterr()
        output = captured.err.strip()

        data = json.loads(output)
        assert data["type"] == "warning"
        assert data["message"] == "Test warning"
        assert data["step"] == "test_step"

    def test_json_mode_error_format(self, json_output_manager, capsys):
        """Test that JSON mode outputs errors as JSON."""
        json_output_manager.error("Test error", step="test_step")

        captured = capsys.readouterr()
        output = captured.err.strip()

        data = json.loads(output)
        assert data["type"] == "error"
        assert data["message"] == "Test error"
        assert data["step"] == "test_step"

    def test_json_mode_complete_format(self, json_output_manager, capsys):
        """Test that JSON mode outputs completion as JSON."""
        json_output_manager.complete("/path/to/manifest.json", success=True, partial_failures=0)

        captured = capsys.readouterr()
        output = captured.err.strip()

        data = json.loads(output)
        assert data["type"] == "complete"
        assert data["success"] is True
        assert data["manifest_path"] == "/path/to/manifest.json"
        assert data["pct"] == 100

    def test_percentage_calculation(self, output_manager):
        """Test that percentage is calculated correctly."""
        output_manager.set_total_steps(4)

        # First step: 25%
        output_manager.progress("step1", StepStatus.COMPLETED)
        assert output_manager._calculate_pct() == 25

        # Second step: 50%
        output_manager.progress("step2", StepStatus.COMPLETED)
        assert output_manager._calculate_pct() == 50


# ============================================================================
# Tests: ManifestWriter
# ============================================================================


class TestManifestWriter:
    """Tests for ManifestWriter class."""

    def test_init_sets_paths(self, manifest_writer):
        """Test that ManifestWriter initializes with correct paths."""
        assert manifest_writer._aoi_path == "/test/aoi.shp"
        assert manifest_writer._logs_dir == os.path.join(manifest_writer._output_dir, "logs")
        assert manifest_writer._entries == []
        assert manifest_writer._errors == []
        assert manifest_writer._warnings == []

    def test_add_dataset_entry(self, manifest_writer):
        """Test adding a dataset entry."""
        manifest_writer.add_dataset_entry(
            id="fema",
            path="fema/flood_zones.shp",
            format="shp",
            success=True,
            metadata={"zones_count": 5}
        )

        assert len(manifest_writer._entries) == 1
        entry = manifest_writer._entries[0]
        assert entry.type == "dataset"
        assert entry.id == "fema"
        assert entry.path == "fema/flood_zones.shp"
        assert entry.format == "shp"
        assert entry.success is True
        assert entry.metadata["zones_count"] == 5

    def test_add_exhibit_entry(self, manifest_writer):
        """Test adding an exhibit entry."""
        manifest_writer.add_exhibit_entry(
            id="vicinity_map",
            path="exhibits/vicinity_map.pdf",
            success=True
        )

        assert len(manifest_writer._entries) == 1
        entry = manifest_writer._entries[0]
        assert entry.type == "exhibit"
        assert entry.id == "vicinity_map"
        assert entry.format == "pdf"

    def test_add_error(self, manifest_writer):
        """Test adding an error."""
        manifest_writer.add_error("fema", "Connection timeout")

        assert len(manifest_writer._errors) == 1
        assert manifest_writer._errors[0].step == "fema"
        assert manifest_writer._errors[0].message == "Connection timeout"

    def test_add_warning(self, manifest_writer):
        """Test adding a warning."""
        manifest_writer.add_warning("dem", "Large file size")

        assert len(manifest_writer._warnings) == 1
        assert manifest_writer._warnings[0].step == "dem"
        assert manifest_writer._warnings[0].message == "Large file size"

    def test_get_error_count(self, manifest_writer):
        """Test getting error count."""
        manifest_writer.add_error("fema", "Error 1")
        manifest_writer.add_error("nwi", "Error 2")
        assert manifest_writer.get_error_count() == 2

    def test_get_warning_count(self, manifest_writer):
        """Test getting warning count."""
        manifest_writer.add_warning("dem", "Warning 1")
        assert manifest_writer.get_warning_count() == 1

    def test_write_creates_file(self, manifest_writer, temp_dir):
        """Test that write() creates manifest.json file."""
        manifest_writer.add_dataset_entry(
            id="fema",
            path="fema/flood_zones.shp",
            format="shp",
            success=True
        )

        manifest_path = manifest_writer.write()

        assert os.path.exists(manifest_path)
        assert manifest_path.endswith(os.path.join("logs", "manifest.json"))

    def test_write_valid_json(self, manifest_writer, temp_dir):
        """Test that written file is valid JSON."""
        manifest_writer.add_dataset_entry(
            id="fema",
            path="fema/flood_zones.shp",
            format="shp",
            success=True
        )

        manifest_path = manifest_writer.write()

        with open(manifest_path, "r") as f:
            data = json.load(f)

        assert data["version"] == "1.0"
        assert len(data["files"]) == 1
        assert "generated" in data

    def test_multiple_entries(self, manifest_writer):
        """Test adding multiple entries."""
        manifest_writer.add_dataset_entry("fema", "fema/data.shp", "shp", True)
        manifest_writer.add_dataset_entry("nwi", "nwi/wetlands.shp", "shp", True)
        manifest_writer.add_exhibit_entry("vicinity_map", "exhibits/map.pdf", True)

        assert len(manifest_writer._entries) == 3

    def test_failed_entry(self, manifest_writer):
        """Test adding a failed entry."""
        manifest_writer.add_dataset_entry(
            id="noaa",
            path="",
            format="",
            success=False,
            error="Service unavailable"
        )

        assert len(manifest_writer._entries) == 1
        entry = manifest_writer._entries[0]
        assert entry.success is False
        assert entry.error == "Service unavailable"

    def test_get_failed_entries(self, manifest_writer):
        """Test getting failed entries."""
        manifest_writer.add_dataset_entry("fema", "fema/data.shp", "shp", True)
        manifest_writer.add_dataset_entry("noaa", "", "", False, error="Timeout")

        failed = manifest_writer.get_failed_entries()
        assert len(failed) == 1
        assert failed[0].id == "noaa"
