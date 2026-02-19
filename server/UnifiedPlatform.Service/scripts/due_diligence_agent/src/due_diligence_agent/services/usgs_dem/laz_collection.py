"""LAZ candidate discovery and fallback collection helpers."""

from collections import defaultdict
from typing import Any, Callable, Dict, List, Optional, Tuple

import geopandas as gpd

from .tnm_access import _collect_tnm_laz_candidates_for_aoi, _filter_tnm_candidates_by_aoi


def _derive_laz_filter_hints(
    workunit_id: str,
    workunit_tile_info: Dict[str, List[Dict[str, Any]]],
) -> Tuple[Optional[str], Optional[float]]:
    """Derive LAZ filter hints from intersecting DEM tile metadata."""
    tile_infos = workunit_tile_info.get(workunit_id, [])
    crs_counts = defaultdict(int)
    tile_size_hint = None
    for info in tile_infos:
        crs_counts[info["crs"]] += 1
        if tile_size_hint is None and info.get("tile_size"):
            tile_size_hint = info["tile_size"]

    tile_crs_hint = None
    if crs_counts:
        tile_crs_hint = max(crs_counts.items(), key=lambda item: item[1])[0]

    return tile_crs_hint, tile_size_hint


def _build_laz_record(wu: Dict[str, Any], url: str) -> Dict[str, Any]:
    """Build a LAZ download record preserving existing metadata fields."""
    return {
        "workunit": wu["workunit"],
        "project": wu["project"],
        "ql": wu["ql"],
        "dem_gsd_meters": wu["dem_gsd_meters"],
        "url": url,
        "metadata_link": wu["metadata_link"],
    }


def _collect_laz_tiles_legacy(
    workunits: List[Dict[str, Any]],
    workunit_tile_info: Dict[str, List[Dict[str, Any]]],
    aoi_gdf: gpd.GeoDataFrame,
    filter_tiles_by_aoi: Callable[..., List[str]],
    get_tile_urls_from_workunit: Callable[..., List[str]],
    reason: Optional[str] = None,
) -> List[Dict[str, Any]]:
    """Collect LAZ tiles using legacy per-workunit URL listing + AOI filtering."""
    if reason:
        print(f"  Fallback to legacy LAZ discovery: {reason}")

    collected: List[Dict[str, Any]] = []
    for wu in workunits:
        print(f"\nFetching LAZ tiles for workunit: {wu['workunit']}")
        laz_urls = get_tile_urls_from_workunit(wu, file_extension="laz")
        print(f"  Total LAZ files in workunit: {len(laz_urls)}")

        if not laz_urls:
            continue

        tile_crs_hint, tile_size_hint = _derive_laz_filter_hints(
            wu["workunit"],
            workunit_tile_info,
        )
        filtered_laz_urls = filter_tiles_by_aoi(
            laz_urls,
            aoi_gdf,
            tile_crs_hint=tile_crs_hint,
            tile_size_hint=tile_size_hint,
        )
        print(f"  LAZ files intersecting AOI: {len(filtered_laz_urls)}")

        for url in filtered_laz_urls:
            collected.append(_build_laz_record(wu, url))

    return collected


