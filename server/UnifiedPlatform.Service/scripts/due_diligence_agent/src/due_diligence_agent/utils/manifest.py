"""
Manifest writer for pipeline output tracking.

This module generates a manifest.json file that documents all outputs
from a pipeline run, including datasets, exhibits, and any errors
or warnings encountered.
"""

import json
import os
from dataclasses import dataclass, field
from datetime import datetime
from typing import Any, Dict, List, Optional


@dataclass
class ManifestEntry:
    """A single entry in the manifest file list."""
    type: str  # "dataset", "exhibit", "analysis", "report"
    id: str  # e.g., "fema", "location_map"
    path: str  # File path (relative to output_dir or absolute)
    format: str  # e.g., "shp", "pdf", "json", "gpkg", "tif"
    success: bool  # Whether generation succeeded
    error: Optional[str] = None  # Error message if failed
    metadata: Optional[Dict[str, Any]] = None  # Additional metadata


@dataclass
class ManifestError:
    """An error recorded in the manifest."""
    step: str
    message: str


@dataclass
class ManifestWarning:
    """A warning recorded in the manifest."""
    step: str
    message: str


class ManifestWriter:
    """
    Writes pipeline manifest.json documenting all outputs.

    The manifest provides a machine-readable summary of what was
    produced by a pipeline run, enabling the C# frontend to
    discover and present outputs to the user.
    """

    def __init__(self, output_dir: str, aoi_path: str):
        """
        Initialize the manifest writer.

        Args:
            output_dir: Directory where outputs are written.
            aoi_path: Path to the input AOI file.
        """
        self._output_dir = output_dir
        self._logs_dir = os.path.join(output_dir, "logs")
        self._aoi_path = aoi_path
        self._entries: List[ManifestEntry] = []
        self._errors: List[ManifestError] = []
        self._warnings: List[ManifestWarning] = []
        self._start_time = datetime.now()

    def add_entry(
        self,
        entry_type: str,
        id: str,
        path: str,
        format: str,
        success: bool,
        error: Optional[str] = None,
        metadata: Optional[Dict[str, Any]] = None
    ) -> None:
        """
        Add a file entry to the manifest.

        Args:
            entry_type: Type of entry ("dataset", "exhibit", "analysis", "report").
            id: Identifier for the entry (e.g., "fema", "location_map").
            path: Path to the generated file.
            format: File format (e.g., "shp", "pdf", "json").
            success: Whether the file was generated successfully.
            error: Error message if generation failed.
            metadata: Optional additional metadata.
        """
        self._entries.append(ManifestEntry(
            type=entry_type,
            id=id,
            path=path,
            format=format,
            success=success,
            error=error,
            metadata=metadata
        ))

    def add_dataset_entry(
        self,
        id: str,
        path: str,
        format: str,
        success: bool = True,
        error: Optional[str] = None,
        metadata: Optional[Dict[str, Any]] = None
    ) -> None:
        """
        Add a dataset entry to the manifest.

        Args:
            id: Dataset identifier (e.g., "fema", "nwi").
            path: Path to the generated file.
            format: File format.
            success: Whether successful.
            error: Error message if failed.
            metadata: Optional metadata.
        """
        self.add_entry("dataset", id, path, format, success, error, metadata)

    def add_exhibit_entry(
        self,
        id: str,
        path: str,
        success: bool = True,
        error: Optional[str] = None,
        metadata: Optional[Dict[str, Any]] = None
    ) -> None:
        """
        Add an exhibit entry to the manifest.

        Args:
            id: Exhibit identifier (e.g., "location_map", "contour_exhibit").
            path: Path to the generated PDF.
            success: Whether successful.
            error: Error message if failed.
            metadata: Optional metadata.
        """
        self.add_entry("exhibit", id, path, "pdf", success, error, metadata)

    def add_error(self, step: str, message: str) -> None:
        """
        Record an error that occurred during processing.

        Args:
            step: Step identifier where error occurred.
            message: Error message.
        """
        self._errors.append(ManifestError(step=step, message=message))

    def add_warning(self, step: str, message: str) -> None:
        """
        Record a warning that occurred during processing.

        Args:
            step: Step identifier where warning occurred.
            message: Warning message.
        """
        self._warnings.append(ManifestWarning(step=step, message=message))

    def get_error_count(self) -> int:
        """Get the number of errors recorded."""
        return len(self._errors)

    def get_warning_count(self) -> int:
        """Get the number of warnings recorded."""
        return len(self._warnings)

    def get_failed_entries(self) -> List[ManifestEntry]:
        """Get list of entries that failed."""
        return [e for e in self._entries if not e.success]

    def write(self) -> str:
        """
        Write manifest.json and return its path.

        Returns:
            Absolute path to the written manifest.json file.
        """
        end_time = datetime.now()
        duration_seconds = (end_time - self._start_time).total_seconds()

        # Count partial failures
        partial_failures = len([e for e in self._entries if not e.success])

        # Build manifest structure
        manifest = {
            "version": "1.0",
            "generated": end_time.isoformat(),
            "duration_seconds": round(duration_seconds, 2),
            "aoi_path": self._aoi_path,
            "output_dir": self._output_dir,
            "success": len(self._errors) == 0 and partial_failures == 0,
            "partial_failures": partial_failures,
            "files": [
                {
                    "type": entry.type,
                    "id": entry.id,
                    "path": entry.path,
                    "format": entry.format,
                    "success": entry.success,
                    **({"error": entry.error} if entry.error else {}),
                    **({"metadata": entry.metadata} if entry.metadata else {})
                }
                for entry in self._entries
            ],
            "errors": [
                {"step": e.step, "message": e.message}
                for e in self._errors
            ],
            "warnings": [
                {"step": w.step, "message": w.message}
                for w in self._warnings
            ]
        }

        # Write to file
        os.makedirs(self._logs_dir, exist_ok=True)
        manifest_path = os.path.join(self._logs_dir, "manifest.json")
        with open(manifest_path, "w", encoding="utf-8") as f:
            json.dump(manifest, f, indent=2)

        return manifest_path
