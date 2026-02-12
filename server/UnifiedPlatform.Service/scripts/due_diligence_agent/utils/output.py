"""
Output manager for structured progress reporting.

This module provides centralized output handling that supports both
human-readable console output and structured JSON output for machine
integration (e.g., C# frontend).
"""

import json
import sys
from enum import Enum
from typing import Any, Dict, Optional


class MessageType(str, Enum):
    """Types of output messages."""
    PROGRESS = "progress"
    WARNING = "warning"
    ERROR = "error"
    COMPLETE = "complete"


class StepStatus(str, Enum):
    """Status values for progress steps."""
    STARTED = "started"
    COMPLETED = "completed"
    FAILED = "failed"
    SKIPPED = "skipped"


class OutputManager:
    """
    Manages output to support both human-readable and JSON modes.

    In human-readable mode (default), outputs traditional print statements.
    In JSON mode, outputs JSON Lines (NDJSON) to stderr for machine parsing,
    with the final manifest path going to stdout.
    """

    def __init__(self, json_mode: bool = False):
        """
        Initialize the output manager.

        Args:
            json_mode: If True, output structured JSON instead of plain text.
        """
        self._json_mode = json_mode
        self._current_step: Optional[str] = None
        self._total_steps: int = 0
        self._completed_steps: int = 0

    def set_total_steps(self, total: int) -> None:
        """
        Set total number of steps for percentage calculation.

        Args:
            total: Total number of steps in the pipeline.
        """
        self._total_steps = total

    def _calculate_pct(self) -> int:
        """Calculate completion percentage."""
        if self._total_steps == 0:
            return 0
        return int((self._completed_steps / self._total_steps) * 100)

    def section(self, title: str) -> None:
        """
        Output a section header.

        Args:
            title: Section title (e.g., "Fetching Data", "Generating Exhibits").
        """
        if self._json_mode:
            self._emit_json({
                "type": MessageType.PROGRESS.value,
                "step": "section",
                "status": StepStatus.STARTED.value,
                "message": title,
                "pct": self._calculate_pct()
            })
        else:
            print(f"\n--- {title} ---")

    def progress(
        self,
        step: str,
        status: StepStatus,
        message: str = ""
    ) -> None:
        """
        Report progress on a step.

        Args:
            step: Step identifier (e.g., "fema", "contour_exhibit").
            status: Current status of the step.
            message: Optional human-readable message.
        """
        self._current_step = step

        if status == StepStatus.COMPLETED:
            self._completed_steps += 1

        if self._json_mode:
            self._emit_json({
                "type": MessageType.PROGRESS.value,
                "step": step,
                "status": status.value,
                "message": message,
                "pct": self._calculate_pct()
            })
        else:
            if status == StepStatus.STARTED:
                print(f"{message or step}...")
            elif status == StepStatus.COMPLETED:
                if message:
                    print(f"  {message}")
            elif status == StepStatus.FAILED:
                print(f"  {message or step} [FAILED]")
            elif status == StepStatus.SKIPPED:
                print(f"  Skipped: {message or step}")

    def info(self, message: str, indent: int = 1) -> None:
        """
        Output an informational message.

        Args:
            message: The message to display.
            indent: Number of indent levels (2 spaces each).
        """
        if self._json_mode:
            self._emit_json({
                "type": MessageType.PROGRESS.value,
                "step": self._current_step or "info",
                "status": "info",
                "message": message,
                "pct": self._calculate_pct()
            })
        else:
            prefix = "  " * indent
            print(f"{prefix}{message}")

    def warning(self, message: str, step: Optional[str] = None) -> None:
        """
        Report a warning.

        Args:
            message: Warning message.
            step: Optional step identifier (defaults to current step).
        """
        if self._json_mode:
            self._emit_json({
                "type": MessageType.WARNING.value,
                "step": step or self._current_step or "unknown",
                "message": message
            })
        else:
            print(f"  WARNING: {message}")

    def error(self, message: str, step: Optional[str] = None) -> None:
        """
        Report an error.

        Args:
            message: Error message.
            step: Optional step identifier (defaults to current step).
        """
        if self._json_mode:
            self._emit_json({
                "type": MessageType.ERROR.value,
                "step": step or self._current_step or "unknown",
                "message": message
            })
        else:
            print(f"Error: {message}")

    def complete(
        self,
        manifest_path: str,
        success: bool,
        partial_failures: int = 0
    ) -> None:
        """
        Report pipeline completion.

        Args:
            manifest_path: Path to the generated manifest.json.
            success: Whether the pipeline completed successfully.
            partial_failures: Number of steps that failed.
        """
        if self._json_mode:
            self._emit_json({
                "type": MessageType.COMPLETE.value,
                "success": success,
                "partial_failures": partial_failures,
                "manifest_path": manifest_path,
                "pct": 100
            })
            # Print manifest path to stdout for C# to capture
            print(manifest_path, file=sys.stdout, flush=True)
        else:
            if success:
                print(f"\nAnalysis complete. Manifest: {manifest_path}")
            else:
                print(f"\nAnalysis finished with {partial_failures} error(s). "
                      f"Manifest: {manifest_path}")

    def _emit_json(self, data: Dict[str, Any]) -> None:
        """
        Emit JSON line to stderr.

        Args:
            data: Dictionary to serialize as JSON.
        """
        print(json.dumps(data), file=sys.stderr, flush=True)


# Global instance
_output_manager: Optional[OutputManager] = None


def init_output(json_mode: bool = False) -> OutputManager:
    """
    Initialize the global output manager.

    Args:
        json_mode: If True, output structured JSON instead of plain text.

    Returns:
        The initialized OutputManager instance.
    """
    global _output_manager
    _output_manager = OutputManager(json_mode)
    return _output_manager


def get_output() -> OutputManager:
    """
    Get the global output manager.

    Returns:
        The OutputManager instance, creating a default one if needed.
    """
    global _output_manager
    if _output_manager is None:
        _output_manager = OutputManager(json_mode=False)
    return _output_manager
