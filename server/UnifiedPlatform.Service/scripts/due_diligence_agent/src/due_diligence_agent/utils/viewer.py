"""Viewer preview artifact generation for the due diligence pipeline."""

import json
import os
from datetime import datetime, timezone
from typing import Any, Dict, Iterable, List, Optional, Tuple

import geopandas as gpd
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
from shapely.geometry import LineString, mapping

from .geo import _force_2d_gdf, normalize_aoi_path
from .endangered_species import (
    find_common_name_column,
    find_listing_status_column,
    find_scientific_name_column,
    find_status_column,
    standardize_endangered_species_fields,
)
from .wetlands import find_wetland_type_column, standardize_wetland_type_field
from .viewer_styles import (
    AOI_BOUNDARY_COLOR,
    AOI_BOUNDARY_LABEL,
    AOI_BOUNDARY_WIDTH,
    CONTOUR_INDEX_COLOR,
    CONTOUR_INDEX_WIDTH,
    CONTOUR_MINOR_COLOR,
    CONTOUR_MINOR_WIDTH,
    FEMA_FLOODWAY_COLOR,
    FEMA_FLOODWAY_HATCH,
    FEMA_FLOOD_ZONE_COLORS,
    FEMA_FLOOD_ZONE_DISPLAY_ORDER,
    FEMA_FLOOD_ZONE_STYLES,
    FEMA_ZONE_SHORT_LABELS,
    HSG_COLORS,
    HSG_ORDER,
    LISTING_ORDER,
    LISTING_STATUS_COLORS,
    LISTING_STATUS_LABELS,
    ROAD_ORDER,
    ROAD_STYLES,
    VIEWER_SYMBOLOGY,
    WETLAND_COLORS,
    WETLAND_ORDER,
    WETLAND_SHORT_LABELS,
)
from ..visualizers.contour_exhibit import _generate_contour_levels, _load_and_reproject_dem

VIEWER_LAYERS_DIR_NAME = "layers"
VIEWER_MANIFEST_NAME = "viewer_manifest.json"
VIEWER_AOI_GEOJSON_NAME = "normalized_aoi.geojson"
VIEWER_AOI_BOUNDS_NAME = "aoi_bounds.json"
VIEWER_ANALYSIS_RESULTS_NAME = "analysis_results.json"
VIEWER_PIPELINE_MANIFEST_NAME = "manifest.json"

VIEWER_LAYER_SPECS = [
    {
        "id": "aoi",
        "label": "Area of Interest",
        "source_type": "aoi",
        "export_name": "aoi.geojson",
        "style_key": "aoi",
    },
    {
        "id": "fema_flood_zones",
        "label": "FEMA Flood Hazard Zones",
        "source_type": "vector",
        "source_manifest_id": "fema",
        "source_manifest_layer": "Flood Hazard Zones",
        "fallback_candidates": [
            os.path.join("fema", "flood_hazard_zones.gpkg"),
            os.path.join("fema", "flood_hazard_zones.shp"),
            os.path.join("fema", "flood_hazard_zones.geojson"),
        ],
        "export_name": "fema_flood_hazard_zones.geojson",
        "style_key": "fema_flood_zones",
    },
    {
        "id": "wetlands",
        "label": "Wetlands",
        "source_type": "vector",
        "source_manifest_id": "nwi",
        "fallback_candidates": [
            os.path.join("nwi", "nwi_wetlands.gpkg"),
            os.path.join("nwi", "nwi_wetlands.shp"),
            os.path.join("nwi", "nwi_wetlands.geojson"),
        ],
        "export_name": "wetlands.geojson",
        "style_key": "wetlands",
    },
    {
        "id": "soils",
        "label": "Soils",
        "source_type": "vector",
        "source_manifest_id": "ssurgo",
        "fallback_candidates": [
            os.path.join("ssurgo", "ssurgo_soils.gpkg"),
            os.path.join("ssurgo", "ssurgo_soils.shp"),
            os.path.join("ssurgo", "ssurgo_soils.geojson"),
        ],
        "export_name": "soils.geojson",
        "style_key": "soils",
    },
    {
        "id": "roads",
        "label": "Roads",
        "source_type": "vector",
        "source_manifest_id": "roads",
        "fallback_candidates": [
            os.path.join("roads", "roads.gpkg"),
            os.path.join("roads", "roads.shp"),
            os.path.join("roads", "roads.geojson"),
        ],
        "export_name": "roads.geojson",
        "style_key": "roads",
    },
    {
        "id": "endangered_species",
        "label": "Critical Habitat",
        "source_type": "vector",
        "source_manifest_id": "endangered_species",
        "fallback_candidates": [
            os.path.join("endangered_species", "critical_habitat.gpkg"),
            os.path.join("endangered_species", "critical_habitat.shp"),
            os.path.join("endangered_species", "critical_habitat.geojson"),
        ],
        "export_name": "critical_habitat.geojson",
        "style_key": "endangered_species",
    },
    {
        "id": "contours",
        "label": "Contours",
        "source_type": "contours",
        "source_manifest_id": "dem",
        "export_name": "contours.geojson",
        "style_key": "contours",
    },
]


