#!/usr/bin/env python3
"""Generate AOI preview artifacts and a viewer manifest."""

import argparse
import json
import os
import sys

sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")))

from due_diligence_agent.utils.viewer import build_viewer_preview


def main() -> int:
    """Run the AOI preview workflow."""
    parser = argparse.ArgumentParser(description="Generate AOI preview artifacts")
    parser.add_argument("aoi_file", help="Path to the AOI file")
    parser.add_argument(
        "--output",
        "-o",
        default=os.path.join("output", "preview"),
        help="Directory where preview artifacts will be written",
    )
    parser.add_argument(
        "--source-output-dir",
        default=None,
        help="Directory containing existing pipeline outputs to export into the viewer preview",
    )
    parser.add_argument(
        "--json",
        action="store_true",
        help="Emit a JSON summary of generated preview artifacts",
    )

    args = parser.parse_args()

    try:
        result = build_viewer_preview(
            aoi_path=args.aoi_file,
            output_dir=args.output,
            source_output_dir=args.source_output_dir,
        )
    except Exception as exc:  # pylint: disable=broad-except
        if args.json:
            print(json.dumps({"type": "error", "message": str(exc)}), file=sys.stderr)
        else:
            print(f"Error generating AOI preview: {exc}", file=sys.stderr)
        return 1

    if args.json:
        print(json.dumps(result, indent=2))
    else:
        print(f"Preview artifacts written to: {result['preview_dir']}")
        print(f"Viewer manifest: {result['viewer_manifest_path']}")

    return 0


if __name__ == "__main__":
    sys.exit(main())
