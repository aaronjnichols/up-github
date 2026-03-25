"""Centralized symbology metadata for exhibits and viewer exports."""

AOI_BOUNDARY_COLOR = "#FF0000"
AOI_BOUNDARY_WIDTH = 2.5
AOI_BOUNDARY_LABEL = "SITE BOUNDARY"

FEMA_FLOOD_ZONE_COLORS = {
    "A": "#0077B6",
    "AE": "#00B4D8",
    "AH": "#48CAE4",
    "AO": "#90E0EF",
    "AR": "#5E60CE",
    "A99": "#7209B7",
    "V": "#006D77",
    "VE": "#83C5BE",
    "X_SHADED": "#FF8000",
    "X": "#FFFFBE",
    "X_UNSHADED": "#FFFFBE",
    "D": "#E6E600",
}
FEMA_FLOODWAY_COLOR = "#FF0000"
FEMA_FLOODWAY_HATCH = "///"
FEMA_FLOOD_ZONE_DISPLAY_ORDER = [
    "FLOODWAY",
    "VE",
    "V",
    "AE",
    "A",
    "AH",
    "AO",
    "AR",
    "A99",
    "X_SHADED",
    "X",
    "D",
]
FEMA_ZONE_SHORT_LABELS = {
    "FLOODWAY": "FLOODWAY",
    "A": "ZONE A",
    "AE": "ZONE AE",
    "AH": "ZONE AH",
    "AO": "ZONE AO",
    "AR": "ZONE AR",
    "A99": "ZONE A99",
    "V": "ZONE V",
    "VE": "ZONE VE",
    "X_SHADED": "ZONE X (0.2%)",
    "X": "ZONE X",
    "X_UNSHADED": "ZONE X",
    "D": "ZONE D",
}
FEMA_FLOOD_ZONE_STYLES = {
    "FLOODWAY": {
        "kind": "hatch",
        "label": FEMA_ZONE_SHORT_LABELS["FLOODWAY"],
        "color": FEMA_FLOODWAY_COLOR,
        "hatch": FEMA_FLOODWAY_HATCH,
        "line_width": 0.5,
    },
    "A": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["A"], "color": FEMA_FLOOD_ZONE_COLORS["A"], "opacity": 0.6},
    "AE": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["AE"], "color": FEMA_FLOOD_ZONE_COLORS["AE"], "opacity": 0.6},
    "AH": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["AH"], "color": FEMA_FLOOD_ZONE_COLORS["AH"], "opacity": 0.6},
    "AO": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["AO"], "color": FEMA_FLOOD_ZONE_COLORS["AO"], "opacity": 0.6},
    "AR": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["AR"], "color": FEMA_FLOOD_ZONE_COLORS["AR"], "opacity": 0.6},
    "A99": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["A99"], "color": FEMA_FLOOD_ZONE_COLORS["A99"], "opacity": 0.6},
    "V": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["V"], "color": FEMA_FLOOD_ZONE_COLORS["V"], "opacity": 0.6},
    "VE": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["VE"], "color": FEMA_FLOOD_ZONE_COLORS["VE"], "opacity": 0.6},
    "X_SHADED": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["X_SHADED"], "color": FEMA_FLOOD_ZONE_COLORS["X_SHADED"], "opacity": 0.6},
    "X": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["X"], "color": FEMA_FLOOD_ZONE_COLORS["X"], "opacity": 0.6},
    "X_UNSHADED": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["X_UNSHADED"], "color": FEMA_FLOOD_ZONE_COLORS["X_UNSHADED"], "opacity": 0.6},
    "D": {"kind": "fill", "label": FEMA_ZONE_SHORT_LABELS["D"], "color": FEMA_FLOOD_ZONE_COLORS["D"], "opacity": 0.6},
}

WETLAND_COLORS = {
    "Freshwater Emergent Wetland": "#90EE90",
    "Freshwater Forested/Shrub Wetland": "#228B22",
    "Freshwater Pond": "#4169E1",
    "Lake": "#1E90FF",
    "Riverine": "#00CED1",
    "Estuarine and Marine Wetland": "#20B2AA",
    "Estuarine and Marine Deepwater": "#000080",
    "Other": "#808080",
}
WETLAND_SHORT_LABELS = {
    "Freshwater Emergent Wetland": "EMERGENT",
    "Freshwater Forested/Shrub Wetland": "FORESTED/SHRUB",
    "Freshwater Pond": "POND",
    "Lake": "LAKE",
    "Riverine": "RIVERINE",
    "Estuarine and Marine Wetland": "ESTUARINE",
    "Estuarine and Marine Deepwater": "MARINE DEEPWATER",
    "Other": "OTHER",
}
WETLAND_ORDER = [
    "Freshwater Emergent Wetland",
    "Freshwater Forested/Shrub Wetland",
    "Freshwater Pond",
    "Lake",
    "Riverine",
    "Estuarine and Marine Wetland",
    "Estuarine and Marine Deepwater",
    "Other",
]