def _utc_now() -> str:
    """Return a UTC timestamp string."""
    return datetime.now(timezone.utc).isoformat()


def _load_json(path: str) -> Optional[Dict[str, Any]]:
    """Load JSON from disk if the file exists."""
    if not path or not os.path.exists(path):
        return None
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def _ensure_dir(path: str) -> None:
    """Create a directory if it does not already exist."""
    os.makedirs(path, exist_ok=True)


def _normalize_geojson_path(path: str) -> str:
    """Return a normalized absolute path for JSON artifact writes."""
    return os.path.abspath(path)


def _to_manifest_relative_path(base_dir: str, path: str) -> str:
    """Return a normalized manifest path relative to the preview directory."""
    return os.path.relpath(path, base_dir).replace("\\", "/")


def _build_aoi_bounds(aoi_gdf: gpd.GeoDataFrame) -> Dict[str, Any]:
    """Build a portable bounds payload for the AOI preview flow."""
    bounds = [float(value) for value in aoi_gdf.total_bounds]
    centroid = aoi_gdf.geometry.union_all().centroid
    area_acres = 0.0
    try:
        area_acres = float(aoi_gdf.to_crs("EPSG:5070").geometry.area.sum() * 0.000247105)
    except Exception:
        area_acres = 0.0

    return {
        "crs": "EPSG:4326",
        "bounds": {
            "minx": bounds[0],
            "miny": bounds[1],
            "maxx": bounds[2],
            "maxy": bounds[3],
        },
        "center": {
            "longitude": float(centroid.x),
            "latitude": float(centroid.y),
        },
        "area_acres": round(area_acres, 2),
        "feature_count": int(len(aoi_gdf)),
    }


def _write_geojson(gdf: gpd.GeoDataFrame, output_path: str) -> Dict[str, Any]:
    """Write a GeoDataFrame to GeoJSON and return a compact summary."""
    if gdf.crs is None:
        gdf = gdf.set_crs("EPSG:4326")
    elif gdf.crs.to_epsg() != 4326:
        gdf = gdf.to_crs("EPSG:4326")

    gdf = _force_2d_gdf(gdf)
    _ensure_dir(os.path.dirname(output_path))
    gdf.to_file(output_path, driver="GeoJSON")

    geometry_types = sorted({str(value) for value in gdf.geometry.geom_type.unique()})
    return {
        "path": output_path,
        "feature_count": int(len(gdf)),
        "bounds": [float(value) for value in gdf.total_bounds],
        "geometry_types": geometry_types,
    }


def _find_manifest_entries(manifest: Dict[str, Any], source_id: str) -> List[Dict[str, Any]]:
    """Return all manifest entries that match a source id."""
    entries = manifest.get("files") or []
    return [entry for entry in entries if entry.get("id") == source_id and entry.get("success", True)]


