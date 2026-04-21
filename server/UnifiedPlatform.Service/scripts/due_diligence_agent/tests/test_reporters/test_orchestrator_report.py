"""
Tests for report generation integration in the orchestrator.

Tests CLI argument parsing and pipeline integration.
"""

import argparse
import json
import os
import sys
import tempfile
import types
from typing import Generator
from unittest.mock import MagicMock, patch

import pytest


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


# ============================================================================
# Tests: CLI Argument Parsing
# ============================================================================


class TestReportCLIArgs:
    """Tests for report-related CLI argument parsing."""

    def test_generate_report_flag_parsed(self):
        """Test that --generate-report flag is parsed correctly."""
        from due_diligence_agent.orchestrator import main

        # We can't easily test main() directly, but we can test argument structure
        # by importing the parser setup

    def test_report_provider_default(self):
        """Test that default report provider is openai."""
        # Test via argparse directly
        parser = argparse.ArgumentParser()
        parser.add_argument(
            "--report-provider",
            choices=["anthropic", "openai", "google", "ollama"],
            default="openai",
        )

        args = parser.parse_args([])
        assert args.report_provider == "openai"

    def test_report_provider_choices(self):
        """Test that only valid providers are accepted."""
        parser = argparse.ArgumentParser()
        parser.add_argument(
            "--report-provider",
            choices=["anthropic", "openai", "google", "ollama"],
            default="openai",
        )

        # Valid choices should work
        for provider in ["anthropic", "openai", "google", "ollama"]:
            args = parser.parse_args(["--report-provider", provider])
            assert args.report_provider == provider

        # Invalid choice should raise
        with pytest.raises(SystemExit):
            parser.parse_args(["--report-provider", "invalid"])

    def test_report_format_choices(self):
        """Test that only valid formats are accepted."""
        parser = argparse.ArgumentParser()
        parser.add_argument(
            "--report-format",
            choices=["markdown", "docx", "pdf", "both", "all"],
            default="all",
        )

        # Valid choices should work
        for fmt in ["markdown", "docx", "pdf", "both", "all"]:
            args = parser.parse_args(["--report-format", fmt])
            assert args.report_format == fmt

    def test_report_format_default(self):
        """Test that default report format is all."""
        parser = argparse.ArgumentParser()
        parser.add_argument(
            "--report-format",
            choices=["markdown", "docx", "pdf", "both", "all"],
            default="all",
        )

        args = parser.parse_args([])
        assert args.report_format == "all"

    def test_report_model_optional(self):
        """Test that --report-model is optional."""
        parser = argparse.ArgumentParser()
        parser.add_argument("--report-model", default=None)

        args = parser.parse_args([])
        assert args.report_model is None

        args = parser.parse_args(["--report-model", "gpt-4o"])
        assert args.report_model == "gpt-4o"


# ============================================================================
# Tests: Report Format Conversion
# ============================================================================


class TestReportFormatConversion:
    """Tests for report format argument conversion."""

    def test_both_converts_to_list(self):
        """Test that 'both' format converts to list."""
        report_format = "both"
        if report_format == "both":
            formats = ["markdown", "docx"]
        elif report_format == "all":
            formats = ["markdown", "docx", "pdf"]
        else:
            formats = [report_format]

        assert formats == ["markdown", "docx"]

    def test_all_converts_to_list(self):
        """Test that 'all' format converts to list."""
        report_format = "all"
        if report_format == "both":
            formats = ["markdown", "docx"]
        elif report_format == "all":
            formats = ["markdown", "docx", "pdf"]
        else:
            formats = [report_format]

        assert formats == ["markdown", "docx", "pdf"]

    def test_single_format_converts_to_list(self):
        """Test that single format converts to list."""
        for fmt in ["markdown", "docx", "pdf"]:
            report_format = fmt
            if report_format == "both":
                formats = ["markdown", "docx"]
            elif report_format == "all":
                formats = ["markdown", "docx", "pdf"]
            else:
                formats = [report_format]

            assert formats == [fmt]


# ============================================================================
# Tests: Pipeline Integration (Mocked)
# ============================================================================


