#!/usr/bin/env python3
"""
Fetch BLM PLSS section data for an AOI.

Downloads Public Land Survey System sections that intersect the AOI.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.services.plss import get_plss_from_file, export_plss_shapefile


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Download BLM PLSS section data for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_dir", help="Output directory for downloaded data")
    parser.add_argument("--state", help="Two-letter state code (auto-detected if not provided)")

    args = parser.parse_args()

    print(f"Fetching PLSS data for: {args.aoi_file}")
    print(f"Output directory: {args.output_dir}")

    # Get PLSS section information
    sections = get_plss_from_file(args.aoi_file, state=args.state)

    # Export shapefile
    os.makedirs(args.output_dir, exist_ok=True)
    output_path = os.path.join(args.output_dir, "plss_sections.shp")

    if sections:
        shapefile_path = export_plss_shapefile(
            args.aoi_file,
            output_path,
            state=args.state
        )
    else:
        shapefile_path = None

    result = {
        "sections": sections,
        "section_count": len(sections),
        "shapefile_path": shapefile_path
    }

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if sections else 1


if __name__ == "__main__":
    sys.exit(main())
