#!/usr/bin/env python3
"""
Fetch USGS 3DEP elevation data for an AOI.

Downloads DEM GeoTIFF tiles and optionally LAZ point cloud data.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.services.usgs_dem import download_usgs_dem


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Download USGS 3DEP elevation data for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_dir", help="Output directory for downloaded data")
    parser.add_argument(
        "--include-laz",
        action="store_true",
        help="Also download LAZ point cloud files (can be large)"
    )

    args = parser.parse_args()

    print(f"Fetching USGS DEM data for: {args.aoi_file}")
    print(f"Output directory: {args.output_dir}")
    if args.include_laz:
        print("Including LAZ point cloud data")

    result = download_usgs_dem(
        aoi_path=args.aoi_file,
        output_dir=args.output_dir,
        include_laz=args.include_laz
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if result.get("dem_path") else 1


if __name__ == "__main__":
    sys.exit(main())