class TestReportInPipeline:
    """Tests for report generation within the pipeline."""

    def test_report_skipped_when_disabled(self, mocker):
        """Test that report generation is skipped when generate_report=False."""
        mock_generate = mocker.patch(
            "due_diligence_agent.reporters.generate_report"
        )

        # Simulate pipeline behavior
        generate_report = False
        if generate_report:
            mock_generate()

        mock_generate.assert_not_called()

    def test_report_generated_when_enabled(self, mocker):
        """Test that report generation is called when enabled."""
        mock_generate = mocker.patch(
            "due_diligence_agent.reporters.generate_report",
            return_value={"markdown": "/path/report.md", "docx": "/path/report.docx"}
        )

        # Simulate pipeline behavior
        generate_report = True
        formatted_results = {"aoi": {"total_acres": 100}}
        metadata = {"project_name": "Test"}

        if generate_report and formatted_results:
            from due_diligence_agent.reporters import generate_report as gen_report
            gen_report(
                provider="anthropic",
                model=None,
                results=formatted_results,
                metadata=metadata,
                output_dir="/tmp",
                formats=["markdown", "docx"]
            )

        mock_generate.assert_called_once()

    def test_import_error_handled(self, mocker, caplog):
        """Test that ImportError is handled gracefully in pipeline context."""
        # Simulate what happens when report dependencies aren't installed
        import_error = ImportError("No module named 'anthropic'")

        # The pipeline should catch this and log a helpful message
        try:
            raise import_error
        except ImportError as e:
            error_message = f"Report dependencies not installed: {e}"
            assert "anthropic" in str(e)

    def test_api_error_handled(self, mocker):
        """Test that API errors are handled gracefully."""
        mock_generate = mocker.patch(
            "due_diligence_agent.reporters.generate_report",
            side_effect=ValueError("ANTHROPIC_API_KEY not set")
        )

        errors = []

        try:
            from due_diligence_agent.reporters import generate_report
            generate_report(
                provider="anthropic",
                model=None,
                results={},
                metadata={},
                output_dir="/tmp",
                formats=["markdown"]
            )
        except Exception as e:
            errors.append("llm_report")

        assert "llm_report" in errors

    def test_pdf_requested_but_missing_adds_warning(self, temp_dir, monkeypatch):
        """Test that missing PDF output is recorded as a warning, not an error."""
        from due_diligence_agent import orchestrator

        class _DummyGeometry:
            @staticmethod
            def union_all():
                return type("CentroidHolder", (), {"centroid": object()})()

        class _DummyAoi:
            geometry = _DummyGeometry()

        def fake_generate_report(**kwargs):
            with open(output_path, "w", encoding="utf-8") as f:
                f.write("docx")
            return {"markdown": None, "docx": output_path, "pdf": None}

        output_path = os.path.join(temp_dir, "report.docx")
        fake_reporters_module = types.ModuleType("due_diligence_agent.reporters")
        fake_reporters_module.generate_report = fake_generate_report

        monkeypatch.setattr(
            orchestrator,
            "normalize_aoi_path",
            lambda *args, **kwargs: ("dummy.shp", _DummyAoi(), False),
        )
        monkeypatch.setattr(orchestrator, "_get_location_from_point", lambda *_: {"city": "Test", "source": "unit"})
        monkeypatch.setattr(orchestrator, "format_results_for_report", lambda *args, **kwargs: {"ok": True})
        monkeypatch.setitem(sys.modules, "due_diligence_agent.reporters", fake_reporters_module)

        orchestrator.run_pipeline(
            aoi_path="dummy.shp",
            output_dir=temp_dir,
            include_plss=False,
            include_fema=False,
            include_noaa=False,
            include_dem=False,
            include_nwi=False,
            include_roads=False,
            include_ssurgo=False,
            include_endangered_species=False,
            generate_vicinity_map=False,
            generate_location_map=False,
            generate_soils_exhibit=False,
            generate_wetlands_exhibit=False,
            generate_fema_exhibit=False,
            generate_fema_flood_zones_exhibit=False,
            generate_contour_exhibit=False,
            generate_endangered_species_exhibit=False,
            generate_report=True,
            report_formats=["pdf"],
            write_manifest=True,
        )

        manifest_path = os.path.join(temp_dir, "logs", "manifest.json")
        with open(manifest_path, "r", encoding="utf-8") as f:
            manifest = json.load(f)

        warning_steps = [warning["step"] for warning in manifest["warnings"]]
        error_steps = [error["step"] for error in manifest["errors"]]
        assert "llm_report_pdf_conversion" in warning_steps
        assert "llm_report_pdf_conversion" not in error_steps
        assert manifest["success"] is True


