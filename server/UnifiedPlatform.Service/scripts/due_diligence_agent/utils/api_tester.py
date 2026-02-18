"""
API Connection Tester.

Tests connectivity to all external GIS APIs used by the due diligence pipeline.
"""

import time
from typing import Any, Callable, Dict, List, Optional

import requests


# API endpoint configurations
API_ENDPOINTS = {
    "fema": {
        "name": "FEMA NFHL",
        "url": "https://hazards.fema.gov/arcgis/rest/services/public/NFHL/MapServer?f=json",
        "method": "GET",
        "description": "FEMA National Flood Hazard Layer"
    },
    "usgs_dem": {
        "name": "USGS 3DEP",
        "url": "https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer/11?f=json",
        "method": "GET",
        "description": "USGS 3D Elevation Program"
    },
    "nwi": {
        "name": "NWI Wetlands",
        "url": "https://fwspublicservices.wim.usgs.gov/wetlandsmapservice/rest/services/Wetlands/MapServer/0?f=json",
        "method": "GET",
        "description": "USFWS National Wetlands Inventory"
    },
    "noaa": {
        "name": "NOAA Atlas 14",
        "url": "https://hdsc.nws.noaa.gov/cgi-bin/hdsc/new/cgi_readH5.py?lat=35&lon=-80&data=depth&units=english&series=pds",
        "method": "GET",
        "description": "NOAA Precipitation Frequency Data"
    },
    "ssurgo": {
        "name": "NRCS SSURGO",
        "url": "https://sdmdataaccess.sc.egov.usda.gov/Tabular/post.rest",
        "method": "POST",
        "post_data": {"query": "SELECT TOP 1 areasymbol FROM sacatalog", "format": "JSON"},
        "description": "NRCS Soil Survey Geographic Database"
    },
    "plss": {
        "name": "BLM PLSS",
        "url": "https://gis.blm.gov/arcgis/rest/services/Cadastral/BLM_Natl_PLSS_CadNSDI/MapServer?f=json",
        "method": "GET",
        "description": "BLM Public Land Survey System"
    },
    "census_geocoder": {
        "name": "Census Geocoder",
        "url": (
            "https://geocoding.geo.census.gov/geocoder/geographies/coordinates"
            "?x=-112.50909299224084&y=33.77460338371682"
            "&benchmark=Public_AR_Current&vintage=Current_Current&format=json"
        ),
        "method": "GET",
        "description": "Census Geocoder (state/county/place by point)"
    },
    "tiger_state_county": {
        "name": "TIGERweb State/County",
        "url": (
            "https://tigerweb.geo.census.gov/arcgis/rest/services/TIGERweb/State_County/MapServer/1/query"
            "?geometry=-12524454.941509314,3998576.7725996883"
            "&geometryType=esriGeometryPoint&inSR=3857"
            "&spatialRel=esriSpatialRelIntersects&outFields=NAME,STATE,COUNTY"
            "&returnGeometry=false&f=json"
        ),
        "method": "GET",
        "description": "Census TIGERweb State/County lookup (point-in-polygon)"
    },
    "tiger_places": {
        "name": "TIGERweb Places",
        "url": (
            "https://tigerweb.geo.census.gov/arcgis/rest/services/TIGERweb/Places_CouSub_ConCity_SubMCD/MapServer/4/query"
            "?geometry=-12524454.941509314,3998576.7725996883"
            "&geometryType=esriGeometryPoint&inSR=3857"
            "&spatialRel=esriSpatialRelIntersects&outFields=BASENAME,NAME,STATE,PLACE"
            "&returnGeometry=false&f=json"
        ),
        "method": "GET",
        "description": "Census TIGERweb Incorporated Places lookup (point-in-polygon)"
    },
    "tiger_roads": {
        "name": "Census TIGER",
        "url": "https://tigerweb.geo.census.gov/arcgis/rest/services/TIGERweb/Transportation/MapServer?f=json",
        "method": "GET",
        "description": "Census Bureau TIGER Roadway Data"
    },
    "critical_habitat": {
        "name": "USFWS Critical Habitat",
        "url": "https://services.arcgis.com/QVENGdaPbd4LUkLV/ArcGIS/rest/services/USFWS_Critical_Habitat/FeatureServer?f=json",
        "method": "GET",
        "description": "USFWS Endangered Species Critical Habitat"
    },
}


