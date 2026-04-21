"""Endangered species field helpers shared across services, analyzers, and visualizers."""

from collections.abc import Iterable
from typing import Optional

import geopandas as gpd

CANONICAL_COMMON_NAME_FIELD = "COMNAME"
CANONICAL_SCIENTIFIC_NAME_FIELD = "SCINAME"
CANONICAL_LISTING_STATUS_FIELD = "LISTING_ST"
CANONICAL_STATUS_FIELD = "STATUS"
CANONICAL_HABITAT_STATUS_FIELD = "HABITAT_ST"

_COMMON_NAME_FIELD_ALIASES = (
    CANONICAL_COMMON_NAME_FIELD,
    "comname",
    "common_name",
    "COMMON_NAME",
)
_SCIENTIFIC_NAME_FIELD_ALIASES = (
    CANONICAL_SCIENTIFIC_NAME_FIELD,
    "sciname",
    "scientific_name",
    "SCIENTIFIC_NAME",
)
_LISTING_STATUS_FIELD_ALIASES = (
    CANONICAL_LISTING_STATUS_FIELD,
    "listing_status",
    "LISTING_STATUS",
    "listing_st",
)
_STATUS_FIELD_ALIASES = (
    CANONICAL_STATUS_FIELD,
    "status",
)
_HABITAT_STATUS_FIELD_ALIASES = (
    CANONICAL_HABITAT_STATUS_FIELD,
    "habitat_status",
    "HABITAT_STATUS",
    "habitat_st",
)


def _find_first_matching_column(columns: Iterable[str], aliases: tuple[str, ...]) -> Optional[str]:
    columns_by_upper = {str(column).upper(): column for column in columns}
    for candidate in aliases:
        match = columns_by_upper.get(candidate.upper())
        if match is not None:
            return str(match)
    return None


def find_common_name_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching common name field name from a set of columns."""
    return _find_first_matching_column(columns, _COMMON_NAME_FIELD_ALIASES)


def find_scientific_name_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching scientific name field name from a set of columns."""
    return _find_first_matching_column(columns, _SCIENTIFIC_NAME_FIELD_ALIASES)


def find_listing_status_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching ESA listing status field from a set of columns."""
    return _find_first_matching_column(columns, _LISTING_STATUS_FIELD_ALIASES)


def find_status_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching generic status field from a set of columns."""
    return _find_first_matching_column(columns, _STATUS_FIELD_ALIASES)


def find_habitat_status_column(columns: Iterable[str]) -> Optional[str]:
    """Return the first matching habitat designation status field from a set of columns."""
    return _find_first_matching_column(columns, _HABITAT_STATUS_FIELD_ALIASES)


def standardize_endangered_species_fields(gdf: gpd.GeoDataFrame) -> gpd.GeoDataFrame:
    """Rename supported endangered species fields to canonical shapefile-safe names."""
    renamed = gdf.copy()

    rename_map = {}

    common_name_col = find_common_name_column(renamed.columns)
    if common_name_col and common_name_col != CANONICAL_COMMON_NAME_FIELD:
        rename_map[common_name_col] = CANONICAL_COMMON_NAME_FIELD

    scientific_name_col = find_scientific_name_column(renamed.columns)
    if scientific_name_col and scientific_name_col != CANONICAL_SCIENTIFIC_NAME_FIELD:
        rename_map[scientific_name_col] = CANONICAL_SCIENTIFIC_NAME_FIELD

    listing_status_col = find_listing_status_column(renamed.columns)
    if listing_status_col and listing_status_col != CANONICAL_LISTING_STATUS_FIELD:
        rename_map[listing_status_col] = CANONICAL_LISTING_STATUS_FIELD

    status_col = find_status_column(renamed.columns)
    if status_col and status_col != CANONICAL_STATUS_FIELD:
        rename_map[status_col] = CANONICAL_STATUS_FIELD

    habitat_status_col = find_habitat_status_column(renamed.columns)
    if habitat_status_col and habitat_status_col != CANONICAL_HABITAT_STATUS_FIELD:
        rename_map[habitat_status_col] = CANONICAL_HABITAT_STATUS_FIELD

    if rename_map:
        renamed = renamed.rename(columns=rename_map)

    alias_groups = (
        (CANONICAL_COMMON_NAME_FIELD, _COMMON_NAME_FIELD_ALIASES),
        (CANONICAL_SCIENTIFIC_NAME_FIELD, _SCIENTIFIC_NAME_FIELD_ALIASES),
        (CANONICAL_LISTING_STATUS_FIELD, _LISTING_STATUS_FIELD_ALIASES),
        (CANONICAL_STATUS_FIELD, _STATUS_FIELD_ALIASES),
        (CANONICAL_HABITAT_STATUS_FIELD, _HABITAT_STATUS_FIELD_ALIASES),
    )

    duplicate_aliases = []
    for canonical_name, aliases in alias_groups:
        alias_names = {alias.upper() for alias in aliases}
        for column in renamed.columns:
            if str(column).upper() in alias_names and column != canonical_name:
                duplicate_aliases.append(column)

    if duplicate_aliases:
        renamed = renamed.drop(columns=list(dict.fromkeys(duplicate_aliases)))

    return renamed