def _resolve_manifest_source_path(
    source_dir: str,
    manifest: Optional[Dict[str, Any]],
    spec: Dict[str, Any],
) -> Tuple[Optional[str], Optional[Dict[str, Any]]]:
    """Resolve the best available source path for a viewer layer."""
    if spec["source_type"] == "aoi":
        return None, None

    source_id = spec.get("source_manifest_id")
    if manifest and source_id:
        entries = _find_manifest_entries(manifest, source_id)
        layer_name = spec.get("source_manifest_layer")
        if layer_name:
            for entry in entries:
                metadata = entry.get("metadata") or {}
                if metadata.get("layer") == layer_name or metadata.get("layer_name") == layer_name:
                    return _resolve_path(source_dir, entry.get("path")), entry
        if entries:
            return _resolve_path(source_dir, entries[0].get("path")), entries[0]

    for candidate in spec.get("fallback_candidates", []):
        resolved = os.path.join(source_dir, candidate)
        if os.path.exists(resolved):
            return resolved, None

    return None, None


def _resolve_path(base_dir: str, path: Optional[str]) -> Optional[str]:
    """Resolve a potentially relative path against a base directory."""
    if not path:
        return None
    if os.path.isabs(path):
        return path
    return os.path.abspath(os.path.join(base_dir, path))


