"""Constants for FEMA flood zone analysis."""

# Zone descriptions from FEMA NFHL documentation
ZONE_DESCRIPTIONS = {
    "A": "Areas subject to inundation by the 1% annual chance flood. No Base Flood Elevation determined.",
    "AE": "Areas subject to inundation by the 1% annual chance flood. Base Flood Elevations determined.",
    "AH": "Areas subject to inundation by 1% annual chance shallow flooding (usually ponding) where depths are between 1-3 feet.",
    "AO": "Areas subject to inundation by 1% annual chance shallow flooding (usually sheet flow) where depths are between 1-3 feet.",
    "AR": "Areas that result from the decertification of a previously accredited flood protection system.",
    "A99": "Areas subject to inundation by the 1% annual chance flood, but protected by a Federal flood protection system under construction.",
    "V": "Coastal areas subject to inundation by the 1% annual chance flood with additional hazards due to storm-induced velocity wave action. No BFE determined.",
    "VE": "Coastal areas subject to inundation by the 1% annual chance flood with additional hazards due to storm-induced velocity wave action. BFE determined.",
    "X_SHADED": "Areas of 0.2% annual chance flood (500-year flood); areas of 1% annual chance flood with average depths less than 1 foot.",
    "X_UNSHADED": "Areas determined to be outside the 0.2% annual chance floodplain.",
    "D": "Areas with possible but undetermined flood hazards. No analysis performed.",
}

# Subtype descriptions
SUBTYPE_DESCRIPTIONS = {
    "FLOODWAY": "Regulatory Floodway - the channel of a river or watercourse and adjacent land areas that must be reserved to convey the base flood.",
    "0.2 PCT ANNUAL CHANCE FLOOD HAZARD": "Area subject to 0.2% annual chance flooding (500-year flood).",
    "AREA WITH REDUCED FLOOD RISK DUE TO LEVEE": "Areas protected by levee systems. Risk reduced but not eliminated.",
    "1 PCT DEPTH LESS THAN 1 FOOT": "Areas of 1% annual chance flood with average depths less than 1 foot.",
    "1 PCT DRAINAGE AREA LESS THAN 1 SQUARE MILE": "Areas of 1% annual chance flood from drainage areas less than 1 square mile.",
}

# Zone subtypes that indicate regulatory floodway
FLOODWAY_SUBTYPES = [
    "FLOODWAY",
    "REGULATORY FLOODWAY",
    "AREA OF SPECIAL CONSIDERATION",
]

# SFHA (Special Flood Hazard Area) zone codes - 1% annual chance flood zones
SFHA_ZONES = ["A", "AE", "AH", "AO", "AR", "A99", "V", "VE"]

# Coastal high hazard zone codes
COASTAL_ZONES = ["V", "VE"]