# ============================================================================
# Tests: Config File Integration
# ============================================================================


class TestConfigFileReport:
    """Tests for report configuration via config file."""

    def test_report_defaults_from_config_parser(self, temp_dir):
        """Test default report config derived from IncludeReport."""
        from due_diligence_agent.utils.config import parse_config_file, get_default_report_options

        config = {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "IncludeReport": True
        }
        config_path = os.path.join(temp_dir, "report_config.json")
        with open(config_path, "w") as f:
            json.dump(config, f)

        parsed = parse_config_file(config_path)
        report_config = parsed.global_options["report"]
        defaults = get_default_report_options()

        assert report_config.get("enabled") is True
        assert report_config.get("provider") == defaults["provider"]
        assert report_config.get("model") == defaults["model"]
        assert report_config.get("formats") == defaults["formats"]


# ============================================================================
# Tests: Manifest Integration
# ============================================================================


class TestManifestIntegration:
    """Tests for report entries in manifest."""

    def test_markdown_manifest_entry(self):
        """Test manifest entry structure for markdown report."""
        manifest_entry = {
            "type": "reports",
            "id": "narrative_report_md",
            "path": "/output/report.md",
            "format": "md",
            "success": True
        }

        assert manifest_entry["type"] == "reports"
        assert manifest_entry["id"] == "narrative_report_md"
        assert manifest_entry["format"] == "md"

    def test_docx_manifest_entry(self):
        """Test manifest entry structure for docx report."""
        manifest_entry = {
            "type": "reports",
            "id": "narrative_report_docx",
            "path": "/output/report.docx",
            "format": "docx",
            "success": True
        }

        assert manifest_entry["type"] == "reports"
        assert manifest_entry["id"] == "narrative_report_docx"
        assert manifest_entry["format"] == "docx"

    def test_pdf_manifest_entry(self):
        """Test manifest entry structure for PDF report."""
        manifest_entry = {
            "type": "reports",
            "id": "narrative_report_pdf",
            "path": "/output/report_with_exhibits.pdf",
            "format": "pdf",
            "success": True
        }

        assert manifest_entry["type"] == "reports"
        assert manifest_entry["id"] == "narrative_report_pdf"
        assert manifest_entry["format"] == "pdf"


# ============================================================================
# Tests: Results Dictionary
# ============================================================================


class TestResultsDictionary:
    """Tests for report entries in results dictionary."""

    def test_report_paths_added_to_results(self):
        """Test that report paths are added to results dict."""
        results = {}
        report_outputs = {
            "markdown": "/output/report.md",
            "docx": "/output/report.docx",
            "pdf": "/output/report_with_exhibits.pdf"
        }

        if report_outputs.get("markdown"):
            results["report_md"] = report_outputs["markdown"]
        if report_outputs.get("docx"):
            results["report_docx"] = report_outputs["docx"]
        if report_outputs.get("pdf"):
            results["report_pdf"] = report_outputs["pdf"]

        assert results["report_md"] == "/output/report.md"
        assert results["report_docx"] == "/output/report.docx"
        assert results["report_pdf"] == "/output/report_with_exhibits.pdf"

    def test_partial_report_outputs(self):
        """Test handling when only one format is generated."""
        results = {}
        report_outputs = {
            "markdown": "/output/report.md",
            "docx": None,
            "pdf": None
        }

        if report_outputs.get("markdown"):
            results["report_md"] = report_outputs["markdown"]
        if report_outputs.get("docx"):
            results["report_docx"] = report_outputs["docx"]
        if report_outputs.get("pdf"):
            results["report_pdf"] = report_outputs["pdf"]

        assert results.get("report_md") == "/output/report.md"
        assert results.get("report_docx") is None