HSG_COLORS = {
    "A": "#2ECC71",
    "B": "#3498DB",
    "C": "#F39C12",
    "D": "#E74C3C",
    "A/D": "#27AE60",
    "B/D": "#2980B9",
    "C/D": "#D68910",
    "Unknown": "#95A5A6",
}
HSG_ORDER = ["A", "B", "C", "D", "A/D", "B/D", "C/D", "Unknown"]

ROAD_STYLES = {
    "Interstate": {"color": "#D4A017", "linewidth": 4.5, "zorder": 8},
    "US Highway": {"color": "#B8A038", "linewidth": 3.5, "zorder": 7},
    "State Highway": {"color": "#B8A038", "linewidth": 3.0, "zorder": 6},
    "FM/Park Road": {"color": "#B8A038", "linewidth": 2.4, "zorder": 6},
    "Local Road": {"color": "#666666", "linewidth": 0.8, "zorder": 5},
}
ROAD_ORDER = ["Interstate", "US Highway", "State Highway", "FM/Park Road", "Local Road"]

LISTING_STATUS_COLORS = {
    "Endangered": "#8B0000",
    "Threatened": "#CC7000",
    "Proposed Endangered": "#A04040",
    "Proposed Threatened": "#B8860B",
    "E": "#8B0000",
    "T": "#CC7000",
    "PE": "#A04040",
    "PT": "#B8860B",
    "Other": "#696969",
}
LISTING_STATUS_LABELS = {
    "Endangered": "ENDANGERED",
    "Threatened": "THREATENED",
    "Proposed Endangered": "PROPOSED ENDANGERED",
    "Proposed Threatened": "PROPOSED THREATENED",
    "E": "ENDANGERED",
    "T": "THREATENED",
    "PE": "PROPOSED ENDANGERED",
    "PT": "PROPOSED THREATENED",
    "Other": "OTHER",
}
LISTING_ORDER = [
    "Endangered",
    "E",
    "Threatened",
    "T",
    "Proposed Endangered",
    "PE",
    "Proposed Threatened",
    "PT",
    "Other",
]

CONTOUR_MINOR_COLOR = "#505050"
CONTOUR_INDEX_COLOR = "#000000"
CONTOUR_MINOR_WIDTH = 0.26
CONTOUR_INDEX_WIDTH = 0.26

VIEWER_SYMBOLOGY = {
    "aoi": {
        "mode": "single",
        "label": AOI_BOUNDARY_LABEL,
        "style": {
            "kind": "outline",
            "label": AOI_BOUNDARY_LABEL,
            "color": AOI_BOUNDARY_COLOR,
            "line_width": AOI_BOUNDARY_WIDTH,
        },
    },
    "fema_flood_zones": {
        "mode": "categories",
        "label": "FEMA Flood Hazard Zones",
        "display_order": FEMA_FLOOD_ZONE_DISPLAY_ORDER,
        "labels": FEMA_ZONE_SHORT_LABELS,
        "styles": FEMA_FLOOD_ZONE_STYLES,
    },
    "wetlands": {
        "mode": "categories",
        "label": "Wetlands",
        "display_order": WETLAND_ORDER,
        "labels": WETLAND_SHORT_LABELS,
        "styles": WETLAND_COLORS,
    },
    "soils": {
        "mode": "categories",
        "label": "Soils",
        "display_order": HSG_ORDER,
        "styles": HSG_COLORS,
    },
    "roads": {
        "mode": "categories",
        "label": "Roads",
        "display_order": ROAD_ORDER,
        "styles": ROAD_STYLES,
    },
    "endangered_species": {
        "mode": "categories",
        "label": "Critical Habitat",
        "display_order": LISTING_ORDER,
        "labels": LISTING_STATUS_LABELS,
        "styles": LISTING_STATUS_COLORS,
    },
    "contours": {
        "mode": "categories",
        "label": "Contours",
        "display_order": ["index", "minor"],
        "styles": {
            "minor": {
                "kind": "line",
                "label": "MINOR CONTOUR",
                "color": CONTOUR_MINOR_COLOR,
                "line_width": CONTOUR_MINOR_WIDTH,
            },
            "index": {
                "kind": "line",
                "label": "INDEX CONTOUR",
                "color": CONTOUR_INDEX_COLOR,
                "line_width": CONTOUR_INDEX_WIDTH,
            },
        },
    },
}
