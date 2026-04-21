"""
Tests for manifest writer.
"""

import json
import os

from due_diligence_agent.utils.manifest import ManifestWriter


def test_manifest_writer_records_entries_and_errors(tmp_path):
    writer = ManifestWriter(str(tmp_path), "aoi.shp")
    writer.add_dataset_entry("fema", "fema.shp", "shp", success=True)
    writer.add_exhibit_entry("location_map", "location.pdf", success=False, error="failed")
    writer.add_error("noaa", "NOAA failed")
    writer.add_warning("fema", "missing layer")

    manifest_path = writer.write()
    assert os.path.exists(manifest_path)
    assert manifest_path.endswith(os.path.join("logs", "manifest.json"))

    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    assert manifest["partial_failures"] == 1
    assert manifest["success"] is False
    assert len(manifest["errors"]) == 1
    assert len(manifest["warnings"]) == 1


def test_manifest_writer_get_failed_entries(tmp_path):
    writer = ManifestWriter(str(tmp_path), "aoi.shp")
    writer.add_dataset_entry("fema", "fema.shp", "shp", success=True)
    writer.add_exhibit_entry("location_map", "location.pdf", success=False, error="failed")

    failed = writer.get_failed_entries()
    assert len(failed) == 1
    assert failed[0].id == "location_map"
