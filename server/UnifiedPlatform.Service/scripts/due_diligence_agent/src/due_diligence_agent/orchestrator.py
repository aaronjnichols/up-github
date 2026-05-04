"""
Due Diligence Pipeline Orchestrator.

Coordinates data acquisition, analysis, and exhibit generation for
real estate due diligence reports.
"""

# Load .env file if python-dotenv is installed
try:
    from dotenv import load_dotenv
    load_dotenv()
except ImportError:
    pass  # python-dotenv not installed, skip .env loading

import argparse
import json
import os
import sys
from typing import Any, Dict, List, Optional

from .services._registry import get_all_datasets, get_capabilities_datasets
from .services.fema import download_fema_data, download_firm_pdfs
from .services.nwi import download_nwi_data
from .services.plss import get_plss_from_file, export_plss_shapefile
from .services.noaa_atlas14 import download_noaa_atlas14
from .services.roads import download_roads_data
from .services.ssurgo import download_ssurgo_data
from .services.usgs_dem import download_usgs_dem
from .services.endangered_species import download_endangered_species_data
from .visualizers._registry import get_all_exhibits, get_capabilities_exhibits
from .visualizers.map_generator import generate_vicinity_map as _generate_vicinity_map
from .visualizers.roadway_exhibit import generate_location_map as _generate_location_map
from .visualizers.soils_exhibit import generate_soils_exhibit as _generate_soils_exhibit
from .visualizers.wetlands_exhibit import generate_wetlands_exhibit as _generate_wetlands_exhibit
from .visualizers.fema_exhibit import generate_fema_exhibit as _generate_fema_exhibit
from .visualizers.fema_flood_zones_exhibit import generate_fema_flood_zones_exhibit as _generate_fema_flood_zones_exhibit
from .visualizers.contour_exhibit import generate_contour_exhibit as _generate_contour_exhibit
from .visualizers.endangered_species_exhibit import generate_endangered_species_exhibit as _generate_endangered_species_exhibit
from .utils.geo import (
    normalize_aoi_path,
    _get_location_from_point,
    _extract_aoi_zip,
)
from .utils.results_formatter import format_results_for_report
from .utils.output import init_output, get_output, StepStatus
from .utils.manifest import ManifestWriter
from .utils.config import (
    parse_config_file,
    ParsedConfig,
    get_default_metadata,
    merge_metadata,
    get_default_report_options,
)
from .analyzers.wetlands_analyzer import analyze_wetlands
from .analyzers.endangered_species_analyzer import analyze_critical_habitat
from .analyzers.usgs_dem_analyzer import analyze_usgs_dem


# Exit codes
EXIT_SUCCESS = 0
EXIT_PARTIAL_FAILURE = 1
EXIT_TOTAL_FAILURE = 2


_DATASET_ALIASES = {
    "USFWS_CRITICAL_HABITAT": "USFWS_CRITICAL_HABITATS",
}


_DATASET_FLAGS = {
    "BLM_PLSS_SECTIONS": "include_plss",
    "FEMA_NFHL": "include_fema",
    "NOAA_ATLAS14": "include_noaa",
    "USGS_TOPO": "include_dem",
    "NWI": "include_nwi",
    "TIGER_ROADS": "include_roads",
    "SSURGO_SOILS": "include_ssurgo",
    "USFWS_CRITICAL_HABITATS": "include_endangered_species",
}


_EXHIBIT_FLAGS = {
    "LOCATION_MAP": "generate_location_map",
    "SOILS_MAP": "generate_soils_exhibit",
    "WETLANDS_MAP": "generate_wetlands_exhibit",
    "FEMA_NFHL_MAP": "generate_fema_exhibit",
    "FEMA_NFHL_SUMMARY_MAP": "generate_fema_flood_zones_exhibit",
    "TOPO_MAP": "generate_contour_exhibit",
    "CRITICAL_HABITAT_MAP": "generate_endangered_species_exhibit",
}


def get_capabilities() -> Dict[str, Any]:
    """
    Generate capabilities JSON for C# integration.

    Returns:
        Dict with datasets, exhibits, and top-level config field information.
    """
    return {
        "version": "1.0",
        "datasets": get_capabilities_datasets(),
        "exhibits": get_capabilities_exhibits(),
        "metadata": {
            "ProjectName": {"type": "str", "default": "DUE DILIGENCE REPORT"},
            "ProjectNumber": {"type": "str", "default": "TBD"},
            "CompanyName": {"type": "str", "default": "ATWELL"},
            "DrawnBy": {"type": "str", "default": "AI"},
            "LogoUrl": {"type": "str", "default": None},
            "MapScale": {"type": "int", "default": 0, "description": "Scale in feet per inch (0=auto)"},
            "IncludeReport": {"type": "bool", "default": False, "description": "Generate LLM report"}
        }
    }


def _canonical_dataset_id(dataset_id: str) -> str:
    """Return the canonical registry ID for a dataset code."""
    return _DATASET_ALIASES.get(dataset_id, dataset_id)


def _coerce_registry_option(value: Any, option: Any) -> Any:
    """Coerce a registry option value according to its declared type."""
    if value is None:
        return None

    if option.type == "bool":
        if isinstance(value, str) and value.strip().lower() not in {
            "true", "1", "yes", "y", "on", "false", "0", "no", "n", "off", ""
        }:
            raise ValueError(f"Option '{option.name}' must be a boolean")
        coerced = _coerce_bool(value, default=bool(option.default))
    elif option.type == "int":
        if isinstance(value, bool):
            raise ValueError(f"Option '{option.name}' must be an integer")
        try:
            coerced = int(value)
        except (TypeError, ValueError) as exc:
            raise ValueError(f"Option '{option.name}' must be an integer") from exc
    elif option.type == "float":
        if isinstance(value, bool):
            raise ValueError(f"Option '{option.name}' must be a number")
        try:
            coerced = float(value)
        except (TypeError, ValueError) as exc:
            raise ValueError(f"Option '{option.name}' must be a number") from exc
    elif option.type == "list":
        if isinstance(value, str):
            coerced = [part.strip() for part in value.split(",") if part.strip()]
        elif isinstance(value, (list, tuple)):
            coerced = list(value)
        else:
            raise ValueError(f"Option '{option.name}' must be a list or comma-separated string")
        if not coerced and option.default is None:
            coerced = None
    elif option.type == "str":
        coerced = str(value)
    else:
        coerced = value

    choices = getattr(option, "choices", None)
    if choices and coerced is not None:
        values = coerced if isinstance(coerced, list) else [coerced]
        invalid = [item for item in values if item not in choices]
        if invalid:
            raise ValueError(
                f"Option '{option.name}' has invalid value(s): {', '.join(map(str, invalid))}"
            )

    return coerced


def _normalize_registry_options(
    registry_items: Dict[str, Any],
    provided_options: Optional[Dict[str, Dict[str, Any]]],
    item_type: str,
) -> Dict[str, Dict[str, Any]]:
    """Merge user-provided options with registry defaults and validate names/types."""
    normalized: Dict[str, Dict[str, Any]] = {}
    provided_options = provided_options or {}

    for item_id, item_info in registry_items.items():
        option_defs = {option.name: option for option in item_info.options}
        item_options = {
            option.name: option.default
            for option in item_info.options
        }
        raw_options = provided_options.get(item_id, {})

        for option_name, raw_value in raw_options.items():
            if option_name not in option_defs:
                raise ValueError(
                    f"Unknown {item_type} option '{item_id}.{option_name}'"
                )
            item_options[option_name] = _coerce_registry_option(
                raw_value,
                option_defs[option_name],
            )

        normalized[item_id] = item_options

    unknown_ids = sorted(set(provided_options) - set(registry_items))
    if unknown_ids:
        raise ValueError(
            f"Unknown {item_type} code(s): {', '.join(unknown_ids)}"
        )

    return normalized


