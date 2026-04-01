#!/usr/bin/env python3
"""
Fetch NOAA Atlas 14 precipitation frequency data for an AOI.

Downloads IDF/DDF curves and generates Excel workbook with charts.
"""

import argparse
import json
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.services.noaa_atlas14 import download_noaa_atlas14


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Download NOAA Atlas 14 precipitation data for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_dir", help="Output directory for downloaded data")
    parser.add_argument("--no-excel", action="store_true", help="Skip Excel generation")
    parser.add_argument("--no-pdf", action="store_true", help="Skip PDF generation")

    args = parser.parse_args()

    print(f"Fetching NOAA Atlas 14 data for: {args.aoi_file}")
    print(f"Output directory: {args.output_dir}")

    result = download_noaa_atlas14(
        aoi_path=args.aoi_file,
        output_dir=args.output_dir,
        generate_excel=not args.no_excel,
        generate_pdf=not args.no_pdf
    )

    # Output result as JSON for Claude to parse
    print("\n--- RESULT ---")
    print(json.dumps(result, indent=2, default=str))

    return 0 if result.get("excel_path") or result.get("quantiles") else 1


if __name__ == "__main__":
    sys.exit(main())