def _build_legend_items(
    spec: Dict[str, Any],
    source_gdf: Optional[gpd.GeoDataFrame] = None,
    analysis_results: Optional[Dict[str, Any]] = None,
) -> List[Dict[str, Any]]:
    """Build legend items using the shared symbology metadata."""
    style_key = spec["style_key"]
    symbology = VIEWER_SYMBOLOGY[style_key]

    if style_key == "aoi":
        return [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]

    if style_key == "fema_flood_zones":
        zones = {}
        if analysis_results:
            for zone in (analysis_results.get("fema") or {}).get("zones", []):
                zones[zone.get("zone_code") or ""] = zone
        elif source_gdf is not None and not source_gdf.empty:
            source_gdf = source_gdf.copy()
            zone_col = None
            subtype_col = None
            for column in source_gdf.columns:
                upper = str(column).upper()
                if upper == "FLD_ZONE":
                    zone_col = column
                elif upper == "ZONE_SUBTY":
                    subtype_col = column

            def _zone_key(row: gpd.GeoSeries) -> str:
                zone = str(row.get(zone_col) or "") if zone_col else ""
                subtype = row.get(subtype_col) if subtype_col else None
                if subtype and "FLOODWAY" in str(subtype).upper():
                    return "FLOODWAY"
                if zone == "X" and subtype and "0.2" in str(subtype).upper():
                    return "X_SHADED"
                return zone

            source_gdf["_viewer_zone_key"] = source_gdf.apply(_zone_key, axis=1)
            for zone_key in source_gdf["_viewer_zone_key"].dropna().unique().tolist():
                zones[str(zone_key)] = {"acres": 0.0, "pct": 0.0}

        legend_items = [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]

        for zone_key in FEMA_FLOOD_ZONE_DISPLAY_ORDER:
            info = zones.get(zone_key)
            if zone_key == "FLOODWAY":
                if info:
                    value = None
                    if info.get("acres", 0) > 0:
                        value = f'{info.get("acres", 0):.1f} ac ({info.get("pct", 0):.1f}%)'
                    legend_items.append(
                        {
                            "label": FEMA_ZONE_SHORT_LABELS[zone_key],
                            "color": FEMA_FLOODWAY_COLOR,
                            "style": "hatch",
                            "hatch": FEMA_FLOODWAY_HATCH,
                            "value": value,
                        }
                    )
                continue

            style = FEMA_FLOOD_ZONE_STYLES.get(zone_key)
            if not style:
                continue
            if info:
                value = None
                if info.get("acres", 0) > 0:
                    value = f'{info.get("acres", 0):.1f} ac ({info.get("pct", 0):.1f}%)'
                legend_items.append(
                    {
                        "label": style["label"],
                        "color": FEMA_FLOOD_ZONE_COLORS.get(zone_key, style["color"]),
                        "style": "fill",
                        "value": value,
                    }
                )
        return legend_items

    if style_key == "wetlands":
        wetland_lookup = {}
        if analysis_results:
            for item in (analysis_results.get("wetlands") or {}).get("types", []):
                wetland_lookup[item.get("wetland_type")] = item
        elif source_gdf is not None and not source_gdf.empty:
            type_col = find_wetland_type_column(source_gdf.columns)
            if type_col:
                for wetland_type in source_gdf[type_col].dropna().astype(str).str.strip().unique().tolist():
                    wetland_lookup[wetland_type] = {"acres": 0.0, "pct": 0.0}

        legend_items = [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]

        for wetland_type in WETLAND_ORDER:
            info = wetland_lookup.get(wetland_type)
            if info:
                value = None
                if info.get("acres", 0) > 0:
                    value = f'{info.get("acres", 0):.2f} ac ({info.get("pct", 0):.1f}%)'
                legend_items.append(
                    {
                        "label": WETLAND_SHORT_LABELS.get(wetland_type, wetland_type.upper()),
                        "color": WETLAND_COLORS.get(wetland_type, WETLAND_COLORS["Other"]),
                        "style": "fill",
                        "value": value,
                    }
                )
        return legend_items

    if style_key == "soils":
        hsg_lookup = {}
        if analysis_results:
            hsg_lookup = (analysis_results.get("soils") or {}).get("hsg_summary") or {}
        elif source_gdf is not None and not source_gdf.empty:
            hsg_col = None
            for column in source_gdf.columns:
                if str(column).lower() in {"hsg", "hydgrpdcd"}:
                    hsg_col = column
                    break
            if hsg_col:
                for hsg_code in source_gdf[hsg_col].fillna("Unknown").astype(str).str.strip().unique().tolist():
                    hsg_lookup[hsg_code or "Unknown"] = {"acres": 0.0, "pct": 0.0}

        legend_items = [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]

        for hsg_code in HSG_ORDER:
            info = hsg_lookup.get(hsg_code)
            if info:
                value = None
                if info.get("acres", 0) > 0:
                    value = f'{info.get("acres", 0):.1f} ac ({info.get("pct", 0):.1f}%)'
                legend_items.append(
                    {
                        "label": f"HSG {hsg_code}",
                        "color": HSG_COLORS.get(hsg_code, HSG_COLORS["Unknown"]),
                        "style": "fill",
                        "value": value,
                    }
                )
        return legend_items

    if style_key == "roads":
        legend_items = [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]
        present_classes = []
        if source_gdf is not None and not source_gdf.empty:
            source_gdf = source_gdf.copy()

            def _normalize_name(name: Any) -> str:
                return f" {str(name).upper().strip()} "

            def _is_fm_road(name: Any) -> bool:
                if not name:
                    return False
                normalized = _normalize_name(name)
                for token in (" FM ", " RM ", " RR ", " PR ", " LOOP ", " SPUR ", " FARM TO MARKET", " RANCH TO MARKET", " PARK ROAD"):
                    if token in normalized:
                        return True
                return False

            def _build_fullname(row: gpd.GeoSeries) -> str:
                name = row.get("FULLNAME") or row.get("NAME") or ""
                name = str(name).strip()
                if name:
                    return name
                parts = [
                    row.get("PRETYPEABRV") or row.get("PRETYP"),
                    row.get("NAME"),
                    row.get("SUFTYPEABRV") or row.get("SUFTYP"),
                ]
                return " ".join(str(part).strip() for part in parts if part)

            def _classify_road(row: gpd.GeoSeries) -> str:
                rttyp = str(row.get("RTTYP") or "").strip().upper()
                if rttyp == "I":
                    return "Interstate"
                if rttyp == "U":
                    return "US Highway"
                if rttyp == "S":
                    return "State Highway"

                fullname = _build_fullname(row)
                if _is_fm_road(fullname):
                    return "FM/Park Road"

                mtfcc = str(row.get("MTFCC") or "").strip().upper()
                if mtfcc in {"S1100", "S1200"}:
                    return "State Highway"
                if mtfcc in {"S1400", "S1500", "S1630", "S1640", "S1730", "S1740"}:
                    return "Local Road"

                return "Local Road"

            source_gdf["road_class"] = source_gdf.apply(_classify_road, axis=1)
            present_classes = [str(value) for value in source_gdf["road_class"].dropna().unique().tolist()]

        for road_class in ROAD_ORDER:
            if road_class in present_classes:
                style = ROAD_STYLES[road_class]
                legend_items.append(
                    {
                        "label": road_class.upper(),
                        "color": style["color"],
                        "style": "line",
                        "line_width": style["linewidth"],
                    }
                )
        return legend_items

    if style_key == "endangered_species":
        species_lookup = {}
        if analysis_results:
            for item in (analysis_results.get("endangered_species") or {}).get("species", []):
                item = item or {}
                species_name = _join_text_parts([item.get("common_name")]) or "Unknown Species"
                species_lookup[species_name] = item
        elif source_gdf is not None and not source_gdf.empty:
            common_name_col = find_common_name_column(source_gdf.columns)
            if common_name_col is None:
                common_name_col = "COMNAME" if "COMNAME" in source_gdf.columns else None
            status_col = find_listing_status_column(source_gdf.columns) or find_status_column(source_gdf.columns)
            sci_name_col = find_scientific_name_column(source_gdf.columns)
            if common_name_col:
                for _, row in source_gdf.iterrows():
                    species_name = _join_text_parts([row.get(common_name_col)]) or "Unknown Species"
                    species_lookup[species_name] = {
                        "listing_status": str(row.get(status_col) or row.get("HABITAT_ST") or "Other"),
                        "scientific_name": str(row.get(sci_name_col) or ""),
                        "acres": 0.0,
                        "pct": 0.0,
                    }

        legend_items = [
            {
                "label": AOI_BOUNDARY_LABEL,
                "color": AOI_BOUNDARY_COLOR,
                "style": "outline",
                "line_width": AOI_BOUNDARY_WIDTH,
            }
        ]

        if source_gdf is not None and not source_gdf.empty:
            common_name_col = find_common_name_column(source_gdf.columns) or ("COMNAME" if "COMNAME" in source_gdf.columns else None)
            if common_name_col:
                unique_species = [
                    species_name
                    for species_name in (
                        _join_text_parts([value])
                        for value in source_gdf[common_name_col].dropna().tolist()
                    )
                    if species_name
                ]
            else:
                unique_species = list(species_lookup.keys())
        else:
            unique_species = list(species_lookup.keys())

        for species_name in unique_species:
            info = species_lookup.get(species_name, {})
            status = info.get("listing_status") or info.get("status") or "Other"
            label = species_name
            if len(label) > 18:
                label = label[:15] + "..."
            status_label = LISTING_STATUS_LABELS.get(status, status.upper() if status else "")
            if status_label:
                label = f"{label} ({status_label})"

            value = None
            if info.get("acres", 0) > 0:
                value = f'{info.get("acres", 0):.1f} ac ({info.get("pct", 0):.1f}%)'

            legend_items.append(
                {
                    "label": label,
                    "color": LISTING_STATUS_COLORS.get(status, LISTING_STATUS_COLORS["Other"]),
                    "style": "fill",
                    "value": value,
                }
            )
        return legend_items

    if style_key == "contours":
        return [
            {
                "label": "INDEX CONTOUR (5')",
                "color": CONTOUR_INDEX_COLOR,
                "style": "line",
                "line_width": CONTOUR_INDEX_WIDTH,
            },
            {
                "label": "MINOR CONTOUR (1')",
                "color": CONTOUR_MINOR_COLOR,
                "style": "line",
                "line_width": CONTOUR_MINOR_WIDTH,
            },
        ]

    return []


