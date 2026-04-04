#!/usr/bin/env python3
"""
Fetch USFWS National Wetlands Inventory data for an AOI.

Downloads wetland polygons with Cowardin classification codes.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.services.nwi import download_nwi_data


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Download USFWS NWI wetland data for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_dir", help="Output directory for downloaded data")

    args = parser.parse_args()

    print(f"Fetching NWI wetland data for: {args.aoi_file}")
    print(f"Output directory: {args.output_dir}")

    result = download_nwi_data(
        aoi_path=args.aoi_file,
        output_dir=args.output_dir
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if result.get("wetlands_path") else 1


if __name__ == "__main__":
    sys.exit(main())
