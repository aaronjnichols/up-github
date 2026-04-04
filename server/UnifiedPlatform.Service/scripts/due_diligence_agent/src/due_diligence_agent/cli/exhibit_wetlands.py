#!/usr/bin/env python3
"""
Generate a wetlands exhibit for an AOI.

Creates a professional PDF map with wetland type-colored polygons.
"""

import argparse
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.visualizers.wetlands_exhibit import generate_wetlands_exhibit


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Generate a wetlands exhibit for an AOI"
    )
    parser.add_argument("wetlands_file", help="Path to NWI wetlands file (GeoPackage or Shapefile)")
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("output_pdf", help="Output PDF file path")
    parser.add_argument("--project-name", default="Site Analysis", help="Project name for title block")
    parser.add_argument("--project-number", default="", help="Project number for title block")
    parser.add_argument("--company-name", default="", help="Company name for title block")
    parser.add_argument("--drawn-by", default="", help="Drawn by initials")
    parser.add_argument("--logo-path", help="Path to company logo image")

    args = parser.parse_args()

    print(f"Generating wetlands exhibit for: {args.aoi_file}")
    print(f"Wetlands file: {args.wetlands_file}")
    print(f"Output: {args.output_pdf}")

    # Ensure output directory exists
    os.makedirs(os.path.dirname(os.path.abspath(args.output_pdf)), exist_ok=True)

    metadata = {
        "project_name": args.project_name,
        "project_no": args.project_number,
        "company_name": args.company_name,
        "drawn_by": args.drawn_by,
        "exhibit_name": "EXHIBIT - WETLANDS MAP",
    }

    generate_wetlands_exhibit(
        aoi_path=args.aoi_file,
        wetlands_path=args.wetlands_file,
        output_path=args.output_pdf,
        metadata=metadata,
        logo_path=args.logo_path,
    )

    print(f"\nWetlands exhibit saved to: {args.output_pdf}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
