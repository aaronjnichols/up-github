"""USGS DEM orchestration entry point."""

import os
from typing import Any, Dict, List, Tuple

from ...utils.geo import _build_esri_polygon
from .._registry import register_dataset
from .download import _append_feet_suffix


@register_dataset(
    id="USGS_TOPO",
    name="USGS DEM",
    description="Download USGS 3DEP elevation data and create DEM mosaic",
    default_enabled=True,
    options=[
        {
            "name": "INCLUDE_LAZ",
            "type": "bool",
            "default": False,
            "description": "Also download LAZ point cloud files",
        },
        {
            "name": "CLIP_TO_AOI",
            "type": "bool",
            "default": True,
            "description": "Clip mosaic to AOI boundary",
        },
        {
            "name": "REPROJECT_MIXED_CRS",
            "type": "bool",
            "default": True,
            "description": "Reproject mixed CRS tiles to a common CRS",
        },
    ],
    result_keys=["dem_data"],
)
def download_usgs_dem(
    aoi_path: str,
    output_dir: str,
    mosaic_name: str = "opr_dem_mosaic.tif",
    clip_to_aoi: bool = True,
    include_laz: bool = False,
    reproject_mixed_crs: bool = True,
) -> Dict[str, Any]:
    """
    Download USGS OPR DEMs and create mosaic for a given AOI.

    Args:
        aoi_path: Path to AOI file (Shapefile, GeoJSON, etc.).
        output_dir: Output directory for tiles and mosaic.
        mosaic_name: Name for mosaic file (default: opr_dem_mosaic.tif).
            The output name will include a _feet suffix.
        clip_to_aoi: Whether to clip mosaic to AOI bounds.
        include_laz: Whether to also download LAZ point cloud files.
        reproject_mixed_crs: Whether to reproject mixed CRS tiles to a common CRS.

    Returns:
        Dictionary with results including tile info and mosaic stats.
        If include_laz=True, also includes laz_tiles, laz_folder, and
        laz_manifest_path.

    Raises:
        ValueError: If no workunits or tiles are found for the AOI.
        RuntimeError: If the USGS API is unreachable.
    """
    from . import (
        _create_mosaic,
        _download_tiles,
        _filter_tiles_by_aoi,
        _get_tile_urls_from_workunit,
        _query_3dep_index,
        _write_manifest,
        validate_aoi,
    )

    print(f"Starting USGS DEM download for: {aoi_path}")

    # Create output directories
    tiles_folder = os.path.join(output_dir, "tiles")
    os.makedirs(tiles_folder, exist_ok=True)

    mosaic_name = _append_feet_suffix(mosaic_name)
    mosaic_path = os.path.join(output_dir, mosaic_name)
    manifest_path = os.path.join(tiles_folder, "manifest.csv")

    print(f"Output folder: {output_dir}")
    print(f"Tiles folder: {tiles_folder}")
    print(f"Mosaic output: {mosaic_path}")

    # Step 1: Load and validate AOI
    print("\n--- Step 1: Loading AOI ---")
    aoi_gdf = validate_aoi(aoi_path)
    geom = aoi_gdf.geometry.union_all()
    esri_geom = _build_esri_polygon(geom)
    bounds = aoi_gdf.total_bounds
    print(
        f"AOI bounds (WGS84): {bounds[0]:.6f}, {bounds[1]:.6f}, "
        f"{bounds[2]:.6f}, {bounds[3]:.6f}"
    )

    # Step 2: Query 3DEP Index
    print("\n--- Step 2: Querying USGS 3DEP Index ---")
    workunits = _query_3dep_index(esri_geom)

    if not workunits:
        raise ValueError("No OPR workunits found for this AOI")

    # Step 3: Get and filter tiles
    print("\n--- Step 3: Filtering tiles by AOI ---")

    all_tiles = []
    workunit_tile_info: Dict[str, List[Dict[str, Any]]] = {}
    workunit_dem_urls: Dict[str, List[str]] = {}
    workunits_by_key: Dict[Tuple[str, str], Dict[str, Any]] = {}

    for wu in workunits:
        print(f"\nProcessing workunit: {wu['workunit']}")
        print(f"  Project: {wu['project']}")
        print(f"  GSD: {wu['dem_gsd_meters']}m")

        tile_urls = _get_tile_urls_from_workunit(wu)
        print(f"  Total tiles in workunit: {len(tile_urls)}")

        filtered_urls, tile_infos = _filter_tiles_by_aoi(
            tile_urls, aoi_gdf, return_tile_info=True
        )
        print(f"  Tiles intersecting AOI: {len(filtered_urls)}")
        workunit_tile_info[wu["workunit"]] = tile_infos
        workunit_dem_urls[wu["workunit"]] = filtered_urls
        if wu.get("project") and wu.get("workunit"):
            workunits_by_key[(wu["project"], wu["workunit"])] = wu

        for url in filtered_urls:
            all_tiles.append(
                {
                    "workunit": wu["workunit"],
                    "project": wu["project"],
                    "ql": wu["ql"],
                    "dem_gsd_meters": wu["dem_gsd_meters"],
                    "url": url,
                    "metadata_link": wu["metadata_link"],
                }
            )

    if not all_tiles:
        raise ValueError("No tiles intersect the AOI")

    print(f"\nTotal tiles to download: {len(all_tiles)}")

    # Step 4: Download tiles
    print("\n--- Step 4: Downloading tiles ---")
    results = _download_tiles(all_tiles, tiles_folder)

    # Step 5: Write manifest
    print("\n--- Step 5: Writing manifest ---")
    _write_manifest(results, manifest_path)

    # Step 6: Create mosaic
    print("\n--- Step 6: Creating mosaic ---")
    mosaic_stats = _create_mosaic(
        results,
        mosaic_path,
        aoi_gdf if clip_to_aoi else None,
        clip_to_aoi,
        reproject_mixed_crs=reproject_mixed_crs,
    )

    # Build result dictionary
    result = {
        "tiles": results,
        "mosaic": mosaic_stats,
        "tiles_folder": tiles_folder,
        "mosaic_path": mosaic_path,
        "manifest_path": manifest_path,
    }

    # Step 7: Download LAZ point cloud files (optional)
    if include_laz:
        print("\n--- Step 7: Downloading LAZ point clouds ---")

        laz_folder = os.path.join(output_dir, "laz_tiles")
        os.makedirs(laz_folder, exist_ok=True)
        laz_manifest_path = os.path.join(laz_folder, "manifest.csv")

        from .laz_collection import _collect_laz_tiles

        all_laz_tiles = _collect_laz_tiles(
            workunits,
            workunits_by_key,
            workunit_dem_urls,
            workunit_tile_info,
            aoi_gdf,
            _filter_tiles_by_aoi,
            _get_tile_urls_from_workunit,
        )

        if all_laz_tiles:
            print(f"\nTotal LAZ files to download: {len(all_laz_tiles)}")
            laz_results = _download_tiles(all_laz_tiles, laz_folder)
            _write_manifest(laz_results, laz_manifest_path)

            result["laz_tiles"] = laz_results
            result["laz_folder"] = laz_folder
            result["laz_manifest_path"] = laz_manifest_path

            print("\nLAZ download complete!")
            print(f"  LAZ files: {len(laz_results)} files in {laz_folder}")
        else:
            print("\nNo LAZ files found for the AOI workunits")
            result["laz_tiles"] = []
            result["laz_folder"] = laz_folder
            result["laz_manifest_path"] = None

    # Final summary
    print("\nProcessing complete!")
    print(f"  DEM Tiles: {len(results)} files in {tiles_folder}")
    print(f"  Mosaic: {mosaic_path}")
    print(f"  Manifest: {manifest_path}")
    if include_laz and result.get("laz_tiles"):
        print(f"  LAZ Tiles: {len(result['laz_tiles'])} files in {result['laz_folder']}")

    return result