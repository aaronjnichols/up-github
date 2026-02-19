"""USGS DEM service package.

Modules are split by responsibility for easier navigation:
- constants: configuration values
- index_query: 3DEP index lookup + tile listings
- tile_parsing: filename coordinate parsing helpers
- metadata: raster/LAZ metadata readers
- filtering: AOI intersection logic
- download: tile download + manifest helpers
- mosaic: mosaic creation
- service: orchestration entry point
"""

import requests

from ...utils.geo import validate_aoi
from .download import _append_feet_suffix, _download_tile, _download_tiles, _write_manifest
from .filtering import _detect_utm_zone, _filter_tiles_by_aoi
from .index_query import _get_tile_urls_from_workunit, _query_3dep_index
from .metadata import _read_laz_tile_info, _read_raster_tile_info
from .mosaic import _create_mosaic
from .service import download_usgs_dem
from .tile_parsing import _parse_tile_coords

__all__ = [
    "download_usgs_dem",
    "_query_3dep_index",
    "_get_tile_urls_from_workunit",
    "_filter_tiles_by_aoi",
    "_read_raster_tile_info",
    "_read_laz_tile_info",
    "_download_tile",
    "_download_tiles",
    "_write_manifest",
    "_create_mosaic",
    "_detect_utm_zone",
    "_parse_tile_coords",
    "_append_feet_suffix",
    "validate_aoi",
    "requests",
]
