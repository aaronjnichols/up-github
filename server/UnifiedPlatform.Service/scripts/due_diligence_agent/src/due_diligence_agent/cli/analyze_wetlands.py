#!/usr/bin/env python3
"""
Analyze NWI wetland data for an AOI.

Calculates wetland type breakdown and acreage.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

import geopandas as gpd
from due_diligence_agent.analyzers.wetlands_analyzer import analyze_wetlands


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Analyze NWI wetland data for an AOI"
    )
    parser.add_argument("wetlands_file", help="Path to NWI wetlands file (GeoPackage or Shapefile)")
    parser.add_argument("aoi_file", help="Path to AOI file (Shapefile, GeoJSON, or GeoPackage)")

    args = parser.parse_args()

    print(f"Analyzing wetlands for: {args.aoi_file}")
    print(f"Wetlands file: {args.wetlands_file}")

    # Load the AOI
    aoi_gdf = gpd.read_file(args.aoi_file)
    if aoi_gdf.crs != "EPSG:4326":
        aoi_gdf = aoi_gdf.to_crs("EPSG:4326")

    result = analyze_wetlands(
        wetlands_path=args.wetlands_file,
        aoi_gdf=aoi_gdf
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if result.get("summary") else 1


if __name__ == "__main__":
    sys.exit(main())
