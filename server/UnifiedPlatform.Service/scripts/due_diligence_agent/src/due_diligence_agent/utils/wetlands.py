"""Wetlands field helpers shared across services, analyzers, and visualizers."""

from collections.abc import Iterable
from typing import Optional

import geopandas as gpd

CANONICAL_WETLAND_TYPE_FIELD = "WET_TYPE"
_WETLAND_TYPE_FIELD_ALIASES = (
    CANONICAL_WETLAND_TYPE_FIELD,
    "WETLAND_TYPE",
    "WETLAND_TY",
)


def find_wetland_type_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching wetland type field name from a set of columns."""
    columns_by_upper = {str(column).upper(): column for column in columns}
    for candidate in _WETLAND_TYPE_FIELD_ALIASES:
        match = columns_by_upper.get(candidate.upper())
        if match is not None:
            return str(match)
    return None


def standardize_wetland_type_field(gdf: gpd.GeoDataFrame) -> gpd.GeoDataFrame:
    """Rename any supported wetland type field to the canonical shapefile-safe name."""
    type_col = find_wetland_type_column(gdf.columns)
    if type_col is None or type_col == CANONICAL_WETLAND_TYPE_FIELD:
        return gdf

    renamed = gdf.rename(columns={type_col: CANONICAL_WETLAND_TYPE_FIELD})

    duplicate_aliases = [
        column
        for column in renamed.columns
        if str(column).upper() in {alias.upper() for alias in _WETLAND_TYPE_FIELD_ALIASES}
        and column != CANONICAL_WETLAND_TYPE_FIELD
    ]
    if duplicate_aliases:
        renamed = renamed.drop(columns=duplicate_aliases)

    return renamed