def _collect_laz_tiles_via_tnm(
    workunits: List[Dict[str, Any]],
    workunits_by_key: Dict[Tuple[str, str], Dict[str, Any]],
    _workunit_dem_urls: Dict[str, List[str]],
    workunit_tile_info: Dict[str, List[Dict[str, Any]]],
    aoi_gdf: gpd.GeoDataFrame,
    filter_tiles_by_aoi: Callable[..., List[str]],
) -> Tuple[List[Dict[str, Any]], List[Dict[str, Any]], Optional[str]]:
    """
    Collect LAZ tiles using TNM candidates with per-workunit fallback list.

    Returns:
        Tuple of (collected_tiles, fallback_workunits, fallback_reason).
    """
    workunits_for_laz = list(workunits)

    tnm_candidates = _collect_tnm_laz_candidates_for_aoi(aoi_gdf)
    print(f"TNM LPC items fetched: {len(tnm_candidates)}")

    tnm_candidates = _filter_tnm_candidates_by_aoi(tnm_candidates, aoi_gdf)
    print(f"TNM AOI-intersecting LAZ candidates: {len(tnm_candidates)}")

    grouped_candidates: Dict[Tuple[str, str], List[str]] = defaultdict(list)
    mapped_workunits = set()

    for candidate in tnm_candidates:
        project = candidate.get("project")
        workunit = candidate.get("workunit")
        url = candidate.get("url")
        if not project or not workunit or not url:
            continue

        key = (project, workunit)
        wu = workunits_by_key.get(key)
        if not wu:
            continue

        grouped_candidates[key].append(url)
        mapped_workunits.add(wu["workunit"])

    mapped_count = sum(len(urls) for urls in grouped_candidates.values())
    print(f"Mapped TNM candidates to known workunits: {mapped_count}")

    collected: List[Dict[str, Any]] = []
    fallback_workunits: List[Dict[str, Any]] = []

    for key, urls in grouped_candidates.items():
        wu = workunits_by_key[key]
        candidate_urls = list(dict.fromkeys(urls))
        print(f"\nProcessing TNM LAZ candidates for workunit: {wu['workunit']}")
        print(f"  LAZ candidates sent to header filtering: {len(candidate_urls)}")

        tile_crs_hint, tile_size_hint = _derive_laz_filter_hints(
            wu["workunit"],
            workunit_tile_info,
        )
        filtered_laz_urls = filter_tiles_by_aoi(
            candidate_urls,
            aoi_gdf,
            tile_crs_hint=tile_crs_hint,
            tile_size_hint=tile_size_hint,
        )
        print(f"  LAZ files intersecting AOI: {len(filtered_laz_urls)}")

        if candidate_urls and not filtered_laz_urls:
            fallback_workunits.append(wu)
            continue

        for url in filtered_laz_urls:
            collected.append(_build_laz_record(wu, url))

    for wu in workunits_for_laz:
        if wu["workunit"] not in mapped_workunits:
            fallback_workunits.append(wu)

    deduped_fallback = []
    seen_workunits = set()
    for wu in fallback_workunits:
        workunit_id = wu["workunit"]
        if workunit_id in seen_workunits:
            continue
        deduped_fallback.append(wu)
        seen_workunits.add(workunit_id)

    fallback_reason = None
    if deduped_fallback:
        if not tnm_candidates:
            fallback_reason = "TNM returned no candidates for AOI"
        elif mapped_count == 0:
            fallback_reason = "Workunit mapping failed for TNM candidates"
        else:
            fallback_reason = "TNM candidates incomplete for one or more workunits"

    return collected, deduped_fallback, fallback_reason


def _collect_laz_tiles(
    workunits: List[Dict[str, Any]],
    workunits_by_key: Dict[Tuple[str, str], Dict[str, Any]],
    _workunit_dem_urls: Dict[str, List[str]],
    workunit_tile_info: Dict[str, List[Dict[str, Any]]],
    aoi_gdf: gpd.GeoDataFrame,
    filter_tiles_by_aoi: Callable[..., List[str]],
    get_tile_urls_from_workunit: Callable[..., List[str]],
) -> List[Dict[str, Any]]:
    """Collect LAZ tiles via TNM first, with automatic legacy fallback."""
    workunits_for_laz = list(workunits)
    if not workunits_for_laz:
        return []

    tnm_laz_tiles: List[Dict[str, Any]] = []
    fallback_workunits: List[Dict[str, Any]] = []
    fallback_reason: Optional[str] = None

    try:
        tnm_laz_tiles, fallback_workunits, fallback_reason = _collect_laz_tiles_via_tnm(
            workunits,
            workunits_by_key,
            _workunit_dem_urls,
            workunit_tile_info,
            aoi_gdf,
            filter_tiles_by_aoi,
        )
    except Exception as exc:  # pylint: disable=broad-except
        fallback_workunits = workunits_for_laz
        fallback_reason = f"TNM query failed: {exc}"

    all_laz_tiles = list(tnm_laz_tiles)
    if fallback_workunits:
        legacy_laz_tiles = _collect_laz_tiles_legacy(
            fallback_workunits,
            workunit_tile_info,
            aoi_gdf,
            filter_tiles_by_aoi,
            get_tile_urls_from_workunit,
            reason=fallback_reason,
        )
        existing_urls = {tile["url"] for tile in all_laz_tiles}
        for tile in legacy_laz_tiles:
            if tile["url"] not in existing_urls:
                all_laz_tiles.append(tile)
                existing_urls.add(tile["url"])

    return all_laz_tiles