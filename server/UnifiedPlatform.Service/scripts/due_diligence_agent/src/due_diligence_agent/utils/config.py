"""
Configuration parser for JSON config file input.

This module provides parsing and validation for JSON configuration files,
enabling the C# frontend to pass complex job configurations without
constructing long CLI argument strings.
"""

import json
import os
from dataclasses import dataclass, field
from typing import Any, Dict, List, Optional, Tuple


@dataclass
class ParsedConfig:
    """Parsed and validated configuration from JSON file or CLI args."""
    aoi_path: str
    output_dir: str
    # Dict of dataset_id -> (enabled, options_dict)
    datasets: Dict[str, Tuple[bool, Dict[str, Any]]] = field(default_factory=dict)
    # Dict of exhibit_id -> (enabled, options_dict)
    exhibits: Dict[str, Tuple[bool, Dict[str, Any]]] = field(default_factory=dict)
    # Global options like scale
    global_options: Dict[str, Any] = field(default_factory=dict)
    # Project metadata
    metadata: Dict[str, str] = field(default_factory=dict)


def get_default_report_options() -> Dict[str, Any]:
    """
    Get default report generation options.

    Returns:
        Dict with default report settings.
    """
    return {
        "enabled": False,
        "provider": "openai",
        "model": None,
        "formats": ["markdown", "docx", "pdf"],
        "max_tokens": 48000
    }


def get_default_global_options() -> Dict[str, Any]:
    """
    Get default global options (developer-controlled).

    Returns:
        Dict with default global options.
    """
    return {
        "scale": None,
        "report": get_default_report_options()
    }


def _parse_map_scale(raw: Dict[str, Any]) -> Optional[int]:
    """
    Parse MapScale from config.

    Args:
        raw: Raw configuration dictionary.

    Returns:
        Parsed map scale or None for auto.
    """
    if "MapScale" not in raw:
        return None

    map_scale = raw["MapScale"]
    if map_scale is None:
        return None
    if isinstance(map_scale, bool):
        raise ValueError("'MapScale' must be an integer (0=auto)")
    if isinstance(map_scale, int):
        return None if map_scale == 0 else map_scale

    raise ValueError("'MapScale' must be an integer (0=auto)")


def _parse_include_report(raw: Dict[str, Any]) -> Optional[bool]:
    """
    Parse IncludeReport from config.

    Args:
        raw: Raw configuration dictionary.

    Returns:
        Parsed IncludeReport value or None if not provided.
    """
    if "IncludeReport" not in raw:
        return None

    include_report = raw["IncludeReport"]
    if isinstance(include_report, bool):
        return include_report
    if isinstance(include_report, int):
        return bool(include_report)

    raise ValueError("'IncludeReport' must be a boolean or integer")


def _parse_report_prompts(raw: Dict[str, Any]) -> Optional[Dict[str, str]]:
    """
    Parse report prompts from config.

    Args:
        raw: Raw configuration dictionary.

    Returns:
        Prompt dictionary or None if not provided.
    """
    if "ReportPrompts" not in raw:
        return None

    report_prompts = raw["ReportPrompts"]
    if report_prompts is None:
        return None
    if not isinstance(report_prompts, dict):
        raise ValueError("'ReportPrompts' must be a dictionary")

    parsed: Dict[str, str] = {}
    for key, value in report_prompts.items():
        if not isinstance(key, str) or not key.strip():
            raise ValueError("'ReportPrompts' keys must be non-empty strings")
        if not isinstance(value, str) or not value.strip():
            raise ValueError("'ReportPrompts' values must be non-empty strings")
        parsed[key.strip().upper()] = value

    return parsed


def _build_global_options(raw: Dict[str, Any]) -> Dict[str, Any]:
    """
    Build global options from defaults and top-level fields.

    Args:
        raw: Raw configuration dictionary.

    Returns:
        Global options dictionary for ParsedConfig.
    """
    global_options = get_default_global_options()
    global_options["scale"] = _parse_map_scale(raw)

    include_report = _parse_include_report(raw)
    if include_report is not None:
        global_options["report"]["enabled"] = include_report

    report_prompts = _parse_report_prompts(raw)
    if report_prompts is not None:
        global_options["report"]["prompts"] = report_prompts

    return global_options