def test_single_api(
    api_id: str,
    timeout: float = 10.0
) -> Dict[str, Any]:
    """
    Test connectivity to a single API endpoint.

    Args:
        api_id: The API identifier from API_ENDPOINTS.
        timeout: Request timeout in seconds.

    Returns:
        Dict with keys:
            - api_id: The API identifier
            - name: Display name of the API
            - success: True if connection succeeded
            - latency_ms: Response time in milliseconds (None if failed)
            - message: Status message or error description
            - status_code: HTTP status code (None if request failed)
    """
    if api_id not in API_ENDPOINTS:
        return {
            "api_id": api_id,
            "name": api_id,
            "success": False,
            "latency_ms": None,
            "message": f"Unknown API: {api_id}",
            "status_code": None
        }

    endpoint = API_ENDPOINTS[api_id]
    name = endpoint["name"]
    url = endpoint["url"]
    method = endpoint["method"]

    start_time = time.time()

    try:
        if method == "POST":
            post_data = endpoint.get("post_data", {})
            response = requests.post(url, data=post_data, timeout=timeout)
        else:
            response = requests.get(url, timeout=timeout)

        latency_ms = (time.time() - start_time) * 1000

        if response.status_code == 200:
            # Additional validation for JSON responses
            content_type = response.headers.get("Content-Type", "")
            if "json" in content_type.lower():
                try:
                    data = response.json()
                    # Check for ArcGIS error response
                    if "error" in data:
                        return {
                            "api_id": api_id,
                            "name": name,
                            "success": False,
                            "latency_ms": latency_ms,
                            "message": f"API error: {data['error'].get('message', 'Unknown')}",
                            "status_code": response.status_code
                        }
                except ValueError:
                    pass  # Not JSON, but still a 200 response

            return {
                "api_id": api_id,
                "name": name,
                "success": True,
                "latency_ms": latency_ms,
                "message": f"OK ({latency_ms:.0f}ms)",
                "status_code": response.status_code
            }
        else:
            return {
                "api_id": api_id,
                "name": name,
                "success": False,
                "latency_ms": latency_ms,
                "message": f"HTTP {response.status_code}",
                "status_code": response.status_code
            }

    except requests.exceptions.Timeout:
        return {
            "api_id": api_id,
            "name": name,
            "success": False,
            "latency_ms": None,
            "message": f"Timeout ({timeout}s)",
            "status_code": None
        }
    except requests.exceptions.ConnectionError as e:
        return {
            "api_id": api_id,
            "name": name,
            "success": False,
            "latency_ms": None,
            "message": "Connection failed",
            "status_code": None
        }
    except requests.exceptions.RequestException as e:
        return {
            "api_id": api_id,
            "name": name,
            "success": False,
            "latency_ms": None,
            "message": str(e)[:50],
            "status_code": None
        }


def test_all_apis(
    callback: Optional[Callable[[Dict[str, Any]], None]] = None,
    timeout: float = 10.0,
    api_ids: Optional[List[str]] = None
) -> List[Dict[str, Any]]:
    """
    Test connectivity to all external APIs.

    Args:
        callback: Optional callback function called after each test completes.
                  Receives the test result dict as argument.
        timeout: Request timeout in seconds per API.
        api_ids: Optional list of specific API IDs to test. Tests all if None.

    Returns:
        List of result dicts from test_single_api for each API.
    """
    results = []

    ids_to_test = api_ids if api_ids else list(API_ENDPOINTS.keys())

    for api_id in ids_to_test:
        result = test_single_api(api_id, timeout=timeout)
        results.append(result)

        if callback:
            callback(result)

    return results


def get_api_list() -> List[Dict[str, str]]:
    """
    Get list of all available APIs with their display info.

    Returns:
        List of dicts with api_id, name, and description for each API.
    """
    return [
        {
            "api_id": api_id,
            "name": endpoint["name"],
            "description": endpoint["description"]
        }
        for api_id, endpoint in API_ENDPOINTS.items()
    ]