def _normalize_text(value: Any) -> str:
    """Normalize a value for simple text comparisons."""
    return f" {str(value or '').upper().strip()} "


def _is_missing_value(value: Any) -> bool:
    """Return True when a value should be treated as empty text."""
    if value is None:
        return True

    try:
        missing = pd.isna(value)
    except (TypeError, ValueError):
        return False

    return bool(missing) if isinstance(missing, bool) else False


def _join_text_parts(parts: Iterable[Any]) -> str:
    """Join text fragments while skipping null-ish values."""
    cleaned_parts: List[str] = []

    for part in parts:
        if _is_missing_value(part):
            continue

        text = str(part).strip()
        if not text or text.lower() in {"nan", "none", "null"}:
            continue

        cleaned_parts.append(text)

    return " ".join(cleaned_parts)


def _build_road_fullname(row: gpd.GeoSeries) -> str:
    """Build the most complete road name available from a TIGER feature row."""
    name = row.get("FULLNAME") or row.get("NAME") or ""
    name = str(name).strip()
    if name:
        return name
    parts = [
        row.get("PRETYPEABRV") or row.get("PRETYP"),
        row.get("NAME"),
        row.get("SUFTYPEABRV") or row.get("SUFTYP"),
    ]
    return _join_text_parts(parts)