def parse_config_file(config_path: str) -> ParsedConfig:
    """
    Parse a JSON configuration file.

    Args:
        config_path: Path to the JSON config file.

    Returns:
        ParsedConfig with validated settings.

    Raises:
        ValueError: If required fields are missing or invalid.
        FileNotFoundError: If config file doesn't exist.
        json.JSONDecodeError: If config file is not valid JSON.

    Example config file (portal format):
        {
            "aoi_path": "/path/to/aoi.shp",
            "output_dir": "/path/to/output",
            "ProjectName": "My Project",
            "ProjectNumber": "2025-001",
            "CompanyName": "Atwell",
            "DrawnBy": "AI",
            "LogoUrl": "/path/to/logo.png",
            "MapScale": 0,
            "IncludeReport": true,
            "datasets": [
                {"code": "FEMA_NFHL", "enabled": true},
                {"code": "USGS_TOPO", "options": {"INCLUDE_LAZ": false}}
            ],
            "exhibits": [
                {
                    "code": "TOPO_MAP",
                    "enabled": true,
                    "options": {"MINOR_CONTOUR": 2, "MAJOR_CONTOUR": 10}
                }
            ]
        }

    Portal field reference:
        - ProjectName: Project name for exhibits (default: "DUE DILIGENCE REPORT")
        - ProjectNumber: Project number for exhibits (default: "TBD")
        - CompanyName: Company name for exhibits (default: "ATWELL")
        - DrawnBy: Drawn by field for exhibits (default: "AI")
        - LogoUrl: Path to logo image file for exhibits
        - MapScale: Scale in feet per inch (0=auto, otherwise integer)
        - IncludeReport: Generate LLM narrative report (false=no, true=yes)
    """
    if not os.path.exists(config_path):
        raise FileNotFoundError(f"Config file not found: {config_path}")

    with open(config_path, 'r', encoding='utf-8') as f:
        raw = json.load(f)

    return _parse_config_dict(raw)


def _parse_config_dict(raw: Dict[str, Any]) -> ParsedConfig:
    """
    Parse a configuration dictionary.

    Args:
        raw: Raw configuration dictionary.

    Returns:
        ParsedConfig with validated settings.

    Raises:
        ValueError: If required fields are missing or invalid.
    """
    # Validate required fields
    aoi_path = raw.get("aoi_path")
    if not aoi_path:
        raise ValueError("Config must specify 'aoi_path'")

    output_dir = raw.get("output_dir")
    if not output_dir:
        raise ValueError("Config must specify 'output_dir'")

    # Disallow user-provided global options (developer defaults only)
    if "global_options" in raw:
        raise ValueError("'global_options' is not supported in config files")

    # Parse datasets (list-based format only)
    datasets = _parse_items_config(raw.get("datasets", []), "dataset")

    # Parse exhibits (list-based format only)
    exhibits = _parse_items_config(raw.get("exhibits", []), "exhibit")

    # Build global options from defaults + top-level fields
    global_options = _build_global_options(raw)

    # Parse metadata - check top-level portal fields first, then nested metadata
    metadata = {}

    # Top-level portal fields
    portal_metadata_fields = ["ProjectName", "ProjectNumber", "CompanyName", "DrawnBy", "LogoUrl"]
    for field in portal_metadata_fields:
        if field in raw:
            metadata[field] = raw[field]

    # Also support nested metadata dict (merge, top-level takes precedence)
    nested_metadata = raw.get("metadata", {})
    if not isinstance(nested_metadata, dict):
        raise ValueError("'metadata' must be a dictionary")
    for key, value in nested_metadata.items():
        if key not in metadata:
            metadata[key] = value

    return ParsedConfig(
        aoi_path=aoi_path,
        output_dir=output_dir,
        datasets=datasets,
        exhibits=exhibits,
        global_options=global_options,
        metadata=metadata
    )


