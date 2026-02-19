import json
import os
import time
from pathlib import Path
from typing import Any, Dict, List, Optional

import geopandas as gpd
import requests
from shapely.geometry.base import BaseGeometry
from shapely.ops import unary_union

from ..utils.geo import _build_esri_polygon, _load_wgs84_geometry
from ._registry import register_dataset

# Constants
FEMA_NFHL_URL = "https://hazards.fema.gov/arcgis/rest/services/public/NFHL/MapServer"
MSC_DOWNLOAD_URL = "https://msc.fema.gov/portal/downloadProduct?productID="

LAYER_IDS = {
    "NFHL Availability": 0,
    "LOMRs": 1,
    "FIRM Panels": 3,
    "Base Index": 4,
    "PLSS": 5,
    "Topographic Low Confidence Areas": 6,
    "River Mile Markers": 7,
    "Datum Conversion Points": 8,
    "Coastal Gages": 9,
    "Gages": 10,
    "Nodes": 11,
    "High Water Marks": 12,
    "Station Start Points": 13,
    "Cross-Sections": 14,
    "Coastal Transects": 15,
    "Base Flood Elevations": 16,
    "Profile Baselines": 17,
    "Transect Baselines": 18,
    "Limit of Moderate Wave Action": 19,
    "Water Lines": 20,
    "Political Jurisdictions": 22,
    "Levees": 23,
    "General Structures": 24,
    "Primary Frontal Dunes": 25,
    "Hydrologic Reaches": 26,
    "Flood Hazard Boundaries": 27,
    "Flood Hazard Zones": 28,
    "Seclusion Boundaries": 29,
    "Alluvial Fans": 30,
    "Subbasins": 31,
    "Water Areas": 32,
    "LOMAs": 34,
}


# Default layers to download if none specified
DEFAULT_LAYERS = [
    "Flood Hazard Zones",
    "Flood Hazard Boundaries",
    "Base Flood Elevations",
    "FIRM Panels",
]


def _download_layer(
    esri_geom: Dict,
    layer_id: int,
    output_path: Path,
    output_format: str,
    clip_geom: Optional[BaseGeometry] = None
) -> Optional[str]:
    """
    Download a single layer from FEMA NFHL MapServer for a given geometry.

    If clip_geom is provided, the result is clipped to that geometry
    before saving.
    """
    url = f"{FEMA_NFHL_URL}/{layer_id}/query"
    params = {
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": "*",
        "returnGeometry": "true",
        "f": "geojson",
    }

    try:
        response = requests.post(url, data=params, timeout=120)
        response.raise_for_status()
        data = response.json()
    except Exception as e:
        print(f"Error querying FEMA layer {layer_id}: {e}")
        return None

    if "features" not in data or not data["features"]:
        print(f"No features found for layer {layer_id}")
        return None

    # Convert to GeoDataFrame
    try:
        gdf = gpd.GeoDataFrame.from_features(data["features"], crs="EPSG:4326")
    except Exception as e:
        print(f"Error converting features to GeoDataFrame: {e}")
        return None

    # Clip to provided geometry (e.g., FIRM panels union)
    if clip_geom is not None:
        try:
            clip_mask = gpd.GeoSeries([clip_geom], crs=gdf.crs)
            gdf = gpd.clip(gdf, clip_mask)
            gdf = _normalize_mixed_geometries(gdf)
        except Exception as e:
            print(f"Error clipping FEMA layer {layer_id}: {e}")
            return None
        if gdf.empty:
            print(f"No features left after clipping FEMA layer {layer_id}")
            return None

    # Save
    output_path.parent.mkdir(parents=True, exist_ok=True)
    
    if output_format == "gpkg":
        gdf.to_file(output_path, driver="GPKG")
    else:
        gdf.to_file(output_path, driver="ESRI Shapefile")

    return str(output_path)


