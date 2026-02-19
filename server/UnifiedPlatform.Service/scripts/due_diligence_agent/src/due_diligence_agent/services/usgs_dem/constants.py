"""USGS DEM service constants."""

_INDEX_LAYER = (
    "https://index.nationalmap.gov/arcgis/rest/services/"
    "3DEPElevationIndex/MapServer/11/query"
)
_OUT_FIELDS = [
    "workunit",
    "project",
    "ql",
    "dem_gsd_meters",
    "sourcedem_link",
    "lpc_link",
    "metadata_link",
]
_PAGE_SIZE = 2000
_MAX_RETRIES = 3
_RETRY_DELAY = 2.0
_METADATA_MAX_WORKERS = 24
_METADATA_RETRIES = 2
_METADATA_RETRY_DELAY = 1.0
_FILENAME_PARSE_THRESHOLD = 0.6
_LAZ_HEADER_BYTES = 375
_METERS_TO_FEET = 3.28084

# TNM Access API settings
_TNM_PRODUCTS_URL = "https://tnmaccess.nationalmap.gov/api/v1/products"
_TNM_LAZ_DATASET = "Lidar Point Cloud (LPC)"
_TNM_LAZ_FORMATS = "LAS,LAZ"
_TNM_MAX_PAGE_SIZE = 1000
_TNM_TIMEOUT = 30
_TNM_RETRIES = 3
_TNM_RETRY_DELAY = 2.0