def _is_fm_road(name: Any) -> bool:
    """Return True when a road name looks like a Texas FM/RM/park road facility."""
    normalized = _normalize_text(name)
    return any(
        token in normalized
        for token in (
            " FM ",
            " RM ",
            " RR ",
            " PR ",
            " LOOP ",
            " SPUR ",
            " FARM TO MARKET",
            " RANCH TO MARKET",
            " PARK ROAD",
        )
    )


def _classify_road_feature(row: gpd.GeoSeries) -> str:
    """Classify a road centerline into the exhibit road classes."""
    rttyp = str(row.get("RTTYP") or "").strip().upper()
    if rttyp == "I":
        return "Interstate"
    if rttyp == "U":
        return "US Highway"
    if rttyp == "S":
        return "State Highway"

    fullname = _build_road_fullname(row)
    if _is_fm_road(fullname):
        return "FM/Park Road"

    mtfcc = str(row.get("MTFCC") or "").strip().upper()
    if mtfcc in {"S1100", "S1200"}:
        return "State Highway"
    if mtfcc in {"S1400", "S1500", "S1630", "S1640", "S1730", "S1740"}:
        return "Local Road"

    return "Local Road"


def _classify_fema_feature(row: gpd.GeoSeries) -> str:
    """Classify a FEMA flood hazard feature into viewer/exhibit legend keys."""
    zone = str(row.get("FLD_ZONE") or "").strip().upper()
    subtype = str(row.get("ZONE_SUBTY") or "").strip().upper()
    if "FLOODWAY" in subtype:
        return "FLOODWAY"
    if zone == "X" and "0.2" in subtype:
        return "X_SHADED"
    return zone or "UNKNOWN"


def _load_vector_gdf(source_path: str) -> gpd.GeoDataFrame:
    """Load a vector dataset and normalize it for viewer export."""
    gdf = gpd.read_file(source_path)
    if gdf.crs is None:
        gdf = gdf.set_crs("EPSG:4326")
    elif gdf.crs.to_epsg() != 4326:
        gdf = gdf.to_crs("EPSG:4326")
    if "wetlands" in source_path.lower():
        gdf = standardize_wetland_type_field(gdf)
    if "critical_habitat" in source_path.lower() or "habitat" in source_path.lower():
        gdf = standardize_endangered_species_fields(gdf)
    if "roads" in source_path.lower():
        gdf["road_class"] = gdf.apply(_classify_road_feature, axis=1)
    if "fema" in source_path.lower() or "flood_hazard_zones" in source_path.lower():
        gdf["viewer_zone_key"] = gdf.apply(_classify_fema_feature, axis=1)
    if "ssurgo" in source_path.lower() or "soils" in source_path.lower():
        for candidate in ("hsg", "HSG", "hydgrpdcd", "HYDGRPDCD"):
            if candidate in gdf.columns:
                gdf["hsg"] = gdf[candidate].fillna("Unknown").astype(str).str.strip()
                break
    return _force_2d_gdf(gdf)


def _export_vector_layer(source_path: str, output_path: str) -> Tuple[Optional[Dict[str, Any]], Optional[gpd.GeoDataFrame]]:
    """Export a vector source to GeoJSON and return its summary."""
    if not source_path or not os.path.exists(source_path):
        return None, None

    gdf = _load_vector_gdf(source_path)
    if gdf.empty:
        return None, None

    summary = _write_geojson(gdf, output_path)
    return summary, gdf


