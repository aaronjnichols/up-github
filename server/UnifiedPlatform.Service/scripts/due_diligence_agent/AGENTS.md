# AGENTS.md

This file provides guidance to AI coding assistants when working with code in this repository.

## Project Overview

Due Diligence Agent is a Python tool for generating comprehensive site analysis reports for real estate properties. It automates GIS data collection, spatial analysis, map exhibit generation, and LLM-powered narrative report generation for a given Area of Interest (AOI).

## Commands

```bash
# Install dependencies
pip install -r requirements.txt

# Ensure src package is discoverable (PowerShell)
$env:PYTHONPATH = (Resolve-Path .\src).Path

# Run all tests
pytest tests/

# Run specific test file
pytest tests/test_geo_utils.py -v

# Run the pipeline (CLI)
python -m due_diligence_agent.orchestrator <aoi_file> --output <output_dir>

# Run with JSON config file
python -m due_diligence_agent.orchestrator --config config.json

# Run with LLM report generation
python -m due_diligence_agent.orchestrator <aoi_file> -o output --generate-report

# Pass registry-backed dataset/exhibit options without adding bespoke CLI flags
python -m due_diligence_agent.orchestrator <aoi_file> -o output --dataset-option USGS_TOPO.CLIP_TO_AOI=false --exhibit-option TOPO_MAP.MINOR_CONTOUR=2

# Get capabilities JSON (for C# integration)
python -m due_diligence_agent.orchestrator --capabilities
```

## Supported AOI Formats

- Zipped shapefile bundles (`.zip`) containing exactly one shapefile family
- GeoJSON (`.geojson`, `.json`)
- KML (`.kml`)

## Architecture

```
src/due_diligence_agent/
├── orchestrator.py          # Main entry point: coordinates full pipeline
├── cli/                     # Individual CLI command wrappers
│   ├── fetch_*.py           # Data download commands (fema, dem, noaa, etc.)
│   ├── analyze_*.py         # Analysis commands (flood, wetlands)
│   └── exhibit_*.py         # Exhibit generation commands
├── services/                # External GIS data fetching
│   ├── _registry.py         # Auto-discovery registry for datasets
│   ├── fema.py              # FEMA NFHL flood hazard + FIRM PDFs
│   ├── plss.py              # Public Land Survey System boundaries
│   ├── noaa_atlas14.py      # NOAA precipitation frequency (DDF/IDF)
│   ├── usgs_dem.py          # USGS 3DEP elevation/DEM data
│   ├── nwi.py               # USFWS NWI wetlands data
│   ├── ssurgo.py            # NRCS SSURGO soils data
│   └── roads.py             # Census TIGER roadway centerlines
├── analyzers/               # Spatial analysis
│   ├── flood_analyzer.py    # FEMA flood hazard zone analysis
│   ├── wetlands_analyzer.py # NWI wetlands type analysis
│   └── _flood_constants.py  # Flood zone definitions and descriptions
├── visualizers/             # Map exhibit generation (PDF maps)
│   ├── _registry.py         # Auto-discovery registry for exhibits
│   ├── _exhibit_base.py     # Base class for exhibits
│   ├── map_generator.py     # Vicinity map with basemap tiles
│   ├── roadway_exhibit.py   # Location map with roads
│   ├── contour_exhibit.py   # Topographic contour map
│   ├── fema_exhibit.py      # FEMA NFHL layers map
│   ├── fema_flood_zones_exhibit.py  # Flood zones with official symbology
│   ├── soils_exhibit.py     # SSURGO soils map
│   └── wetlands_exhibit.py  # NWI wetlands map
├── reporters/               # Report generation
│   ├── llm.py               # LLM provider abstraction (Anthropic/OpenAI/Google/Ollama)
│   ├── docx_writer.py       # Markdown to Word document conversion
│   ├── pdf_utils.py         # DOCX to PDF conversion, PDF merging
│   └── prompts/             # LLM prompt templates
│       ├── system.md        # System prompt
│       └── report_guide.md  # Report structure guide
└── utils/
    ├── geo.py               # Shared geospatial utilities
    ├── config.py            # JSON config file parsing
    ├── output.py            # Progress output manager (JSON/text modes)
    ├── manifest.py          # Output manifest.json writer
    └── results_formatter.py # Format analysis results for LLM
```

**Data Flow:** AOI input → AOI normalization/validation → Services (fetch data) → Analyzers (statistics) → Visualizers (map exhibits) → Reporters (LLM narrative) → Combined PDF

## External APIs

All APIs are unauthenticated:
- **FEMA NFHL**: hazards.fema.gov/arcgis/rest/ - Flood zones, FIRM panels, floodway
- **BLM PLSS**: gis.blm.gov/arcgis/rest/ - Land survey (state-specific servers)
- **NOAA Atlas 14**: hdsc.nws.noaa.gov - Precipitation frequency data
- **USGS 3DEP**: index.nationalmap.gov/arcgis/rest/ - DEM tiles and LAZ point clouds
- **USFWS NWI**: fwsprimary.wim.usgs.gov/server/rest/ - Wetlands inventory
- **NRCS SSURGO**: sdmdataaccess.sc.egov.usda.gov - Soils data
- **Census TIGER**: tigerweb.geo.census.gov/arcgis/rest/ - Road centerlines
- **FCC Area API**: geo.fcc.gov/api/census/ - State/county detection from coordinates

## Code Conventions

- **Path handling**: Use `os` and `os.path`, not `pathlib.Path`
- **Helper functions**: Prefix with underscore (e.g., `_helper_function`)
- **Type hints**: Required for all function arguments and return values
- **Docstrings**: Required for all public functions
- **File size**: Keep modules under ~300 lines
- **Imports**: Group as standard library, third-party, local

## Key Patterns

- **Registry pattern**: Services and exhibits use decorator-based auto-discovery registries (`_registry.py`) for dynamic orchestration and C# integration
- Orchestrator config and CLI option handling is registry-backed: add new service/exhibit options to the relevant `@register_dataset`/`@register_exhibit` metadata, then wire the option into the pipeline implementation and extend parity tests in `tests/test_orchestrator.py`.
- Services return structured dictionaries with downloaded data paths and summary statistics
- `utils/geo.py` provides shared geometry validation and Esri JSON conversion
- Map exhibits use Mercator projection scaling for accurate scale bars
- DEM service uses resolution-priority mosaicking for multi-tile downloads
- LLM reporters support multiple providers with a unified interface
- JSON mode (`--json`) outputs structured progress for C# GUI consumption
- Manifest.json tracks all generated files for downstream processing
- .env file support via python-dotenv for API keys