def _parse_registry_option_assignments(
    assignments: Optional[List[str]],
    registry_items: Dict[str, Any],
    item_type: str,
    aliases: Optional[Dict[str, str]] = None,
) -> Dict[str, Dict[str, Any]]:
    """
    Parse repeatable DATASET.OPTION=VALUE style CLI assignments.

    The returned values are validated against registry metadata by
    _normalize_registry_options before the pipeline runs.
    """
    parsed: Dict[str, Dict[str, Any]] = {}
    aliases = aliases or {}

    for assignment in assignments or []:
        if "=" not in assignment or "." not in assignment.split("=", 1)[0]:
            raise ValueError(
                f"{item_type} option must use CODE.OPTION=VALUE format"
            )

        key, value = assignment.split("=", 1)
        item_id, option_name = key.split(".", 1)
        item_id = aliases.get(item_id, item_id)

        if item_id not in registry_items:
            raise ValueError(f"Unknown {item_type} code '{item_id}'")

        parsed.setdefault(item_id, {})[option_name] = value

    return parsed


def _canonicalize_config_options(
    items: Dict[str, Any],
    aliases: Optional[Dict[str, str]] = None,
) -> Dict[str, Dict[str, Any]]:
    """Return a canonical item-code to options mapping from ParsedConfig items."""
    result: Dict[str, Dict[str, Any]] = {}
    aliases = aliases or {}

    for item_id, (_, options) in items.items():
        canonical_id = aliases.get(item_id, item_id)
        result[canonical_id] = options

    return result


def _get_config_enabled(
    items: Dict[str, Any],
    item_id: str,
    default: bool = False,
) -> bool:
    """Get whether a canonical or aliased config item is enabled."""
    for raw_item_id, (enabled, _) in items.items():
        if _canonical_dataset_id(raw_item_id) == item_id:
            return enabled
    return default


def _build_pipeline_kwargs_from_config(
    config: ParsedConfig,
    json_mode: bool = False,
) -> Dict[str, Any]:
    """Build run_pipeline keyword arguments from registry-backed config data."""
    dataset_registry = get_all_datasets()
    exhibit_registry = get_all_exhibits()
    raw_dataset_options = _canonicalize_config_options(config.datasets, _DATASET_ALIASES)
    raw_exhibit_options = _canonicalize_config_options(config.exhibits)
    dataset_options = _normalize_registry_options(
        dataset_registry,
        raw_dataset_options,
        "dataset",
    )
    exhibit_options = _normalize_registry_options(
        exhibit_registry,
        raw_exhibit_options,
        "exhibit",
    )

    default_report_config = get_default_report_options()
    report_config = config.global_options.get("report", default_report_config)
    metadata = merge_metadata(config.metadata)
    if config.metadata.get("LogoUrl"):
        metadata["LogoUrl"] = config.metadata["LogoUrl"]

    kwargs: Dict[str, Any] = {
        "aoi_path": config.aoi_path,
        "output_dir": config.output_dir,
        "generate_vicinity_map": True,
        "roads_output_format": "shp",
        "endangered_species_include_proposed": True,
        "generate_report": report_config.get("enabled", default_report_config["enabled"]),
        "report_provider": report_config.get("provider", default_report_config["provider"]),
        "report_model": report_config.get("model", default_report_config["model"]),
        "report_formats": report_config.get("formats", default_report_config["formats"]),
        "report_max_tokens": report_config.get(
            "max_tokens",
            default_report_config["max_tokens"],
        ),
        "metadata": metadata,
        "target_scale": config.global_options.get("scale"),
        "json_mode": json_mode,
        "dataset_options": raw_dataset_options,
        "exhibit_options": raw_exhibit_options,
        "fema_layers": dataset_options["FEMA_NFHL"].get("FEMA_LAYERS"),
        "include_firm_pdfs": dataset_options["FEMA_NFHL"].get("FEMA_FIRM", True),
        "include_laz": dataset_options["USGS_TOPO"].get("INCLUDE_LAZ", False),
        "dem_clip_to_aoi": dataset_options["USGS_TOPO"].get("CLIP_TO_AOI", True),
        "dem_reproject_mixed_crs": dataset_options["USGS_TOPO"].get("REPROJECT_MIXED_CRS", True),
        "roads_buffer_ft": dataset_options["TIGER_ROADS"].get("BUFFER", 5280),
        "contour_minor_interval": exhibit_options["TOPO_MAP"].get("MINOR_CONTOUR"),
        "contour_major_interval": exhibit_options["TOPO_MAP"].get("MAJOR_CONTOUR"),
    }

    for dataset_id, param_name in _DATASET_FLAGS.items():
        kwargs[param_name] = _get_config_enabled(config.datasets, dataset_id)

    for exhibit_id, param_name in _EXHIBIT_FLAGS.items():
        kwargs[param_name] = config.exhibits.get(exhibit_id, (False, {}))[0]

    return kwargs


def _normalize_fema_layers(layers: Any) -> Optional[List[str]]:
    """
    Normalize FEMA layer selection into a list or None.

    Accepts None, list/tuple, or a comma-separated string. Empty/invalid values
    are treated as None to allow default FEMA layers.
    """
    if layers is None:
        return None

    if isinstance(layers, str):
        parts = [part.strip() for part in layers.split(",") if part.strip()]
        return parts or None

    if isinstance(layers, (list, tuple)):
        cleaned = []
        for item in layers:
            if item is None:
                continue
            if isinstance(item, str):
                item = item.strip()
                if item:
                    cleaned.append(item)
        if not cleaned:
            return None
        # De-duplicate while preserving order
        seen = set()
        deduped = []
        for item in cleaned:
            if item not in seen:
                seen.add(item)
                deduped.append(item)
        return deduped

    return None


def _coerce_bool(value: Any, default: bool = False) -> bool:
    """
    Coerce portal/config values into a real boolean.

    Handles native bools plus common string and numeric representations.
    """
    if value is None:
        return default

    if isinstance(value, bool):
        return value

    if isinstance(value, str):
        normalized = value.strip().lower()
        if normalized in {"true", "1", "yes", "y", "on"}:
            return True
        if normalized in {"false", "0", "no", "n", "off", ""}:
            return False
        return default

    if isinstance(value, (int, float)):
        return bool(value)

    return bool(value)


def _get_config_item(
    items: Dict[str, Any],
    *codes: str,
    default: Optional[Any] = None,
) -> Any:
    """
    Return the first matching config item for the provided codes.

    This allows the portal and Python agent to tolerate minor code drift
    between singular/plural identifiers.
    """
    for code in codes:
        if code in items:
            return items[code]
    return default


def _get_format_from_path(path: Optional[str], default: str = "shp") -> str:
    """Infer a manifest format from a dataset path."""
    if not path:
        return default

    ext = os.path.splitext(path)[1].lstrip(".").lower()
    return ext or default