def _export_contours_layer(source_path: str, output_path: str) -> Optional[Dict[str, Any]]:
    """Generate viewer-ready contour GeoJSON from an existing DEM mosaic."""
    if not source_path or not os.path.exists(source_path):
        return None

    elev_array, dem_meta = _load_and_reproject_dem(source_path)
    minor_interval, index_interval = 1, 5
    minor_levels, index_levels = _generate_contour_levels(
        dem_meta["min_elev_ft"],
        dem_meta["max_elev_ft"],
        minor_interval,
        index_interval,
    )

    if not minor_levels and not index_levels:
        return None

    bounds = dem_meta["bounds"]
    x_coords = np.linspace(bounds[0], bounds[2], dem_meta["width"])
    y_coords = np.linspace(bounds[3], bounds[1], dem_meta["height"])
    x_grid, y_grid = np.meshgrid(x_coords, y_coords)

    fig = plt.figure()
    ax = fig.add_subplot(111)
    features: List[Dict[str, Any]] = []

    try:
        if minor_levels:
            minor_set = ax.contour(x_grid, y_grid, elev_array, levels=minor_levels)
            for level, segments in zip(minor_set.levels, minor_set.allsegs):
                for segment in segments:
                    if len(segment) < 2:
                        continue
                    features.append(
                        {
                            "type": "Feature",
                            "properties": {
                                "contour_type": "minor",
                                "elevation_ft": float(level),
                                "interval_ft": minor_interval,
                            },
                            "geometry": mapping(LineString(segment)),
                        }
                    )

        if index_levels:
            index_set = ax.contour(x_grid, y_grid, elev_array, levels=index_levels)
            for level, segments in zip(index_set.levels, index_set.allsegs):
                for segment in segments:
                    if len(segment) < 2:
                        continue
                    features.append(
                        {
                            "type": "Feature",
                            "properties": {
                                "contour_type": "index",
                                "elevation_ft": float(level),
                                "interval_ft": index_interval,
                            },
                            "geometry": mapping(LineString(segment)),
                        }
                    )
    finally:
        plt.close(fig)

    if not features:
        return None

    gdf = gpd.GeoDataFrame.from_features(features, crs="EPSG:3857")
    summary = _write_geojson(gdf, output_path)
    summary["minor_interval"] = minor_interval
    summary["index_interval"] = index_interval
    return summary


def _lookup_analysis_summary(source_dir: str) -> Dict[str, Any]:
    """Load the formatted analysis summary if it exists."""
    analysis_path = os.path.join(source_dir, VIEWER_ANALYSIS_RESULTS_NAME)
    data = _load_json(analysis_path)
    return data if isinstance(data, dict) else {}


def _lookup_pipeline_manifest(source_dir: str) -> Dict[str, Any]:
    """Load the pipeline manifest if it exists."""
    manifest_path = os.path.join(source_dir, VIEWER_PIPELINE_MANIFEST_NAME)
    data = _load_json(manifest_path)
    return data if isinstance(data, dict) else {}


def _build_layer_entry(
    spec: Dict[str, Any],
    source_dir: str,
    preview_layers_dir: str,
    manifest: Dict[str, Any],
    analysis_results: Dict[str, Any],
    aoi_summary: Dict[str, Any],
) -> Dict[str, Any]:
    """Build a viewer manifest entry and export the layer when possible."""
    preview_dir = os.path.dirname(preview_layers_dir)
    output_path = os.path.join(preview_layers_dir, spec["export_name"])
    entry: Dict[str, Any] = {
        "id": spec["id"],
        "label": spec["label"],
        "source_type": spec["source_type"],
        "geojson_path": _to_manifest_relative_path(preview_dir, output_path),
        "status": "missing",
        "symbology": VIEWER_SYMBOLOGY[spec["style_key"]],
    }

    if spec["source_type"] == "aoi":
        entry.update(
            {
                "geojson_path": _to_manifest_relative_path(preview_dir, aoi_summary["path"]),
                "status": "available",
                "feature_count": aoi_summary["feature_count"],
                "bounds": aoi_summary["bounds"],
                "geometry_types": aoi_summary["geometry_types"],
                "legend_items": _build_legend_items(spec),
            }
        )
        return entry

    source_path, source_entry = _resolve_manifest_source_path(source_dir, manifest, spec)
    if source_entry:
        entry["source_path"] = _resolve_path(source_dir, source_entry.get("path"))
        entry["source_manifest"] = {
            "id": source_entry.get("id"),
            "format": source_entry.get("format"),
            "metadata": source_entry.get("metadata"),
        }
    elif source_path:
        entry["source_path"] = source_path

    if not source_path:
        return entry

    if spec["source_type"] == "contours":
        summary = _export_contours_layer(source_path, output_path)
        if not summary:
            return entry
        entry.update(summary)
        entry["status"] = "available"
        entry["legend_items"] = _build_legend_items(spec, analysis_results=analysis_results)
        return entry

    summary, source_gdf = _export_vector_layer(source_path, output_path)
    if not summary or source_gdf is None:
        return entry

    entry.update(summary)
    entry["status"] = "available"
    entry["legend_items"] = _build_legend_items(spec, source_gdf=source_gdf, analysis_results=analysis_results)
    return entry