def _geom_group(geom_type: str) -> Optional[str]:
    """Map geometry type to a coarse group."""
    if geom_type in ("Polygon", "MultiPolygon"):
        return "polygon"
    if geom_type in ("LineString", "MultiLineString"):
        return "line"
    if geom_type in ("Point", "MultiPoint"):
        return "point"
    return None


def _extract_group_geometry(geom: BaseGeometry, group: str) -> Optional[BaseGeometry]:
    """Extract geometry of the requested group from possibly mixed geometry."""
    if geom is None or geom.is_empty:
        return None

    geom_type = geom.geom_type
    if group == "polygon":
        if geom_type in ("Polygon", "MultiPolygon"):
            return geom
    elif group == "line":
        if geom_type in ("LineString", "MultiLineString"):
            return geom
    elif group == "point":
        if geom_type in ("Point", "MultiPoint"):
            return geom

    if geom_type != "GeometryCollection":
        return None

    parts = []
    for part in geom.geoms:
        part_type = part.geom_type
        if group == "polygon" and part_type in ("Polygon", "MultiPolygon"):
            parts.append(part)
        elif group == "line" and part_type in ("LineString", "MultiLineString"):
            parts.append(part)
        elif group == "point" and part_type in ("Point", "MultiPoint"):
            parts.append(part)

    if not parts:
        return None

    return unary_union(parts)


def _normalize_mixed_geometries(gdf: gpd.GeoDataFrame) -> gpd.GeoDataFrame:
    """
    Normalize mixed geometries by keeping only the dominant geometry group.

    This avoids shapefile write errors after clipping operations that
    can introduce GeometryCollections or stray point/line artifacts.
    """
    if gdf.empty:
        return gdf

    geom_types = gdf.geometry.geom_type
    groups = geom_types.map(_geom_group)
    if groups.isna().all():
        return gdf

    dominant_group = groups.value_counts().idxmax()
    normalized = gdf.copy()
    normalized.geometry = normalized.geometry.apply(
        lambda geom: _extract_group_geometry(geom, dominant_group)
    )

    normalized = normalized[~normalized.geometry.isna()]
    normalized = normalized[~normalized.geometry.is_empty]
    return normalized


def _query_firm_panels(esri_geom: Dict) -> Optional[gpd.GeoDataFrame]:
    """
    Query FIRM panels intersecting the geometry.

    Args:
        esri_geom: Esri polygon dict for the query geometry

    Returns:
        GeoDataFrame of FIRM panels, or None if query fails/empty.
    """
    url = f"{FEMA_NFHL_URL}/{LAYER_IDS['FIRM Panels']}/query"
    params = {
        "geometry": json.dumps(esri_geom),
        "geometryType": "esriGeometryPolygon",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": "*",
        "returnGeometry": "true",
        "f": "geojson",
    }

    try:
        response = requests.post(url, data=params, timeout=120)
        response.raise_for_status()
        data = response.json()
    except Exception as e:
        print(f"Warning: FIRM panel query failed: {e}")
        return None

    if "features" not in data or not data["features"]:
        return None

    return gpd.GeoDataFrame.from_features(data["features"], crs="EPSG:4326")


def _union_firm_panels(firm_gdf: gpd.GeoDataFrame) -> BaseGeometry:
    """
    Union FIRM panel geometries into a single geometry.

    Args:
        firm_gdf: GeoDataFrame of FIRM panels

    Returns:
        Unioned geometry in WGS84
    """
    return firm_gdf.geometry.union_all()


