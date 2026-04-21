#!/usr/bin/env python3
"""
Fetch FEMA NFHL flood data for an AOI.

Downloads flood hazard zones, base flood elevations, and FIRM panels.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.services.fema import download_fema_data


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Download FEMA NFHL flood data for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_dir", help="Output directory for downloaded data")
    parser.add_argument("--state", help="Two-letter state code (auto-detected if not provided)")

    args = parser.parse_args()

    print(f"Fetching FEMA data for: {args.aoi_file}")
    print(f"Output directory: {args.output_dir}")

    result = download_fema_data(
        aoi_path=args.aoi_file,
        output_dir=args.output_dir,
        state=args.state
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2))

    return 0 if result else 1


if __name__ == "__main__":
    sys.exit(main())
