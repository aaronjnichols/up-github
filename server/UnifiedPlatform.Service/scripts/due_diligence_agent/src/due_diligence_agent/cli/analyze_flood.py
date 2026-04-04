#!/usr/bin/env python3
"""
Analyze FEMA flood hazard data for an AOI.

Calculates SFHA coverage, floodway presence, and zone breakdown.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.analyzers.flood_analyzer import analyze_flood_hazards


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Analyze FEMA flood hazard data for an AOI"
    )
    parser.add_argument("flood_zones_file", help="Path to FEMA flood zones shapefile")
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("--bfe-file", help="Optional path to base flood elevations shapefile")
    parser.add_argument("--firm-file", help="Optional path to FIRM panels shapefile")

    args = parser.parse_args()

    print(f"Analyzing flood hazards for: {args.aoi_file}")
    print(f"Flood zones file: {args.flood_zones_file}")

    # Build fema_data_paths dict
    fema_data_paths = {
        "Flood Hazard Zones": args.flood_zones_file
    }
    if args.bfe_file:
        fema_data_paths["Base Flood Elevations"] = args.bfe_file
    if args.firm_file:
        fema_data_paths["FIRM Panels"] = args.firm_file

    result = analyze_flood_hazards(
        aoi_path=args.aoi_file,
        fema_data_paths=fema_data_paths
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if result.get("summary") else 1


if __name__ == "__main__":
    sys.exit(main())
