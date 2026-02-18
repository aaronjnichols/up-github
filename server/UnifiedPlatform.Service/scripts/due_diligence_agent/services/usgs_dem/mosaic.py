"""Mosaic creation for USGS DEM tiles."""

import os
import tempfile
from collections import defaultdict
from typing import Any, Dict, List, Optional

import geopandas as gpd
import rasterio
from pyproj import CRS
from rasterio.enums import Resampling
from rasterio.mask import mask as rasterio_mask
from rasterio.merge import merge
from rasterio.vrt import WarpedVRT

from .constants import _METERS_TO_FEET


def _create_mosaic(
    results: List[Dict],
    mosaic_path: str,
    aoi_gdf: Optional[gpd.GeoDataFrame] = None,
    clip_to_aoi: bool = True,
    compress: str = "lzw",
    reproject_mixed_crs: bool = True,
) -> Dict[str, Any]:
    """
    Create mosaic from tiles with highest-resolution priority.
    Mosaic elevation values are converted from meters to feet.

    Args:
        results: List of tile result dictionaries.
        mosaic_path: Output mosaic path.
        aoi_gdf: AOI GeoDataFrame for clipping (optional).
        clip_to_aoi: Whether to clip mosaic to AOI bounds.
        compress: Compression method ('lzw', 'deflate', or None).
        reproject_mixed_crs: Whether to reproject tiles to the dominant CRS.

    Returns:
        Dictionary with mosaic statistics.

    Raises:
        ValueError: If no valid tiles are available to mosaic.
    """
    print("Creating mosaic with highest-resolution priority")

    # Group tiles by GSD
    tiles_by_gsd = defaultdict(list)
    for result in results:
        if result.get("local_path") and result.get("status") != "error":
            gsd = result.get("dem_gsd_meters")
            if gsd is None:
                # Fall back to raster resolution if metadata missing
                try:
                    with rasterio.open(result["local_path"]) as src:
                        gsd = float(abs(src.res[0]))
                except Exception:
                    gsd = float("inf")
            tiles_by_gsd[gsd].append(result["local_path"])

    if not tiles_by_gsd:
        raise ValueError("No valid tiles to mosaic")

    # Sort by GSD (smallest first = highest resolution)
    sorted_gsds = sorted(tiles_by_gsd.keys())

    print("Resolution priority order:")
    for gsd in sorted_gsds:
        print(f"  {gsd}m GSD: {len(tiles_by_gsd[gsd])} tiles")

    # Use highest resolution tiles
    print(f"Processing {sorted_gsds[0]}m resolution tiles...")
    tile_paths = tiles_by_gsd[sorted_gsds[0]]

    # Open all tiles
    src_files = []
    for path in tile_paths:
        try:
            src = rasterio.open(path)
        except Exception as exc:  # pylint: disable=broad-except
            print(f"  Warning: Could not open tile {path}: {exc}")
            continue
        if src.crs is None:
            print(f"  Warning: Tile missing CRS, skipping: {path}")
            src.close()
            continue
        src_files.append(src)

    if not src_files:
        raise ValueError("No valid tiles to mosaic")

    # Ensure a consistent CRS for merge; use the CRS with the most tiles
    sources_by_crs = defaultdict(list)
    for src in src_files:
        sources_by_crs[str(src.crs)].append(src)

    primary_crs = None
    merge_sources = []
    warp_sources = []
    if len(sources_by_crs) > 1:
        primary_crs = max(sources_by_crs.items(), key=lambda item: len(item[1]))[0]
        if reproject_mixed_crs:
            print(
                "Warning: Multiple CRS detected in tiles; "
                f"reprojecting to CRS with most tiles: {primary_crs}"
            )
            target_crs = CRS.from_user_input(primary_crs)
            for crs_key, sources in sources_by_crs.items():
                if crs_key == primary_crs:
                    merge_sources.extend(sources)
                else:
                    for src in sources:
                        vrt = WarpedVRT(
                            src,
                            crs=target_crs,
                            resampling=Resampling.bilinear,
                        )
                        merge_sources.append(vrt)
                        warp_sources.append(vrt)
        else:
            print(
                "Warning: Multiple CRS detected in tiles; "
                f"using CRS with most tiles: {primary_crs}"
            )
            for crs_key, sources in sources_by_crs.items():
                if crs_key != primary_crs:
                    for src in sources:
                        src.close()
            merge_sources = sources_by_crs[primary_crs]
    else:
        primary_crs = next(iter(sources_by_crs.keys()))
        merge_sources = src_files

    merge_bounds = None
    aoi_reprojected = None
    if clip_to_aoi and aoi_gdf is not None:
        # Merge only within AOI bounds to reduce memory footprint
        tile_crs = CRS.from_user_input(primary_crs)
        aoi_reprojected = aoi_gdf.to_crs(tile_crs)
        merge_bounds = tuple(aoi_reprojected.total_bounds)
        print(
            "Merging using AOI bounds: "
            f"{merge_bounds[0]:.2f}, {merge_bounds[1]:.2f}, "
            f"{merge_bounds[2]:.2f}, {merge_bounds[3]:.2f}"
        )

    print(f"Merging {len(merge_sources)} tiles...")

    # Merge tiles (bounded to AOI when requested)
    mosaic_array, mosaic_transform = merge(
        merge_sources, method="first", bounds=merge_bounds
    )

    # Get metadata from first tile
    src_meta = merge_sources[0].meta.copy()

    # Update metadata
    src_meta.update(
        {
            "driver": "GTiff",
            "height": mosaic_array.shape[1],
            "width": mosaic_array.shape[2],
            "transform": mosaic_transform,
            "compress": compress,
            "tiled": True,
            "blockxsize": 512,
            "blockysize": 512,
        }
    )

    # Clip to AOI if requested
    if clip_to_aoi and aoi_gdf is not None:
        print("Clipping to AOI bounds...")

        # Reproject AOI to tile CRS (if not already done)
        if aoi_reprojected is None:
            tile_crs = src_files[0].crs
            aoi_reprojected = aoi_gdf.to_crs(tile_crs)

        # Write temporary unclipped mosaic
        tmp_fd, tmp_path = tempfile.mkstemp(suffix=".tif")
        os.close(tmp_fd)

        try:
            with rasterio.open(tmp_path, "w", **src_meta) as tmp_dst:
                tmp_dst.write(mosaic_array)

            # Clip using rasterio.mask
            with rasterio.open(tmp_path) as src:
                clipped_array, clipped_transform = rasterio_mask(
                    src, aoi_reprojected.geometry, crop=True, nodata=src.nodata
                )

            # Update for clipped version
            mosaic_array = clipped_array
            mosaic_transform = clipped_transform
            src_meta.update(
                {
                    "height": mosaic_array.shape[1],
                    "width": mosaic_array.shape[2],
                    "transform": mosaic_transform,
                }
            )

            print(f"  Clipped mosaic: {mosaic_array.shape}")

        finally:
            # Clean up temp file
            if os.path.exists(tmp_path):
                os.unlink(tmp_path)

    # Convert elevations to feet (output remains in same CRS)
    print("Converting mosaic elevation values to feet...")
    nodata_val = src_meta.get("nodata")
    mosaic_array = mosaic_array.astype("float32", copy=False)
    mosaic_array *= _METERS_TO_FEET
    if nodata_val is not None:
        src_meta["nodata"] = float(nodata_val) * _METERS_TO_FEET
    src_meta["dtype"] = "float32"

    # Write final mosaic
    print(f"Writing mosaic to: {mosaic_path}")

    mosaic_dir = os.path.dirname(mosaic_path)
    if mosaic_dir:
        os.makedirs(mosaic_dir, exist_ok=True)

    with rasterio.open(mosaic_path, "w", **src_meta) as dst:
        dst.write(mosaic_array)

    # Close source files
    for vrt in warp_sources:
        vrt.close()
    for src in src_files:
        src.close()

    stats = {
        "output_path": mosaic_path,
        "shape": (mosaic_array.shape[2], mosaic_array.shape[1]),  # (width, height)
        "crs": str(src_meta["crs"]),
        "resolution": sorted_gsds[0],
        "file_size_mb": os.path.getsize(mosaic_path) / (1024 * 1024),
    }

    print("Mosaic complete!")
    print(f"  Output file: {mosaic_path}")
    print(f"  Dimensions: {stats['shape'][0]} x {stats['shape'][1]} pixels")
    print(f"  Resolution: {stats['resolution']}m (highest available)")
    print(f"  CRS: {stats['crs']}")
    print(f"  File size: {stats['file_size_mb']:.1f} MB")

    return stats
