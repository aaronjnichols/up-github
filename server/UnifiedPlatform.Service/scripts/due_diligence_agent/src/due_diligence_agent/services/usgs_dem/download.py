"""Tile download helpers for USGS DEM."""

import csv
import os
import time
from typing import Dict, List, Optional, Tuple

import requests
from tqdm import tqdm


def _append_feet_suffix(filename: str) -> str:
    """
    Ensure a filename includes a _feet suffix before extension.

    Args:
        filename: Output filename.

    Returns:
        Filename with _feet suffix.
    """
    base, ext = os.path.splitext(filename)
    if base.lower().endswith("_feet"):
        return filename
    return f"{base}_feet{ext}"


def _download_tile(url: str, output_dir: str) -> Tuple[Optional[str], str]:
    """
    Download a single tile.

    Args:
        url: Tile download URL.
        output_dir: Output directory.

    Returns:
        Tuple of (local_path, status) where status is 'downloaded', 'exists', or 'error'.
    """
    os.makedirs(output_dir, exist_ok=True)

    filename = url.split("/")[-1]
    output_path = os.path.join(output_dir, filename)

    # Skip if already exists and is valid (> 1MB)
    if os.path.exists(output_path) and os.path.getsize(output_path) > 1000000:
        return output_path, "exists"

    try:
        response = requests.get(url, stream=True, timeout=120)
        response.raise_for_status()

        total = int(response.headers.get("content-length", 0))
        tmp_path = output_path + ".part"

        with open(tmp_path, "wb") as f:
            with tqdm(
                total=total,
                unit="B",
                unit_scale=True,
                desc=f"  {filename}",
                leave=False,
            ) as pbar:
                for chunk in response.iter_content(chunk_size=1024 * 1024):
                    if chunk:
                        f.write(chunk)
                        pbar.update(len(chunk))

        os.replace(tmp_path, output_path)
        return output_path, "downloaded"

    except requests.exceptions.RequestException as e:
        print(f"  Error downloading {filename}: {e}")
        # Clean up partial file if exists
        tmp_path = output_path + ".part"
        if os.path.exists(tmp_path):
            try:
                os.remove(tmp_path)
            except OSError:
                pass
        return None, "error"


def _download_tiles(tiles: List[Dict], output_dir: str) -> List[Dict]:
    """
    Download all tiles.

    Args:
        tiles: List of tile metadata dictionaries.
        output_dir: Output directory.

    Returns:
        List of tile dictionaries with download status and local paths.
    """
    print(f"Downloading {len(tiles)} tiles to: {output_dir}")

    results = []

    for i, tile in enumerate(tiles, 1):
        url = tile["url"]
        filename = url.split("/")[-1]

        print(f"[{i}/{len(tiles)}] {filename}")

        local_path, status = _download_tile(url, output_dir)

        if status == "downloaded":
            size_mb = os.path.getsize(local_path) / (1024 * 1024)
            print(f"  Downloaded ({size_mb:.1f} MB)")
        elif status == "exists":
            print("  Already exists")

        results.append({**tile, "local_path": local_path, "status": status})

        time.sleep(0.1)

    return results


def _write_manifest(results: List[Dict], manifest_path: str) -> None:
    """
    Write manifest CSV.

    Args:
        results: List of tile result dictionaries.
        manifest_path: Output CSV path.
    """
    print(f"Writing manifest: {manifest_path}")

    manifest_dir = os.path.dirname(manifest_path)
    if manifest_dir:
        os.makedirs(manifest_dir, exist_ok=True)

    with open(manifest_path, "w", newline="", encoding="utf-8") as f:
        fieldnames = [
            "workunit",
            "project",
            "ql",
            "dem_gsd_meters",
            "url",
            "local_path",
            "metadata_link",
            "status",
        ]
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(results)

    print("  Manifest written")