def run_pipeline(
    aoi_path: str,
    output_dir: str,
    # Data download toggles
    include_plss: bool = True,
    include_fema: bool = True,
    fema_layers: Optional[List[str]] = None,
    include_firm_pdfs: bool = True,
    include_noaa: bool = True,
    include_dem: bool = True,
    include_laz: bool = False,
    include_nwi: bool = True,
    include_roads: bool = True,
    roads_buffer_ft: int = 5280,
    roads_output_format: str = "gpkg",
    include_ssurgo: bool = True,
    include_endangered_species: bool = False,
    endangered_species_include_proposed: bool = False,
    # Exhibit toggles
    generate_vicinity_map: bool = True,
    generate_location_map: bool = True,
    generate_soils_exhibit: bool = True,
    generate_wetlands_exhibit: bool = True,
    generate_fema_exhibit: bool = True,
    generate_fema_flood_zones_exhibit: bool = True,
    generate_contour_exhibit: bool = True,
    generate_endangered_species_exhibit: bool = False,
    # Report generation options
    generate_report: bool = False,
    report_provider: str = "openai",
    report_model: Optional[str] = None,
    report_formats: Optional[list] = None,
    report_max_tokens: int = 48000,
    # Metadata
    metadata: Optional[Dict[str, str]] = None,
    # Global exhibit options
    target_scale: Optional[int] = None,
    dem_clip_to_aoi: bool = True,
    dem_reproject_mixed_crs: bool = True,
    contour_minor_interval: Optional[int] = None,
    contour_major_interval: Optional[int] = None,
    # New options
    json_mode: bool = False,
    write_manifest: bool = True,
    dataset_options: Optional[Dict[str, Dict[str, Any]]] = None,
    exhibit_options: Optional[Dict[str, Dict[str, Any]]] = None,
) -> Dict[str, Any]:
    """
    Run the full due diligence pipeline for a given AOI.

    Args:
        aoi_path: Path to the input AOI file (zipped Shapefile, GeoJSON, or KML).
        output_dir: Directory to save downloaded data and reports.
        include_plss: Whether to download PLSS data.
        include_fema: Whether to download FEMA flood data.
        include_firm_pdfs: Whether to download FEMA FIRM panel PDFs.
        include_noaa: Whether to download NOAA Atlas 14 data.
        include_dem: Whether to download USGS DEM data.
        include_laz: Whether to download LAZ point cloud files with DEM data.
        include_nwi: Whether to download NWI wetlands data.
        include_roads: Whether to download TIGER roadway centerlines.
        roads_buffer_ft: Buffer distance in feet around the AOI for roads queries.
        roads_output_format: Output format for roads data ('shp' or 'gpkg').
        include_ssurgo: Whether to download SSURGO soils data.
        include_endangered_species: Whether to download USFWS Critical Habitat data.
        endangered_species_include_proposed: Whether to include proposed critical habitat.
        generate_vicinity_map: Whether to generate the vicinity map exhibit.
        generate_location_map: Whether to generate the roadway location map exhibit.
        generate_soils_exhibit: Whether to generate the soils exhibit.
        generate_wetlands_exhibit: Whether to generate the wetlands exhibit.
        generate_fema_exhibit: Whether to generate the FEMA flood map exhibit.
        generate_fema_flood_zones_exhibit: Whether to generate the FEMA flood zones exhibit.
        generate_contour_exhibit: Whether to generate the topographic map exhibit.
        generate_endangered_species_exhibit: Whether to generate the critical habitat exhibit.
        generate_report: Whether to generate narrative report using LLM.
        report_provider: LLM provider (openai, anthropic, google, ollama).
        report_model: Specific model name or None for provider default.
        report_formats: Output formats (["markdown", "docx", "pdf"]). Defaults to all.
        metadata: Optional dictionary with project metadata for exhibits.
        target_scale: Optional scale in feet per inch for all exhibits (e.g., 100 for 1"=100').
        json_mode: If True, output structured JSON progress messages.
        write_manifest: If True, write manifest.json at end.

    Returns:
        Dict containing the aggregated analysis results.
    """
    # Initialize output manager
    output = init_output(json_mode)

    raw_dataset_options = dataset_options or {}
    raw_exhibit_options = exhibit_options or {}
    dataset_options = _normalize_registry_options(
        get_all_datasets(),
        raw_dataset_options,
        "dataset",
    )
    exhibit_options = _normalize_registry_options(
        get_all_exhibits(),
        raw_exhibit_options,
        "exhibit",
    )

    fema_option_values = dataset_options.get("FEMA_NFHL", {})
    dem_option_values = dataset_options.get("USGS_TOPO", {})
    roads_option_values = dataset_options.get("TIGER_ROADS", {})
    endangered_species_option_values = dataset_options.get("USFWS_CRITICAL_HABITATS", {})
    topo_map_option_values = exhibit_options.get("TOPO_MAP", {})

    raw_fema_options = raw_dataset_options.get("FEMA_NFHL", {})
    raw_dem_options = raw_dataset_options.get("USGS_TOPO", {})
    raw_roads_options = raw_dataset_options.get("TIGER_ROADS", {})
    raw_topo_map_options = raw_exhibit_options.get("TOPO_MAP", {})

    if fema_layers is None and "FEMA_LAYERS" in raw_fema_options:
        fema_layers = fema_option_values.get("FEMA_LAYERS")
    if "FEMA_FIRM" in raw_fema_options:
        include_firm_pdfs = _coerce_bool(
            fema_option_values.get("FEMA_FIRM"),
            include_firm_pdfs,
        )
    if "INCLUDE_LAZ" in raw_dem_options:
        include_laz = _coerce_bool(
            dem_option_values.get("INCLUDE_LAZ"),
            include_laz,
        )
    if "CLIP_TO_AOI" in raw_dem_options:
        dem_clip_to_aoi = _coerce_bool(
            dem_option_values.get("CLIP_TO_AOI"),
            dem_clip_to_aoi,
        )
    if "REPROJECT_MIXED_CRS" in raw_dem_options:
        dem_reproject_mixed_crs = _coerce_bool(
            dem_option_values.get("REPROJECT_MIXED_CRS"),
            dem_reproject_mixed_crs,
        )
    if "BUFFER" in raw_roads_options:
        roads_buffer_ft = roads_option_values.get("BUFFER") or roads_buffer_ft
    if "MINOR_CONTOUR" in raw_topo_map_options:
        contour_minor_interval = topo_map_option_values.get("MINOR_CONTOUR")
    if "MAJOR_CONTOUR" in raw_topo_map_options:
        contour_index_interval = topo_map_option_values.get("MAJOR_CONTOUR")

    # Normalize FEMA layers (None or list of names)
    fema_layers = _normalize_fema_layers(fema_layers)

    # Set default metadata if not provided
    if metadata is None:
        metadata = {}
    metadata = merge_metadata(metadata)

    # Create output directory
    os.makedirs(output_dir, exist_ok=True)
    logs_dir = os.path.join(output_dir, "logs")
    os.makedirs(logs_dir, exist_ok=True)

    # Initialize manifest writer
    manifest = ManifestWriter(output_dir, aoi_path) if write_manifest else None

    results = {}
    errors = []

    # Calculate total steps for progress
    total_steps = sum([
        include_plss, include_fema, include_noaa, include_dem, include_nwi, include_roads, include_ssurgo,
        include_endangered_species,
        generate_vicinity_map, generate_location_map, generate_soils_exhibit, generate_wetlands_exhibit,
        generate_fema_exhibit, generate_fema_flood_zones_exhibit, generate_contour_exhibit,
        generate_endangered_species_exhibit,
        1  # For reporting step
    ])
    output.set_total_steps(total_steps)

    # Load and validate AOI early for use throughout pipeline
    try:
        input_was_kml = aoi_path.lower().endswith(".kml")
        # Extract ZIP if necessary
        if aoi_path.lower().endswith(".zip"):
            output.info(f"Extracting AOI ZIP archive: {os.path.basename(aoi_path)}")
            aoi_path = _extract_aoi_zip(aoi_path, os.path.join(output_dir, "aoi"))

        aoi_path, aoi_gdf, was_polygonized = normalize_aoi_path(
            aoi_path,
            os.path.join(output_dir, "aoi"),
        )
        if input_was_kml:
            output.info(
                f"Converted KML AOI to normalized polygon shapefile: {os.path.basename(aoi_path)}"
            )
        elif was_polygonized:
            output.info(
                f"Converted AOI polyline input to polygon shapefile: {os.path.basename(aoi_path)}"
            )
    except Exception as e:
        output.error(f"Invalid AOI: {e}", step="validation")
        if manifest:
            manifest.add_error("validation", str(e))
            manifest.write()
        return results

    # Get location info (city/county/state) from AOI centroid
    location_info = None
    try:
        centroid = aoi_gdf.geometry.union_all().centroid
        location_info = _get_location_from_point(centroid)
        if location_info:
            results["location"] = location_info
        else:
            output.warning("Could not determine location from Census services.")
    except Exception as e:
        output.warning(f"Could not determine location: {e}")

    if manifest:
        location_path = os.path.join(logs_dir, "analysis_results.json")
        if location_info:
            manifest.add_entry(
                "analysis",
                "location",
                location_path,
                "json",
                True,
                metadata={"source": location_info.get("source")}
            )
        else:
            manifest.add_entry(
                "analysis",
                "location",
                location_path,
                "json",
                False,
                error="Location lookup failed"
            )
            manifest.add_error("location", "Location lookup failed")
            errors.append("location")

    aoi_file_name = os.path.basename(aoi_path)
    output.progress("start", StepStatus.STARTED, f"Starting analysis for {aoi_file_name}...")

    # 1. Data Acquisition
    # -------------------
    output.section("Fetching Data")

    # PLSS
    if include_plss:
        output.progress("plss", StepStatus.STARTED, "Fetching PLSS data")
        try:
            plss_shp_path = os.path.join(output_dir, "plss", "plss_sections.shp")
            export_plss_shapefile(aoi_path, plss_shp_path)
            results["plss_files"] = plss_shp_path
            results["plss_data"] = get_plss_from_file(aoi_path)
            output.progress("plss", StepStatus.COMPLETED, "PLSS data downloaded")
            if manifest:
                manifest.add_dataset_entry("plss", plss_shp_path, "shp")
        except Exception as e:
            output.error(str(e), step="plss")
            errors.append("plss")
            if manifest:
                manifest.add_error("plss", str(e))
            output.progress("plss", StepStatus.FAILED, "PLSS download failed")

    # FEMA
    if include_fema:
        output.progress("fema", StepStatus.STARTED, "Fetching FEMA NFHL data")
        try:
            fema_out_dir = os.path.join(output_dir, "fema")
            fema_files = download_fema_data(aoi_path, fema_out_dir, layers=fema_layers)
            results["fema_files"] = fema_files
            output.progress("fema", StepStatus.COMPLETED, "FEMA data downloaded")
            if manifest and fema_files:
                for layer_name, layer_path in fema_files.items():
                    manifest.add_dataset_entry("fema", layer_path, "shp",
                                               metadata={"layer": layer_name})
            # Sanity check for required FEMA layers
            missing_layers = []
            if "Flood Hazard Zones" not in fema_files:
                missing_layers.append("Flood Hazard Zones")
            if missing_layers:
                missing_msg = (
                    "Missing FEMA layer(s): "
                    + ", ".join(missing_layers)
                    + ". Flood analysis and flood zone summary exhibit will be skipped."
                )
                output.warning(missing_msg, step="fema")
                errors.append("fema_layers")
                if manifest:
                    manifest.add_error("fema_layers", missing_msg)

        except Exception as e:
            output.error(str(e), step="fema")
            errors.append("fema")
            if manifest:
                manifest.add_error("fema", str(e))
            output.progress("fema", StepStatus.FAILED, "FEMA download failed")

        # FEMA FIRM PDFs (nested under FEMA)
        if include_firm_pdfs and "fema_files" in results and results["fema_files"]:
            try:
                fema_out_dir = os.path.join(output_dir, "fema")
                firm_pdfs = download_firm_pdfs(
                    aoi_path=aoi_path,
                    output_dir=fema_out_dir,
                    firm_panels_path=results["fema_files"].get("FIRM Panels")
                )
                results["firm_pdfs"] = firm_pdfs
                if firm_pdfs.get("pdf_paths"):
                    output.info(f"Downloaded {len(firm_pdfs['pdf_paths'])} FIRM PDF(s)")
                if firm_pdfs.get("failed_downloads"):
                    output.warning(f"Failed to download {len(firm_pdfs['failed_downloads'])} panel(s)")
            except Exception as e:
                output.warning(f"FIRM PDFs: {e}", step="fema")

    # NOAA Atlas 14
    if include_noaa:
        output.progress("noaa", StepStatus.STARTED, "Fetching NOAA Atlas 14 data")
        try:
            noaa_out_dir = os.path.join(output_dir, "noaa")
            noaa_data = download_noaa_atlas14(aoi_path, noaa_out_dir)
            results["noaa_data"] = noaa_data
            output.progress("noaa", StepStatus.COMPLETED, "NOAA data downloaded")
            if manifest and noaa_data.get("excel_path"):
                manifest.add_dataset_entry("noaa", noaa_data["excel_path"], "xlsx")
        except Exception as e:
            output.error(str(e), step="noaa")
            errors.append("noaa")
            if manifest:
                manifest.add_error("noaa", str(e))
            output.progress("noaa", StepStatus.FAILED, "NOAA download failed")

    # USGS DEM
    if include_dem:
        output.progress("dem", StepStatus.STARTED, "Fetching USGS DEM data")
        try:
            dem_out_dir = os.path.join(output_dir, "dem")
            dem_data = download_usgs_dem(
                aoi_path,
                dem_out_dir,
                clip_to_aoi=dem_clip_to_aoi,
                include_laz=include_laz,
                reproject_mixed_crs=dem_reproject_mixed_crs,
            )
            results["dem_data"] = dem_data
            if include_laz and dem_data.get("laz_tiles"):
                output.info(f"Downloaded {len(dem_data['laz_tiles'])} LAZ files")
            output.progress("dem", StepStatus.COMPLETED, "DEM data downloaded")
            if manifest and dem_data.get("mosaic", {}).get("output_path"):
                manifest.add_dataset_entry("dem", dem_data["mosaic"]["output_path"], "tif")
            dem_analysis = analyze_usgs_dem(dem_data)
            if dem_analysis:
                results["dem_analysis"] = dem_analysis
                if manifest:
                    manifest.add_entry("analysis", "dem_analysis", "", "json", True)
        except Exception as e:
            output.error(str(e), step="dem")
            errors.append("dem")
            if manifest:
                manifest.add_error("dem", str(e))
            output.progress("dem", StepStatus.FAILED, "DEM download failed")

    # NWI Wetlands
    if include_nwi:
        output.progress("nwi", StepStatus.STARTED, "Fetching NWI wetlands data")
        try:
            nwi_out_dir = os.path.join(output_dir, "nwi")
            nwi_data = download_nwi_data(aoi_path, nwi_out_dir)
            results["nwi_data"] = nwi_data
            if nwi_data["feature_count"] > 0:
                output.info(f"Found {nwi_data['feature_count']} wetland features")
                output.info(f"Total wetland area: {nwi_data['total_acres']:.1f} acres")
                try:
                    wetlands_analysis = analyze_wetlands(nwi_data["wetlands_path"], aoi_gdf)
                    results["wetlands_analysis"] = wetlands_analysis
                    if manifest:
                        manifest.add_entry("analysis", "wetlands_analysis", "", "json", True,
                                           metadata={"feature_count": nwi_data["feature_count"]})
                except Exception as e:
                    output.warning(f"Wetlands analysis: {e}")
                    if manifest:
                        manifest.add_entry("analysis", "wetlands_analysis", "", "json", False, error=str(e))
            else:
                output.info("No wetlands found within AOI")
                if manifest:
                    manifest.add_entry("analysis", "wetlands_analysis", "", "json", True,
                                       metadata={"no_data": True, "message": "No wetlands found within AOI"})
            output.progress("nwi", StepStatus.COMPLETED, "NWI data downloaded")
            if manifest:
                if nwi_data.get("wetlands_path"):
                    nwi_format = os.path.splitext(nwi_data["wetlands_path"])[1].lstrip(".").lower() or "shp"
                    manifest.add_dataset_entry("nwi", nwi_data["wetlands_path"], nwi_format)
                else:
                    # Record success even when no data found
                    manifest.add_dataset_entry(
                        "nwi", "", "shp", success=True,
                        metadata={"no_data": True, "message": "No wetlands found within AOI"}
                    )
        except Exception as e:
            output.error(str(e), step="nwi")
            errors.append("nwi")
            if manifest:
                manifest.add_error("nwi", str(e))
            output.progress("nwi", StepStatus.FAILED, "NWI download failed")

    # TIGER Roads
    if include_roads:
        output.progress("roads", StepStatus.STARTED, "Fetching TIGER roadway data")
        try:
            roads_out_dir = os.path.join(output_dir, "roads")
            roads_data = download_roads_data(
                aoi_path=aoi_path,
                output_dir=roads_out_dir,
                buffer_ft=roads_buffer_ft,
                output_format=roads_output_format,
            )
            results["roads_data"] = roads_data
            output.progress("roads", StepStatus.COMPLETED, "Roadway data downloaded")
            if manifest and roads_data.get("roads_path"):
                fmt = "gpkg" if roads_output_format.lower() == "gpkg" else "shp"
                manifest.add_dataset_entry("roads", roads_data["roads_path"], fmt)
        except Exception as e:
            output.error(str(e), step="roads")
            errors.append("roads")
            if manifest:
                manifest.add_error("roads", str(e))
            output.progress("roads", StepStatus.FAILED, "Roadway download failed")

    # SSURGO Soils
    if include_ssurgo:
        output.progress("ssurgo", StepStatus.STARTED, "Fetching SSURGO soils data")
        try:
            ssurgo_out_dir = os.path.join(output_dir, "ssurgo")
            ssurgo_data = download_ssurgo_data(aoi_path, ssurgo_out_dir)
            results["ssurgo_data"] = ssurgo_data
            if ssurgo_data["feature_count"] > 0:
                output.info(f"Found {ssurgo_data['feature_count']} soil polygons")
                output.info(f"Total area: {ssurgo_data['total_acres']:.1f} acres")
                hsg = ssurgo_data.get("hsg_summary", {})
                for group in ["A", "B", "C", "D"]:
                    if group in hsg and hsg[group]["acres"] > 0:
                        output.info(f"HSG {group}: {hsg[group]['acres']:.1f} ac ({hsg[group]['pct']:.1f}%)", indent=2)
            else:
                output.info("No soils found within AOI")
            output.progress("ssurgo", StepStatus.COMPLETED, "SSURGO data downloaded")
            if manifest:
                if ssurgo_data.get("soils_path"):
                    manifest.add_dataset_entry("ssurgo", ssurgo_data["soils_path"], "shp")
                else:
                    manifest.add_dataset_entry(
                        "ssurgo", "", "shp", success=True,
                        metadata={"no_data": True, "message": "No soils found within AOI"}
                    )
        except Exception as e:
            output.error(str(e), step="ssurgo")
            errors.append("ssurgo")
            if manifest:
                manifest.add_error("ssurgo", str(e))
            output.progress("ssurgo", StepStatus.FAILED, "SSURGO download failed")

    # Endangered Species Critical Habitat
    if include_endangered_species:
        output.progress("endangered_species", StepStatus.STARTED, "Fetching Critical Habitat data")
        try:
            es_out_dir = os.path.join(output_dir, "endangered_species")
            es_data = download_endangered_species_data(
                aoi_path,
                es_out_dir,
                include_proposed=endangered_species_include_proposed,
                output_format="shp",
            )
            results["endangered_species_data"] = es_data
            if es_data["feature_count"] > 0:
                output.info(f"Found {es_data['feature_count']} critical habitat features")
                output.info(f"Species with critical habitat: {len(es_data['species_list'])}")
                output.info(f"Total acreage: {es_data['total_acres']:.1f} acres")
                try:
                    es_analysis = analyze_critical_habitat(es_data["habitat_path"], aoi_gdf)
                    results["endangered_species_analysis"] = es_analysis
                    if manifest:
                        manifest.add_entry("analysis", "endangered_species_analysis", "", "json", True,
                                           metadata={"species_count": len(es_data["species_list"])})
                except Exception as e:
                    output.warning(f"Critical habitat analysis: {e}")
                    if manifest:
                        manifest.add_entry("analysis", "endangered_species_analysis", "", "json", False,
                                           error=str(e))
            else:
                output.info("No critical habitat found within AOI")
                if manifest:
                    manifest.add_entry("analysis", "endangered_species_analysis", "", "json", True,
                                       metadata={"no_data": True, "message": "No critical habitat found within AOI"})
            output.progress("endangered_species", StepStatus.COMPLETED, "Critical habitat downloaded")
            if manifest:
                es_format = _get_format_from_path(es_data.get("habitat_path"), default="shp")
                if es_data.get("habitat_path"):
                    manifest.add_dataset_entry("endangered_species", es_data["habitat_path"], es_format)
                else:
                    # Record success even when no data found
                    manifest.add_dataset_entry(
                        "endangered_species", "", es_format, success=True,
                        metadata={"no_data": True, "message": "No critical habitat found within AOI"}
                    )
        except Exception as e:
            output.error(str(e), step="endangered_species")
            errors.append("endangered_species")
            if manifest:
                manifest.add_error("endangered_species", str(e))
            output.progress("endangered_species", StepStatus.FAILED, "Critical habitat download failed")

    # 2. Analysis
    # ------------
    output.section("Running Analysis")

    # FEMA Flood Analysis
    if "fema_files" in results and results["fema_files"]:
        output.progress("flood_analysis", StepStatus.STARTED, "Analyzing flood hazards")
        try:
            from .analyzers.flood_analyzer import analyze_flood_hazards
            flood_results = analyze_flood_hazards(aoi_path=aoi_path, fema_data_paths=results["fema_files"])
            results["flood_analysis"] = flood_results
            summary = flood_results.get("summary", {})
            output.info(f"AOI Area: {summary.get('aoi_area_acres', 0):.1f} acres")
            output.info(f"SFHA Coverage: {summary.get('sfha_pct', 0):.1f}%")
            if flood_results.get("constraints", {}).get("in_floodway"):
                output.warning("Site contains regulatory floodway")
            output.progress("flood_analysis", StepStatus.COMPLETED, "Flood analysis complete")
            if manifest:
                manifest.add_entry("analysis", "flood_analysis", "", "json", True,
                                   metadata={"sfha_pct": summary.get("sfha_pct", 0)})
        except Exception as e:
            output.error(str(e), step="flood_analysis")
            results["flood_analysis"] = {"error": str(e)}
            errors.append("flood_analysis")
            if manifest:
                manifest.add_entry("analysis", "flood_analysis", "", "json", False, error=str(e))
                manifest.add_error("flood_analysis", str(e))
            output.progress("flood_analysis", StepStatus.FAILED, "Flood analysis failed")

    # 3. Visualizations
    # -----------------
    output.section("Generating Exhibits")
    exhibits_dir = os.path.join(output_dir, "exhibits")
    os.makedirs(exhibits_dir, exist_ok=True)

    # Vicinity Map
    if generate_vicinity_map:
        output.progress("vicinity_map", StepStatus.STARTED, "Generating Vicinity Map")
        try:
            vic_map_path = os.path.join(exhibits_dir, "vicinity_map.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - VICINITY MAP",
            }
            _generate_vicinity_map(
                aoi_path,
                vic_map_path,
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale,
            )
            results["vicinity_map"] = vic_map_path
            output.progress("vicinity_map", StepStatus.COMPLETED, f"Saved to {vic_map_path}")
            if manifest:
                manifest.add_exhibit_entry("vicinity_map", vic_map_path)
        except Exception as e:
            output.error(str(e), step="vicinity_map")
            errors.append("vicinity_map")
            if manifest:
                manifest.add_error("vicinity_map", str(e))
            output.progress("vicinity_map", StepStatus.FAILED, "Vicinity map failed")

    # Location Map (Roadways)
    if generate_location_map and "roads_data" in results and results["roads_data"].get("roads_path"):
        output.progress("location_map", StepStatus.STARTED, "Generating Location Map")
        try:
            loc_map_path = os.path.join(exhibits_dir, "location_map.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - LOCATION MAP",
            }
            _generate_location_map(
                aoi_path=aoi_path,
                roads_path=results["roads_data"]["roads_path"],
                output_path=loc_map_path,
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale,
            )
            results["location_map"] = loc_map_path
            output.progress("location_map", StepStatus.COMPLETED, f"Saved to {loc_map_path}")
            if manifest:
                manifest.add_exhibit_entry("location_map", loc_map_path)
        except Exception as e:
            output.error(str(e), step="location_map")
            errors.append("location_map")
            if manifest:
                manifest.add_error("location_map", str(e))
            output.progress("location_map", StepStatus.FAILED, "Location map failed")

    # Soils Exhibit
    if generate_soils_exhibit and "ssurgo_data" in results and results["ssurgo_data"].get("soils_path"):
        output.progress("soils_exhibit", StepStatus.STARTED, "Generating Soils Exhibit")
        try:
            soils_exhibit_path = os.path.join(exhibits_dir, "soils_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - SOILS MAP"
            }
            _generate_soils_exhibit(
                aoi_path=aoi_path,
                soils_path=results["ssurgo_data"]["soils_path"],
                output_path=soils_exhibit_path,
                hsg_summary=results["ssurgo_data"].get("hsg_summary", {}),
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale
            )
            results["soils_exhibit"] = soils_exhibit_path
            output.progress("soils_exhibit", StepStatus.COMPLETED, f"Saved to {soils_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("soils_exhibit", soils_exhibit_path)
        except Exception as e:
            output.error(str(e), step="soils_exhibit")
            errors.append("soils_exhibit")
            if manifest:
                manifest.add_error("soils_exhibit", str(e))
            output.progress("soils_exhibit", StepStatus.FAILED, "Soils exhibit failed")

    # Wetlands Exhibit
    if generate_wetlands_exhibit and "nwi_data" in results and results["nwi_data"].get("wetlands_path"):
        output.progress("wetlands_exhibit", StepStatus.STARTED, "Generating Wetlands Exhibit")
        try:
            wetlands_exhibit_path = os.path.join(exhibits_dir, "wetlands_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - WETLANDS MAP"
            }
            _generate_wetlands_exhibit(
                aoi_path=aoi_path,
                wetlands_path=results["nwi_data"]["wetlands_path"],
                output_path=wetlands_exhibit_path,
                wetland_summary=results.get("wetlands_analysis"),
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale
            )
            results["wetlands_exhibit"] = wetlands_exhibit_path
            output.progress("wetlands_exhibit", StepStatus.COMPLETED, f"Saved to {wetlands_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("wetlands_exhibit", wetlands_exhibit_path)
        except Exception as e:
            output.error(str(e), step="wetlands_exhibit")
            errors.append("wetlands_exhibit")
            if manifest:
                manifest.add_error("wetlands_exhibit", str(e))
            output.progress("wetlands_exhibit", StepStatus.FAILED, "Wetlands exhibit failed")

    # FEMA Flood Exhibit
    if generate_fema_exhibit:
        output.progress("fema_exhibit", StepStatus.STARTED, "Generating FEMA Exhibit")
        try:
            fema_exhibit_path = os.path.join(exhibits_dir, "fema_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - FEMA NFHL MAP"
            }
            _generate_fema_exhibit(
                aoi_path=aoi_path,
                output_path=fema_exhibit_path,
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale
            )
            results["fema_exhibit"] = fema_exhibit_path
            output.progress("fema_exhibit", StepStatus.COMPLETED, f"Saved to {fema_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("fema_exhibit", fema_exhibit_path)
        except Exception as e:
            output.error(str(e), step="fema_exhibit")
            errors.append("fema_exhibit")
            if manifest:
                manifest.add_error("fema_exhibit", str(e))
            output.progress("fema_exhibit", StepStatus.FAILED, "FEMA exhibit failed")

    # FEMA Flood Zones Exhibit (requires FEMA flood zones data)
    if generate_fema_flood_zones_exhibit and "fema_files" in results and results["fema_files"].get("Flood Hazard Zones"):
        output.progress("fema_flood_zones_exhibit", StepStatus.STARTED, "Generating FEMA Flood Zones Exhibit")
        try:
            fema_zones_exhibit_path = os.path.join(exhibits_dir, "fema_flood_zones_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT\nFEMA FLOOD ZONE SUMMARY"
            }
            # Get zone_breakdown from flood_analysis if available
            zone_breakdown = []
            if "flood_analysis" in results and results["flood_analysis"].get("zone_breakdown"):
                zone_breakdown = results["flood_analysis"]["zone_breakdown"]

            _generate_fema_flood_zones_exhibit(
                aoi_path=aoi_path,
                flood_zones_path=results["fema_files"]["Flood Hazard Zones"],
                output_path=fema_zones_exhibit_path,
                zone_breakdown=zone_breakdown,
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl")
            )
            results["fema_flood_zones_exhibit"] = fema_zones_exhibit_path
            output.progress("fema_flood_zones_exhibit", StepStatus.COMPLETED, f"Saved to {fema_zones_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("fema_flood_zones_exhibit", fema_zones_exhibit_path)
        except Exception as e:
            output.error(str(e), step="fema_flood_zones_exhibit")
            errors.append("fema_flood_zones_exhibit")
            if manifest:
                manifest.add_error("fema_flood_zones_exhibit", str(e))
            output.progress("fema_flood_zones_exhibit", StepStatus.FAILED, "FEMA flood zones exhibit failed")

    # Contour Exhibit (requires DEM data)
    if generate_contour_exhibit and "dem_data" in results and results["dem_data"].get("mosaic", {}).get("output_path"):
        output.progress("contour_exhibit", StepStatus.STARTED, "Generating Contour Exhibit")
        try:
            contour_exhibit_path = os.path.join(exhibits_dir, "contour_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - TOPOGRAPHIC MAP"
            }
            _generate_contour_exhibit(
                aoi_path=aoi_path,
                dem_path=results["dem_data"]["mosaic"]["output_path"],
                output_path=contour_exhibit_path,
                output_png=False,
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                minor_interval=1,
                index_interval=5,
                add_labels=False,
                target_scale=target_scale
            )
            results["contour_exhibit"] = contour_exhibit_path
            output.progress("contour_exhibit", StepStatus.COMPLETED, f"Saved to {contour_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("contour_exhibit", contour_exhibit_path)
        except Exception as e:
            output.error(str(e), step="contour_exhibit")
            errors.append("contour_exhibit")
            if manifest:
                manifest.add_error("contour_exhibit", str(e))
            output.progress("contour_exhibit", StepStatus.FAILED, "Contour exhibit failed")

    # Endangered Species Exhibit (requires endangered species data)
    if generate_endangered_species_exhibit and "endangered_species_data" in results and results["endangered_species_data"].get("habitat_path"):
        output.progress("endangered_species_exhibit", StepStatus.STARTED, "Generating Critical Habitat Exhibit")
        try:
            es_exhibit_path = os.path.join(exhibits_dir, "endangered_species_exhibit.pdf")
            exhibit_metadata = {
                "project_name": metadata.get("ProjectName"),
                "project_no": metadata.get("ProjectNumber"),
                "company_name": metadata.get("CompanyName"),
                "drawn_by": metadata.get("DrawnBy"),
                "exhibit_name": "EXHIBIT - CRITICAL HABITAT MAP"
            }
            _generate_endangered_species_exhibit(
                aoi_path=aoi_path,
                habitat_path=results["endangered_species_data"]["habitat_path"],
                output_path=es_exhibit_path,
                habitat_summary=results.get("endangered_species_analysis"),
                metadata=exhibit_metadata,
                logo_path=metadata.get("LogoUrl"),
                target_scale=target_scale
            )
            results["endangered_species_exhibit"] = es_exhibit_path
            output.progress("endangered_species_exhibit", StepStatus.COMPLETED, f"Saved to {es_exhibit_path}")
            if manifest:
                manifest.add_exhibit_entry("endangered_species_exhibit", es_exhibit_path)
        except Exception as e:
            output.error(str(e), step="endangered_species_exhibit")
            errors.append("endangered_species_exhibit")
            if manifest:
                manifest.add_error("endangered_species_exhibit", str(e))
            output.progress("endangered_species_exhibit", StepStatus.FAILED, "Critical habitat exhibit failed")

    # 4. Reporting
    # --------------------------
    output.section("Generating Report")
    output.progress("reporting", StepStatus.STARTED, "Writing analysis results")

    try:
        formatted_results = format_results_for_report(results, aoi_gdf)
        results_path = os.path.join(logs_dir, "analysis_results.json")
        with open(results_path, "w", encoding="utf-8") as f:
            json.dump(formatted_results, f, indent=2)
        output.progress("reporting", StepStatus.COMPLETED, f"Results saved to {results_path}")
        if manifest:
            manifest.add_entry("analysis", "analysis_results", results_path, "json", True)
    except Exception as e:
        output.error(str(e), step="reporting")
        if manifest:
            manifest.add_error("reporting", str(e))
        formatted_results = None

    # 5. LLM Report Generation (optional)
    # ------------------------------------
    if generate_report and formatted_results:
        output.section("Generating Narrative Report")
        output.progress("llm_report", StepStatus.STARTED, f"Generating report with {report_provider}")

        try:
            from .reporters import generate_report as _generate_report

            # Default to both formats if not specified
            formats = report_formats or ["markdown", "docx", "pdf"]
            requested_formats = {fmt.lower() for fmt in formats}

            report_outputs = _generate_report(
                provider=report_provider,
                model=report_model,
                results=formatted_results,
                metadata=metadata,
                output_dir=output_dir,
                formats=formats,
                max_tokens=report_max_tokens
            )

            # Add to results and manifest
            if report_outputs.get("markdown"):
                results["report_md"] = report_outputs["markdown"]
                output.info(f"Markdown report: {report_outputs['markdown']}")
                if manifest:
                    manifest.add_entry("reports", "narrative_report_md",
                                       report_outputs["markdown"], "md", True)

            if report_outputs.get("docx"):
                results["report_docx"] = report_outputs["docx"]
                output.info(f"Word document: {report_outputs['docx']}")
                if manifest:
                    manifest.add_entry("reports", "narrative_report_docx",
                                       report_outputs["docx"], "docx", True)

            if report_outputs.get("pdf"):
                results["report_pdf"] = report_outputs["pdf"]
                output.info(f"Combined PDF: {report_outputs['pdf']}")
                if manifest:
                    manifest.add_entry("reports", "narrative_report_pdf",
                                       report_outputs["pdf"], "pdf", True)
            elif "pdf" in requested_formats:
                warning_message = (
                    "PDF report was requested but DOCX to PDF conversion failed. "
                    "Word document output was retained."
                )
                output.warning(warning_message, step="llm_report_pdf_conversion")
                if manifest:
                    manifest.add_warning("llm_report_pdf_conversion", warning_message)

            output.progress("llm_report", StepStatus.COMPLETED, "Narrative report generated")

        except ImportError as e:
            output.error(f"Report dependencies not installed: {e}", step="llm_report")
            output.info("Install with: pip install -r requirements.txt")
            if manifest:
                manifest.add_error("llm_report", f"Missing dependencies: {e}")
            output.progress("llm_report", StepStatus.FAILED, "Missing dependencies")

        except Exception as e:
            output.error(str(e), step="llm_report")
            errors.append("llm_report")
            if manifest:
                manifest.add_error("llm_report", str(e))
            output.progress("llm_report", StepStatus.FAILED, "Report generation failed")

    # Write manifest
    if manifest:
        manifest_path = manifest.write()
        success = len(errors) == 0
        output.complete(manifest_path, success, partial_failures=len(errors))

    return results


def main() -> int:
    """
    Main entry point for CLI.

    Returns:
        Exit code: 0=success, 1=partial failure, 2=total failure.
    """
    parser = argparse.ArgumentParser(description="Run Due Diligence Agent")

    # Positional argument (optional if using --config or --capabilities)
    parser.add_argument(
        "aoi_path",
        nargs="?",
        help="Path to the AOI file (zipped Shapefile, GeoJSON, or KML)",
    )
    parser.add_argument("--output", "-o", default="output", help="Output directory")

    # New mode flags
    parser.add_argument("--capabilities", action="store_true",
                        help="Print capabilities JSON and exit")
    parser.add_argument("--json", action="store_true",
                        help="Enable JSON output mode for C# integration")
    parser.add_argument("--config", metavar="FILE",
                        help="JSON config file (alternative to CLI args)")

    # Data download toggles (all enabled by default, use --no-* to disable)
    parser.add_argument("--no-plss", dest="include_plss", action="store_false",
                        help="Disable PLSS data download")
    parser.add_argument("--no-fema", dest="include_fema", action="store_false",
                        help="Disable FEMA flood data download")
    parser.add_argument("--no-firm-pdfs", dest="include_firm_pdfs", action="store_false",
                        help="Disable FEMA FIRM PDF downloads")
    parser.add_argument("--no-noaa", dest="include_noaa", action="store_false",
                        help="Disable NOAA Atlas 14 download")
    parser.add_argument("--no-dem", dest="include_dem", action="store_false",
                        help="Disable USGS DEM download")
    parser.add_argument("--include-laz", dest="include_laz", action="store_true",
                        help="Download LAZ point cloud files along with DEM rasters")
    parser.add_argument("--no-nwi", dest="include_nwi", action="store_false",
                        help="Disable NWI wetlands download")
    parser.add_argument("--no-roads", dest="include_roads", action="store_false",
                        help="Disable TIGER roadway download")
    parser.add_argument("--no-ssurgo", dest="include_ssurgo", action="store_false",
                        help="Disable SSURGO soils download")
    parser.add_argument("--endangered-species", dest="include_endangered_species", action="store_true",
                        help="Enable USFWS Critical Habitat download (disabled by default)")
    parser.add_argument("--endangered-species-include-proposed", dest="endangered_species_include_proposed",
                        action="store_true", help="Include proposed critical habitat designations")

    parser.add_argument("--roads-buffer-ft", type=int, default=5280,
                        help="Roads query buffer in feet (default: 5280)")
    parser.add_argument("--roads-output-format", choices=["shp", "gpkg"], default="gpkg",
                        help="Roads output format (default: gpkg)")

    # Exhibit generation toggles (all enabled by default, use --no-* to disable)
    parser.add_argument("--no-vicinity-map", dest="generate_vicinity_map", action="store_false",
                        help="Skip vicinity map exhibit generation")
    parser.add_argument("--no-location-map", dest="generate_location_map", action="store_false",
                        help="Skip roadway location map exhibit generation")
    parser.add_argument("--no-soils-exhibit", dest="generate_soils_exhibit", action="store_false",
                        help="Skip soils exhibit generation")
    parser.add_argument("--no-wetlands-exhibit", dest="generate_wetlands_exhibit", action="store_false",
                        help="Skip wetlands exhibit generation")
    parser.add_argument("--no-fema-exhibit", dest="generate_fema_exhibit", action="store_false",
                        help="Skip FEMA flood map exhibit generation")
    parser.add_argument("--no-fema-flood-zones-exhibit", dest="generate_fema_flood_zones_exhibit", action="store_false",
                        help="Skip FEMA flood zones exhibit generation")
    parser.add_argument("--no-contour-exhibit", dest="generate_contour_exhibit", action="store_false",
                        help="Skip topographic map exhibit generation")
    parser.add_argument("--endangered-species-exhibit", dest="generate_endangered_species_exhibit",
                        action="store_true", help="Generate critical habitat exhibit (requires --endangered-species)")

    # Project metadata
    parser.add_argument("--project-name", default="DUE DILIGENCE REPORT",
                        help="Project name for exhibits")
    parser.add_argument("--project-number", default="TBD",
                        help="Project number for exhibits")
    parser.add_argument("--company-name", default="ATWELL",
                        help="Company name for exhibits")
    parser.add_argument("--drawn-by", default="AI",
                        help="Drawn by field for exhibits")
    parser.add_argument("--logo-path",
                        help="Path to logo image file for exhibits")
    parser.add_argument("--scale", type=int, default=None,
                        help="Map scale in feet per inch for all exhibits (e.g., 100 for 1\"=100'). Auto-calculated if not specified.")
    parser.add_argument(
        "--dataset-option",
        action="append",
        default=[],
        metavar="CODE.OPTION=VALUE",
        help="Set a dataset registry option; repeat for multiple options.",
    )
    parser.add_argument(
        "--exhibit-option",
        action="append",
        default=[],
        metavar="CODE.OPTION=VALUE",
        help="Set an exhibit registry option; repeat for multiple options.",
    )

    # Report generation options
    report_group = parser.add_argument_group("Report Generation")
    report_group.add_argument(
        "--generate-report", "-r",
        action="store_true",
        help="Generate narrative report using LLM"
    )
    report_group.add_argument(
        "--report-provider",
        choices=["anthropic", "openai", "google", "ollama"],
        default="openai",
        help="LLM provider for report generation (default: openai)"
    )
    report_group.add_argument(
        "--report-model",
        default=None,
        help="Specific model to use (default: provider's default model)"
    )
    report_group.add_argument(
        "--report-format",
        choices=["markdown", "docx", "pdf", "both", "all"],
        default="all",
        help="Output format for report (default: all; use both for markdown+docx)"
    )
    report_group.add_argument(
        "--report-max-tokens",
        type=int,
        default=8000,
        help="Maximum tokens for report generation (default: 8000)"
    )

    args = parser.parse_args()

    # Handle --capabilities
    if args.capabilities:
        print(json.dumps(get_capabilities(), indent=2))
        return EXIT_SUCCESS

    # Handle --config
    if args.config:
        try:
            config = parse_config_file(args.config)
            run_pipeline(**_build_pipeline_kwargs_from_config(config, json_mode=args.json))
            return EXIT_SUCCESS
        except Exception as e:
            if args.json:
                print(json.dumps({"type": "error", "message": str(e)}), file=sys.stderr)
            else:
                print(f"Error loading config: {e}", file=sys.stderr)
            return EXIT_TOTAL_FAILURE

    # Require aoi_path for normal operation
    if not args.aoi_path:
        parser.error("aoi_path is required unless using --config or --capabilities")

    # Build metadata dictionary
    metadata = {
        "ProjectName": args.project_name,
        "ProjectNumber": args.project_number,
        "CompanyName": args.company_name,
        "DrawnBy": args.drawn_by,
    }
    if args.logo_path:
        metadata["LogoUrl"] = args.logo_path

    # Convert report format to list
    if args.report_format == "both":
        report_formats = ["markdown", "docx"]
    elif args.report_format == "all":
        report_formats = ["markdown", "docx", "pdf"]
    else:
        report_formats = [args.report_format]

    try:
        cli_dataset_options = _parse_registry_option_assignments(
            args.dataset_options,
            get_all_datasets(),
            "dataset",
            aliases=_DATASET_ALIASES,
        )
        cli_exhibit_options = _parse_registry_option_assignments(
            args.exhibit_options,
            get_all_exhibits(),
            "exhibit",
        )
    except ValueError as e:
        parser.error(str(e))

    run_pipeline(
        args.aoi_path,
        args.output,
        include_plss=args.include_plss,
        include_fema=args.include_fema,
        include_firm_pdfs=args.include_firm_pdfs,
        include_noaa=args.include_noaa,
        include_dem=args.include_dem,
        include_laz=args.include_laz,
        include_nwi=args.include_nwi,
        include_roads=args.include_roads,
        roads_buffer_ft=args.roads_buffer_ft,
        roads_output_format=args.roads_output_format,
        include_ssurgo=args.include_ssurgo,
        include_endangered_species=args.include_endangered_species,
        endangered_species_include_proposed=args.endangered_species_include_proposed,
        generate_vicinity_map=args.generate_vicinity_map,
        generate_location_map=args.generate_location_map,
        generate_soils_exhibit=args.generate_soils_exhibit,
        generate_wetlands_exhibit=args.generate_wetlands_exhibit,
        generate_fema_exhibit=args.generate_fema_exhibit,
        generate_fema_flood_zones_exhibit=args.generate_fema_flood_zones_exhibit,
        generate_contour_exhibit=args.generate_contour_exhibit,
        generate_endangered_species_exhibit=args.generate_endangered_species_exhibit,
        generate_report=args.generate_report,
        report_provider=args.report_provider,
        report_model=args.report_model,
        report_formats=report_formats,
        report_max_tokens=args.report_max_tokens,
        metadata=metadata,
        target_scale=args.scale,
        json_mode=args.json,
        dataset_options=cli_dataset_options,
        exhibit_options=cli_exhibit_options,
    )

    return EXIT_SUCCESS


if __name__ == "__main__":
    sys.exit(main())
