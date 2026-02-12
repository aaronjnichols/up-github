"""
Dataset registry with auto-discovery for due diligence services.

This module provides a decorator-based registration system that allows
dataset services to register themselves with metadata for capabilities
reporting and dynamic orchestration.
"""

import importlib
import os
from dataclasses import dataclass, field
from typing import Any, Callable, Dict, List, Optional


@dataclass
class OptionInfo:
    """Metadata for a configurable option."""
    name: str
    type: str  # "bool", "str", "int", "float", "list"
    default: Any
    description: str
    choices: Optional[List[Any]] = None


@dataclass
class DatasetInfo:
    """Metadata for a registered dataset service."""
    id: str
    name: str
    description: str
    default_enabled: bool
    download_func: Callable
    options: List[OptionInfo] = field(default_factory=list)
    result_keys: List[str] = field(default_factory=list)


# Global registry storage
_DATASET_REGISTRY: Dict[str, DatasetInfo] = {}
_DISCOVERED = False


def register_dataset(
    id: str,
    name: str,
    description: str,
    default_enabled: bool = True,
    options: Optional[List[Dict[str, Any]]] = None,
    result_keys: Optional[List[str]] = None
) -> Callable:
    """
    Decorator to register a dataset download function.

    Args:
        id: Unique identifier for the dataset (e.g., "fema", "nwi").
        name: Human-readable name (e.g., "FEMA Flood Zones").
        description: Description for UI tooltips.
        default_enabled: Whether enabled by default in UI.
        options: List of option dicts with keys: name, type, default, description.
        result_keys: Keys this dataset adds to the results dict.

    Returns:
        Decorator function.

    Example:
        @register_dataset(
            id="fema",
            name="FEMA Flood Zones",
            description="Download FEMA NFHL flood hazard data",
            default_enabled=True,
            options=[
                {"name": "output_format", "type": "str", "default": "shp",
                 "description": "Output format: 'shp' or 'gpkg'"}
            ],
            result_keys=["fema_files"]
        )
        def download_fema_data(aoi_path, output_dir, **options):
            ...
    """
    def decorator(func: Callable) -> Callable:
        # Convert option dicts to OptionInfo objects
        option_list = []
        if options:
            for opt in options:
                option_list.append(OptionInfo(
                    name=opt["name"],
                    type=opt["type"],
                    default=opt.get("default"),
                    description=opt.get("description", ""),
                    choices=opt.get("choices")
                ))

        # Register the dataset
        _DATASET_REGISTRY[id] = DatasetInfo(
            id=id,
            name=name,
            description=description,
            default_enabled=default_enabled,
            download_func=func,
            options=option_list,
            result_keys=result_keys or []
        )

        return func

    return decorator


def _discover_datasets() -> None:
    """
    Import all service modules to trigger registration.

    This function scans the services directory and imports all Python
    modules (excluding private modules starting with '_') to ensure
    their @register_dataset decorators execute.
    """
    global _DISCOVERED
    if _DISCOVERED:
        return

    services_dir = os.path.dirname(__file__)

    for filename in os.listdir(services_dir):
        if filename.endswith('.py') and not filename.startswith('_'):
            module_name = filename[:-3]
            try:
                importlib.import_module(
                    f'.{module_name}',
                    package='due_diligence_agent.services'
                )
            except ImportError as e:
                # Log but don't fail - allows graceful degradation
                print(f"Warning: Could not import service module {module_name}: {e}")

    _DISCOVERED = True


def get_all_datasets() -> Dict[str, DatasetInfo]:
    """
    Get all registered datasets.

    Returns:
        Dict mapping dataset ID to DatasetInfo.
    """
    _discover_datasets()
    return _DATASET_REGISTRY.copy()


def get_dataset(id: str) -> Optional[DatasetInfo]:
    """
    Get a specific dataset by ID.

    Args:
        id: The dataset identifier.

    Returns:
        DatasetInfo if found, None otherwise.
    """
    _discover_datasets()
    return _DATASET_REGISTRY.get(id)


def get_dataset_ids() -> List[str]:
    """
    Get list of all registered dataset IDs.

    Returns:
        List of dataset IDs.
    """
    _discover_datasets()
    return list(_DATASET_REGISTRY.keys())


def get_capabilities_datasets() -> List[Dict[str, Any]]:
    """
    Get dataset information formatted for capabilities JSON.

    Returns:
        List of dataset capability dicts for JSON serialization.
    """
    _discover_datasets()
    result = []
    for ds in _DATASET_REGISTRY.values():
        result.append({
            "id": ds.id,
            "name": ds.name,
            "description": ds.description,
            "default_enabled": ds.default_enabled,
            "options": [
                {
                    "name": opt.name,
                    "type": opt.type,
                    "default": opt.default,
                    "description": opt.description
                }
                for opt in ds.options
            ]
        })
    return result