def build_viewer_preview(aoi_path: str, output_dir: str, source_output_dir: Optional[str] = None) -> Dict[str, Any]:
    """
    Generate AOI preview artifacts and a viewer manifest from existing outputs.

    Args:
        aoi_path: Path to the input AOI file.
        output_dir: Directory where preview artifacts should be written.
        source_output_dir: Optional directory containing existing pipeline outputs.

    Returns:
        Dictionary describing the generated preview artifacts.
    """
    preview_dir = _normalize_geojson_path(output_dir)
    preview_layers_dir = os.path.join(preview_dir, VIEWER_LAYERS_DIR_NAME)
    source_dir = _normalize_geojson_path(source_output_dir or output_dir)
    _ensure_dir(preview_layers_dir)

    normalized_aoi_path, aoi_gdf, was_polygonized = normalize_aoi_path(
        aoi_path,
        os.path.join(preview_dir, "aoi"),
    )
    normalized_aoi_path = os.path.abspath(normalized_aoi_path)

    aoi_geojson_path = os.path.join(preview_dir, VIEWER_AOI_GEOJSON_NAME)
    aoi_summary = _write_geojson(aoi_gdf, aoi_geojson_path)
    aoi_bounds_path = os.path.join(preview_dir, VIEWER_AOI_BOUNDS_NAME)
    aoi_bounds = _build_aoi_bounds(aoi_gdf)
    aoi_bounds.update(
        {
            "normalized_path": normalized_aoi_path,
            "was_polygonized": was_polygonized,
            "geojson_path": aoi_summary["path"],
        }
    )
    with open(aoi_bounds_path, "w", encoding="utf-8") as f:
        json.dump(aoi_bounds, f, indent=2)

    manifest = _lookup_pipeline_manifest(source_dir)
    analysis_results = _lookup_analysis_summary(source_dir)

    layer_entries = []
    for spec in VIEWER_LAYER_SPECS:
        layer_entries.append(
            _build_layer_entry(spec, source_dir, preview_layers_dir, manifest, analysis_results, aoi_summary)
        )

    viewer_manifest = {
        "version": "1.0",
        "generated": _utc_now(),
        "preview_dir": preview_dir,
        "source_output_dir": source_dir,
        "aoi": {
            "geojson_path": _to_manifest_relative_path(preview_dir, aoi_summary["path"]),
            "bounds_path": _to_manifest_relative_path(preview_dir, aoi_bounds_path),
            "normalized_path": normalized_aoi_path,
            "was_polygonized": was_polygonized,
            "legend_items": _build_legend_items(VIEWER_LAYER_SPECS[0]),
            "summary": aoi_bounds,
        },
        "layers": layer_entries,
    }

    viewer_manifest_path = os.path.join(preview_dir, VIEWER_MANIFEST_NAME)
    with open(viewer_manifest_path, "w", encoding="utf-8") as f:
        json.dump(viewer_manifest, f, indent=2)

    return {
        "preview_dir": preview_dir,
        "viewer_manifest_path": viewer_manifest_path,
        "aoi_geojson_path": aoi_geojson_path,
        "aoi_bounds_path": aoi_bounds_path,
        "normalized_aoi_path": normalized_aoi_path,
        "was_polygonized": was_polygonized,
        "layers": layer_entries,
    }