def _parse_items_config(
    items: Any,
    item_type: str
) -> Dict[str, Tuple[bool, Dict[str, Any]]]:
    """
    Parse dataset or exhibit configuration items.

    Supports one format:
        - List of objects: [{"code": "FEMA_NFHL", "enabled": true, "options": {...}}]

    Args:
        items: List of item configurations.
        item_type: "dataset" or "exhibit" for error messages.

    Returns:
        Dict mapping item_id to (enabled, options) tuple.

    Raises:
        ValueError: If item configuration is invalid.
    """
    if items is None:
        return {}
    if isinstance(items, dict):
        raise ValueError(
            f"'{item_type}s' must be a list of objects with a 'code' field"
        )
    if not isinstance(items, list):
        raise ValueError(
            f"'{item_type}s' must be a list of objects with a 'code' field"
        )

    result: Dict[str, Tuple[bool, Dict[str, Any]]] = {}
    for index, item_config in enumerate(items):
        if not isinstance(item_config, dict):
            raise ValueError(
                f"Invalid {item_type} config at index {index}: expected object"
            )
        item_id = item_config.get("code")
        if not isinstance(item_id, str) or not item_id.strip():
            raise ValueError(
                f"Invalid {item_type} config at index {index}: 'code' is required"
            )
        if item_id in result:
            raise ValueError(
                f"Duplicate {item_type} code '{item_id}' in configuration"
            )

        enabled = item_config.get("enabled", True)
        if not isinstance(enabled, bool):
            raise ValueError(
                f"'{item_id}' {item_type} 'enabled' must be a boolean"
            )
        options = item_config.get("options", {})
        if options is None:
            options = {}
        if not isinstance(options, dict):
            raise ValueError(
                f"'{item_id}' {item_type} 'options' must be a dictionary"
            )

        result[item_id] = (enabled, options)

    return result


def build_config_from_args(
    aoi_path: str,
    output_dir: str,
    dataset_flags: Dict[str, bool],
    dataset_options: Dict[str, Dict[str, Any]],
    exhibit_flags: Dict[str, bool],
    exhibit_options: Dict[str, Dict[str, Any]],
    global_options: Optional[Dict[str, Any]] = None,
    metadata: Optional[Dict[str, str]] = None
) -> ParsedConfig:
    """
    Build a ParsedConfig from CLI arguments.

    This function converts the flat CLI argument structure into
    a ParsedConfig object for uniform handling.

    Args:
        aoi_path: Path to AOI file.
        output_dir: Output directory.
        dataset_flags: Dict of dataset_id -> enabled.
        dataset_options: Dict of dataset_id -> options dict.
        exhibit_flags: Dict of exhibit_id -> enabled.
        exhibit_options: Dict of exhibit_id -> options dict.
        global_options: Optional global options dict.
        metadata: Optional metadata dict.

    Returns:
        ParsedConfig ready for pipeline execution.
    """
    # Combine flags and options for datasets
    datasets = {}
    for ds_id, enabled in dataset_flags.items():
        options = dataset_options.get(ds_id, {})
        datasets[ds_id] = (enabled, options)

    # Combine flags and options for exhibits
    exhibits = {}
    for ex_id, enabled in exhibit_flags.items():
        options = exhibit_options.get(ex_id, {})
        exhibits[ex_id] = (enabled, options)

    merged_global_options = get_default_global_options()
    if global_options:
        merged_global_options.update(global_options)

    return ParsedConfig(
        aoi_path=aoi_path,
        output_dir=output_dir,
        datasets=datasets,
        exhibits=exhibits,
        global_options=merged_global_options,
        metadata=metadata or {}
    )


def get_default_metadata() -> Dict[str, str]:
    """
    Get default metadata values.

    Returns:
        Dict with default metadata fields.
    """
    return {
        "ProjectName": "DUE DILIGENCE REPORT",
        "ProjectNumber": "TBD",
        "CompanyName": "ATWELL",
        "DrawnBy": "AI"
    }


def merge_metadata(
    provided: Dict[str, str],
    defaults: Optional[Dict[str, str]] = None
) -> Dict[str, str]:
    """
    Merge provided metadata with defaults.

    Args:
        provided: User-provided metadata.
        defaults: Default values (uses get_default_metadata() if None).

    Returns:
        Merged metadata dict.
    """
    if defaults is None:
        defaults = get_default_metadata()

    result = defaults.copy()
    result.update(provided)
    return result
