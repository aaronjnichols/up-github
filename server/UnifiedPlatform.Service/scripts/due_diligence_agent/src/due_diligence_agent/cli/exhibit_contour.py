#!/usr/bin/env python3
"""
Generate a topographic map exhibit for an AOI.

Creates a professional PDF map with topographic contours from DEM data.
"""

import argparse
import sys
import os

# Add src to path for imports
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')))

from due_diligence_agent.visualizers.contour_exhibit import generate_contour_exhibit


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Generate a topographic map exhibit for an AOI"
    )
    parser.add_argument("aoi_file", help="Path to AOI file (zipped Shapefile, GeoJSON, KML, or GeoPackage)")
    parser.add_argument("dem_file", help="Path to DEM GeoTIFF file")
    parser.add_argument("output_pdf", help="Output PDF file path")
    parser.add_argument("--minor-interval", type=int, default=1,
                        help="Minor contour interval in feet (default: 1)")
    parser.add_argument("--index-interval", type=int, default=5,
                        help="Index contour interval in feet (default: 5)")
    parser.add_argument("--add-labels", action="store_true",
                        help="Add elevation labels to index contours")
    parser.add_argument("--output-png", action="store_true",
                        help="Also generate PNG output for preview")
    parser.add_argument("--project-name", default="Site Analysis", help="Project name for title block")
    parser.add_argument("--project-number", default="", help="Project number for title block")
    parser.add_argument("--company-name", default="", help="Company name for title block")
    parser.add_argument("--drawn-by", default="", help="Drawn by initials")
    parser.add_argument("--logo-path", help="Path to company logo image")

    args = parser.parse_args()

    print(f"Generating topographic exhibit for: {args.aoi_file}")
    print(f"DEM source: {args.dem_file}")
    print(f"Output: {args.output_pdf}")
    print(f"Intervals: {args.minor_interval}' minor / {args.index_interval}' index")

    # Ensure output directory exists
    os.makedirs(os.path.dirname(os.path.abspath(args.output_pdf)), exist_ok=True)

    metadata = {
        "project_name": args.project_name,
        "project_no": args.project_number,
        "company_name": args.company_name,
        "drawn_by": args.drawn_by,
        "exhibit_name": "EXHIBIT - TOPOGRAPHIC MAP"
    }

    generate_contour_exhibit(
        aoi_path=args.aoi_file,
        dem_path=args.dem_file,
        output_path=args.output_pdf,
        output_png=args.output_png,
        metadata=metadata,
        logo_path=args.logo_path,
        minor_interval=args.minor_interval,
        index_interval=args.index_interval,
        add_labels=args.add_labels
    )

    print(f"\nContour exhibit saved to: {args.output_pdf}")
    if args.output_png:
        png_path = args.output_pdf.rsplit('.', 1)[0] + '.png'
        print(f"PNG preview saved to: {png_path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
