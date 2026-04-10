"""
Exhibit registry with auto-discovery for due diligence visualizers.

This module provides a decorator-based registration system that allows
exhibit generators to register themselves with metadata for capabilities
reporting, dependency tracking, and dynamic orchestration.
"""

import importlib
import os
from dataclasses import dataclass, field
from typing import Any, Callable, Dict, List, Optional

from ..services._registry import get_dataset


@dataclass
class OptionInfo:
    """Metadata for a configurable option."""
    name: str
    type: str  # "bool", "str", "int", "float"
    default: Any
    description: str


@dataclass
class ExhibitInfo:
    """Metadata for a registered exhibit generator."""
    id: str
    name: str
    description: str
    default_enabled: bool
    generate_func: Callable
    requires_datasets: List[str] = field(default_factory=list)
    options: List[OptionInfo] = field(default_factory=list)
    result_key: str = ""


# Global registry storage
_EXHIBIT_REGISTRY: Dict[str, ExhibitInfo] = {}
_DISCOVERED = False


def register_exhibit(
    id: str,
    name: str,
    description: str,
    default_enabled: bool = True,
    requires_datasets: Optional[List[str]] = None,
    options: Optional[List[Dict[str, Any]]] = None,
    result_key: Optional[str] = None
) -> Callable:
    """
    Decorator to register an exhibit generator function.

    Args:
        id: Unique identifier for the exhibit (e.g., "contour_exhibit").
        name: Human-readable name (e.g., "Contour Map").
        description: Description for UI tooltips.
        default_enabled: Whether enabled by default in UI.
        requires_datasets: List of dataset IDs this exhibit depends on.
        options: List of option dicts with keys: name, type, default, description.
        result_key: Key this exhibit adds to the results dict.

    Returns:
        Decorator function.

    Example:
        @register_exhibit(
            id="contour_exhibit",
            name="Contour Map",
            description="Topographic contour lines from DEM data",
            default_enabled=True,
            requires_datasets=["dem"],
            options=[
                {"name": "minor_interval", "type": "int", "default": None,
                 "description": "Minor contour interval in feet"}
            ],
            result_key="contour_exhibit"
        )
        def generate_contour_exhibit(aoi_path, dem_path, output_path, **options):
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
                    description=opt.get("description", "")
                ))

        # Register the exhibit
        _EXHIBIT_REGISTRY[id] = ExhibitInfo(
            id=id,
            name=name,
            description=description,
            default_enabled=default_enabled,
            generate_func=func,
            requires_datasets=requires_datasets or [],
            options=option_list,
            result_key=result_key or id
        )

        return func

    return decorator


def _discover_exhibits() -> None:
    """
    Import all visualizer modules to trigger registration.

    This function scans the visualizers directory and imports all Python
    modules (excluding private modules starting with '_') to ensure
    their @register_exhibit decorators execute.
    """
    global _DISCOVERED
    if _DISCOVERED:
        return

    visualizers_dir = os.path.dirname(__file__)

    for filename in os.listdir(visualizers_dir):
        if filename.endswith('.py') and not filename.startswith('_'):
            module_name = filename[:-3]
            try:
                importlib.import_module(
                    f'.{module_name}',
                    package='due_diligence_agent.visualizers'
                )
            except ImportError as e:
                # Log but don't fail - allows graceful degradation
                print(f"Warning: Could not import visualizer module {module_name}: {e}")

    _DISCOVERED = True


def get_all_exhibits() -> Dict[str, ExhibitInfo]:
    """
    Get all registered exhibits.

    Returns:
        Dict mapping exhibit ID to ExhibitInfo.
    """
    _discover_exhibits()
    return _EXHIBIT_REGISTRY.copy()


def get_exhibit(id: str) -> Optional[ExhibitInfo]:
    """
    Get a specific exhibit by ID.

    Args:
        id: The exhibit identifier.

    Returns:
        ExhibitInfo if found, None otherwise.
    """
    _discover_exhibits()
    return _EXHIBIT_REGISTRY.get(id)


def get_exhibit_ids() -> List[str]:
    """
    Get list of all registered exhibit IDs.

    Returns:
        List of exhibit IDs.
    """
    _discover_exhibits()
    return list(_EXHIBIT_REGISTRY.keys())


def check_exhibit_dependencies(
    exhibit_id: str,
    available_results: Dict[str, Any],
    enabled_datasets: List[str]
) -> bool:
    """
    Check if an exhibit's dataset dependencies are satisfied.

    Args:
        exhibit_id: The exhibit to check.
        available_results: Dict of results from completed datasets.
        enabled_datasets: List of dataset IDs that were enabled.

    Returns:
        True if all dependencies are satisfied, False otherwise.
    """
    exhibit = get_exhibit(exhibit_id)
    if exhibit is None:
        return False

    for required_ds in exhibit.requires_datasets:
        # Check if the required dataset was enabled
        if required_ds not in enabled_datasets:
            return False

        # Check common result key patterns for the dataset
        # This handles cases where dataset succeeded but produced no data
        dataset_info = get_dataset(required_ds)
        possible_keys = [
            f"{required_ds}_data",
            f"{required_ds}_files",
            required_ds
        ]
        if dataset_info:
            possible_keys.extend(dataset_info.result_keys)
        has_data = any(
            key in available_results and available_results[key]
            for key in possible_keys
        )
        if not has_data:
            return False

    return True


def get_capabilities_exhibits() -> List[Dict[str, Any]]:
    """
    Get exhibit information formatted for capabilities JSON.

    Returns:
        List of exhibit capability dicts for JSON serialization.
    """
    _discover_exhibits()
    result = []
    for ex in _EXHIBIT_REGISTRY.values():
        result.append({
            "id": ex.id,
            "name": ex.name,
            "description": ex.description,
            "default_enabled": ex.default_enabled,
            "requires_datasets": ex.requires_datasets,
            "options": [
                {
                    "name": opt.name,
                    "type": opt.type,
                    "default": opt.default,
                    "description": opt.description
                }
                for opt in ex.options
            ]
        })
    return result