@register_dataset(
    id="FEMA_NFHL",
    name="FEMA Flood Zones",
    description="Download FEMA NFHL flood hazard zones, base flood elevations, and FIRM panel boundaries",
    default_enabled=True,
    options=[
        {
            "name": "FEMA_LAYERS",
            "type": "list",
            "default": None,
            "description": "Select specific layers to download (None = defaults)",
            "choices": sorted(list(LAYER_IDS.keys()))
        },
        {
            "name": "FEMA_FIRM",
            "type": "bool",
            "default": True,
            "description": "Download FEMA FIRM panel PDF maps"
        }
    ],
    result_keys=["fema_files", "firm_pdfs"]
)
def download_fema_data(
    aoi_path: str,
    output_dir: str,
    layers: Optional[List[str]] = None,
    output_format: str = "shp"
) -> Dict[str, str]:
    """
    Download FEMA NFHL data for a given AOI.

    Flood zones are queried using the extent of FIRM panels that intersect
    the AOI, ensuring complete flood zone coverage without visual gaps.
    Flood Hazard Zones, Flood Hazard Boundaries, and Base Flood Elevations
    are then clipped to the FIRM panel union (when available).
    Other layers are queried using the AOI directly.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, etc.)
        output_dir: Directory to save the downloaded data
        layers: Optional list of specific layers to download.
                Defaults to DEFAULT_LAYERS if None.
        output_format: Output format, 'shp' or 'gpkg'.

    Returns:
        Dict mapping layer names to their output file paths.
    """
    aoi_geom = _load_wgs84_geometry(aoi_path)
    aoi_esri_geom = _build_esri_polygon(aoi_geom)

    out_dir = Path(output_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    if layers is None:
        layers = DEFAULT_LAYERS

    # Phase 1: Query FIRM panels to determine flood zone query extent
    firm_gdf = None
    panel_extent = None
    flood_query_geom = aoi_esri_geom  # Default fallback

    # Check if we need the panel extent (if any "panel-dependent" layer is requested)
    panel_dependent_layers = {
        "Flood Hazard Zones",
        "Flood Hazard Boundaries",
        "Base Flood Elevations",
    }
    
    if any(l in layers for l in panel_dependent_layers):
        print("Querying FIRM panels for flood zone extent...")
        firm_gdf = _query_firm_panels(aoi_esri_geom)

        if firm_gdf is not None and not firm_gdf.empty:
            print(f"  Found {len(firm_gdf)} FIRM panel(s), using panel extent for flood zones")
            panel_extent = _union_firm_panels(firm_gdf)
            flood_query_geom = _build_esri_polygon(panel_extent)
        else:
            print("  No FIRM panels found, using AOI extent for flood zones")

    # Phase 2: Download each layer
    results = {}

    for layer_name in layers:
        if layer_name not in LAYER_IDS:
            print(f"Warning: Unknown layer '{layer_name}'. Skipping.")
            continue

        layer_id = LAYER_IDS[layer_name]
        safe_name = layer_name.replace(" ", "_").lower()
        filename = f"{safe_name}.{'gpkg' if output_format == 'gpkg' else 'shp'}"
        file_path = out_dir / filename

        # Use cached FIRM panels if available (avoid re-query)
        if layer_name == "FIRM Panels" and firm_gdf is not None:
            print(f"Saving {layer_name} (from cache)...")
            file_path.parent.mkdir(parents=True, exist_ok=True)
            driver = "GPKG" if output_format == "gpkg" else "ESRI Shapefile"
            firm_gdf.to_file(file_path, driver=driver)
            results[layer_name] = str(file_path)
            print(f"Saved to {file_path}")
            continue

        # Determine query geometry: use panel extent for flood zones/boundaries, AOI for others
        if layer_name in panel_dependent_layers:
            query_geom = flood_query_geom
        else:
            query_geom = aoi_esri_geom

        print(f"Downloading {layer_name}...")
        clip_geom = panel_extent if (layer_name in panel_dependent_layers and panel_extent is not None) else None
        saved_path = _download_layer(query_geom, layer_id, file_path, output_format, clip_geom=clip_geom)
        if saved_path:
            results[layer_name] = saved_path
            print(f"Saved to {saved_path}")

    return results


def _download_firm_panel(
    panel_id: str, output_dir: str, timeout: int = 120
) -> Optional[str]:
    """
    Download a single FIRM panel from FEMA MSC.

    FEMA MSC typically returns a ZIP file containing the FIRM map image.

    Args:
        panel_id: FIRM panel ID (e.g., "04013C0795L")
        output_dir: Directory to save downloaded files
        timeout: Request timeout in seconds

    Returns:
        Path to downloaded file (PDF, PNG, or ZIP) or None if failed.
    """
    import zipfile
    import io

    # Check for existing files (could be PDF, PNG, or ZIP)
    for ext in [".pdf", ".png", ".zip"]:
        existing = os.path.join(output_dir, f"FIRM_{panel_id}{ext}")
        if os.path.exists(existing):
            print(f"    Panel {panel_id} already downloaded, skipping")
            return existing

    url = MSC_DOWNLOAD_URL + panel_id

    try:
        response = requests.get(url, timeout=timeout, allow_redirects=True)
        response.raise_for_status()

        content_type = response.headers.get("Content-Type", "").lower()
        first_bytes = response.content[:4] if response.content else b""

        # Handle ZIP file (most common)
        if "zip" in content_type or first_bytes == b"PK\x03\x04":
            try:
                zip_buffer = io.BytesIO(response.content)
                with zipfile.ZipFile(zip_buffer, 'r') as zf:
                    # Extract all files
                    extracted_files = []
                    for name in zf.namelist():
                        # Save with FIRM_ prefix
                        ext = os.path.splitext(name)[1]
                        out_name = f"FIRM_{panel_id}{ext}"
                        out_path = os.path.join(output_dir, out_name)
                        with open(out_path, 'wb') as f:
                            f.write(zf.read(name))
                        extracted_files.append(out_path)

                    # Return the first extracted file (usually PDF or PNG)
                    if extracted_files:
                        return extracted_files[0]
            except zipfile.BadZipFile:
                print(f"    Warning: Panel {panel_id} returned invalid ZIP")
                return None

        # Handle direct PDF
        elif "pdf" in content_type or first_bytes == b"%PDF":
            output_path = os.path.join(output_dir, f"FIRM_{panel_id}.pdf")
            with open(output_path, "wb") as f:
                f.write(response.content)
            return output_path

        # Handle direct PNG/image
        elif "image" in content_type or first_bytes == b"\x89PNG":
            output_path = os.path.join(output_dir, f"FIRM_{panel_id}.png")
            with open(output_path, "wb") as f:
                f.write(response.content)
            return output_path

        else:
            # Save as generic file for inspection
            print(f"    Warning: Panel {panel_id} returned unknown content type: {content_type}")
            output_path = os.path.join(output_dir, f"FIRM_{panel_id}.dat")
            with open(output_path, "wb") as f:
                f.write(response.content)
            return output_path

    except requests.exceptions.Timeout:
        print(f"    Timeout downloading panel {panel_id}")
        return None
    except requests.exceptions.RequestException as e:
        print(f"    Error downloading panel {panel_id}: {e}")
        return None


def _extract_panel_ids(firm_gdf: gpd.GeoDataFrame) -> List[Dict[str, Any]]:
    """
    Extract unique panel IDs and metadata from FIRM Panels GeoDataFrame.

    Args:
        firm_gdf: GeoDataFrame from FEMA FIRM Panels layer

    Returns:
        List of dicts with panel_id and metadata
    """
    panels = []
    seen = set()

    # Find the panel ID column (case-insensitive)
    # Priority order: FIRM_PAN is the full panel number for downloads
    panel_col = None
    for col in firm_gdf.columns:
        col_upper = col.upper()
        if col_upper == "FIRM_PAN":
            panel_col = col
            break

    # Fallback to other possible columns
    if panel_col is None:
        for col in firm_gdf.columns:
            col_upper = col.upper()
            if col_upper in ("PANEL_ID", "FIRM_ID"):
                panel_col = col
                break

    if panel_col is None:
        print("Warning: Could not find FIRM panel ID column")
        return panels

    # Also look for effective date column
    eff_date_col = None
    for col in firm_gdf.columns:
        if col.upper() in ("EFF_DATE", "EFFECTIVE_DATE"):
            eff_date_col = col
            break

    for _, row in firm_gdf.iterrows():
        panel_id = row.get(panel_col)
        if panel_id and str(panel_id) not in seen:
            seen.add(str(panel_id))
            panel_info = {
                "panel_id": str(panel_id),
            }
            if eff_date_col:
                panel_info["effective_date"] = str(row.get(eff_date_col, ""))
            panels.append(panel_info)

    return panels


def download_firm_pdfs(
    aoi_path: str,
    output_dir: str,
    firm_panels_path: Optional[str] = None
) -> Dict[str, Any]:
    """
    Download FIRM panel PDFs for panels intersecting the AOI.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, etc.)
        output_dir: Directory to save downloaded PDFs
        firm_panels_path: Optional path to pre-downloaded FIRM Panels shapefile.
                         If None, queries FEMA API directly.

    Returns:
        Dictionary containing:
        - pdf_paths: List of paths to downloaded PDFs
        - panel_ids: List of all FIRM panel IDs found
        - failed_downloads: List of panel IDs that failed to download
        - panel_count: Total number of panels found
        - panel_metadata: List of dicts with panel info
    """
    # 1. Get FIRM panel data (from file or query API)
    if firm_panels_path and os.path.exists(firm_panels_path):
        print("  Loading FIRM panels from existing file...")
        firm_gdf = gpd.read_file(firm_panels_path)
    else:
        print("  Querying FEMA for FIRM panels...")
        aoi_geom = _load_wgs84_geometry(aoi_path)
        esri_geom = _build_esri_polygon(aoi_geom)

        url = f"{FEMA_NFHL_URL}/{LAYER_IDS['FIRM Panels']}/query"
        params = {
            "geometry": json.dumps(esri_geom),
            "geometryType": "esriGeometryPolygon",
            "inSR": "4326",
            "spatialRel": "esriSpatialRelIntersects",
            "outFields": "*",
            "returnGeometry": "true",
            "f": "geojson",
        }

        try:
            response = requests.post(url, data=params, timeout=120)
            response.raise_for_status()
            data = response.json()
        except Exception as e:
            print(f"  Error querying FEMA for FIRM panels: {e}")
            return {
                "pdf_paths": [],
                "panel_ids": [],
                "failed_downloads": [],
                "panel_count": 0,
                "panel_metadata": [],
            }

        if "features" not in data or not data["features"]:
            print("  No FIRM panels found for AOI")
            return {
                "pdf_paths": [],
                "panel_ids": [],
                "failed_downloads": [],
                "panel_count": 0,
                "panel_metadata": [],
            }

        firm_gdf = gpd.GeoDataFrame.from_features(data["features"], crs="EPSG:4326")

    # 2. Extract panel IDs
    panel_metadata = _extract_panel_ids(firm_gdf)
    panel_ids = [p["panel_id"] for p in panel_metadata]

    if not panel_ids:
        print("  No panel IDs found")
        return {
            "pdf_paths": [],
            "panel_ids": [],
            "failed_downloads": [],
            "panel_count": 0,
            "panel_metadata": [],
        }

    print(f"  Found {len(panel_ids)} FIRM panel(s): {', '.join(panel_ids)}")

    # 3. Create output directory for PDFs
    pdf_dir = os.path.join(output_dir, "firm_pdfs")
    os.makedirs(pdf_dir, exist_ok=True)

    # 4. Download each PDF with rate limiting
    pdf_paths = []
    failed_downloads = []

    for i, panel_id in enumerate(panel_ids):
        print(f"  Downloading FIRM panel {panel_id} ({i + 1}/{len(panel_ids)})...")

        path = _download_firm_panel(panel_id, pdf_dir)
        if path:
            pdf_paths.append(path)
            print(f"    Saved to {path}")
        else:
            failed_downloads.append(panel_id)

        # Rate limiting - wait between downloads (FEMA may throttle)
        if i < len(panel_ids) - 1:
            time.sleep(2.0)

    return {
        "pdf_paths": pdf_paths,
        "panel_ids": panel_ids,
        "failed_downloads": failed_downloads,
        "panel_count": len(panel_ids),
        "panel_metadata": panel_metadata,
    }
