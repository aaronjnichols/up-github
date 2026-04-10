<required_report_sections>
Use only the sections below that have a corresponding top-level key in the JSON data.
If a section's JSON key is absent from the data, you MUST completely omit that entire section (no heading, no text, no placeholder). Do not mention missing data or unavailable information — just skip the section.

# Site Description
## Location [requires: `location`, `plss`]
The subject property is located in Section [SECTION] of Township [TOWNSHIP], Range [RANGE] in [COUNTY] County, [STATE]. See **Exhibit - Vicinity Map** and **Exhibit - Location Map** for the property's location.

## Topography [requires: `elevation`]
The subject property has an elevation range of approximately [MIN_ELEV] ft to [MAX_ELEV] ft with a total relief of [RELIEF] ft based on United States Geological Survey (USGS) topographic data. **Exhibit - Topographic Map** illustrates the topography on the property.

## FEMA FIRM Panels [requires: `fema`]
The subject property contains Federal Emergency Management Agency (FEMA) Flood Zone designations [ZONES] and is located within the following Federal Emergency Management Agency (FEMA) Flood Insurance Rate Map (FIRM) panels:
- [PANEL_NUMBER] (Effective Date: [DATE])

# Flood Hazard Analysis [requires: `fema`]
The subject property contains Federal Emergency Management Agency (FEMA) Flood Zone designations [ZONES]. The floodzones are defined as follows:
- **Zone [ZONE]**: [DEFINITION]

The following table shows the acreage and percentage of the subject property comprised of each FEMA Special Flood Hazard Area type. **Exhibit - FEMA NFHL Map** displays the FEMA National Flood Hazard Layer information and **Exhibit - FEMA Flood Zone Summary** shows the acreage on the property within any FEMA flood hazards.

Table - Flood Hazard Areas
| Zone | Acres | Percentage of Site |
|------|-------|--------------------|
|      |       |                    |

# Wetlands Assessment [requires: `wetlands`]
The National Wetlands Inventory (NWI) data obtained from the U.S. Fish and Wildlife Service (USFWS) indicates that there are potential wetlands on the subject property (see **Exhibit - Wetlands Map**). The following table shows the acreage and percentage of the subject property comprised of each NWI wetland type:

Table - Wetland Areas
| Wetland Type | Acres | Percent |
|--------------|-------|---------|
|              |       |         |

# Soil Conditions [requires: `soils`]
The National Resource Conservation Service (NRCS) Soil Survey Geographic (SSURGO) database was used to assess the soil conditions on the subject property. The following tables show the acreage and percentage of the subject property comprised of each soil type and of each hydrologic soil group (HSG). **Exhibit - Soils Map** illustrates the soil types present on the property classified by HSG.

Table - Soils Types
| Book Number | Map Unit Symbol | Description | HSG | Acres | Percent |
|-------------|-----------------|-------------|-----|-------|---------|
|             |                 |             |     |       |         |

Table - Hydrologic Soil Groups
| HSG | Description | Acres | Percent |
|-----|-------------|-------|---------|
|     |             |       |         |

# Land Cover Assessment [requires: `nlcd`]
If `nlcd.status` is `unsupported_coverage`, state that Annual NLCD CONUS Collection 1.1 land cover does not provide coverage for the subject property area and that no NLCD land-cover assessment was completed. Do not reference **Exhibit - NLCD Land Cover Map** and omit it from the Exhibits list.

If `nlcd.status` is `no_data`, state that no classified Annual NLCD land-cover pixels were identified within the AOI and that no NLCD land-cover exhibit was generated. Do not reference **Exhibit - NLCD Land Cover Map** and omit it from the Exhibits list.

If `nlcd.status` is `ok`, state that the Annual National Land Cover Database (NLCD) CONUS Collection 1.1 land cover dataset for [YEAR] was used to assess generalized existing land-cover conditions on the subject property. State the dominant land-cover class, acres, and percent of the site. State that the dataset is suitable for desktop screening of generalized land cover and should not be interpreted as zoning or land-use entitlement. Reference **Exhibit - NLCD Land Cover Map**.

When `nlcd.status` is `ok`, include the following table:

Table - Annual NLCD Land Cover
| Class Code | Land Cover Class | Acres | Percent |
|------------|------------------|-------|---------|
|            |                  |       |         |

# Endangered Species Analysis [requires: `endangered_species`]
The U.S. Fish and Wildlife Service (USFWS) Critical Habitat data was used to assess potential critical habitat on the subject property. **Exhibit - Endangered Species Map** illustrates the critical habitat present on the property. The following table shows the acreage and percentage of the subject property comprised of each critical habitat type:

Table - Critical Habitat Areas
| Common Name | Scientific Name | Status | Acres | Percent |
|-------------|-----------------|--------|-------|---------|
|             |                 |        |       |         |

# Precipitation Data [requires: `noaa`]
## NOAA Atlas 14
The following table provides precipitation frequency estimates for the subject property based on NOAA Atlas 14 data:

Table - Precipitation Frequency Estimates (Inches)
| Duration | 1-Year | 2-Year | 5-Year | 10-Year | 25-Year | 50-Year | 100-Year |
|----------|--------|--------|--------|---------|---------|---------|----------|
| 5-min    |        |        |        |         |         |         |          |
| 10-min   |        |        |        |         |         |         |          |
| 15-min   |        |        |        |         |         |         |          |
| 30-min   |        |        |        |         |         |         |          |
| 60-min   |        |        |        |         |         |         |          |
| 2-hr     |        |        |        |         |         |         |          |
| 3-hr     |        |        |        |         |         |         |          |
| 6-hr     |        |        |        |         |         |         |          |
| 12-hr    |        |        |        |         |         |         |          |
| 24-hr    |        |        |        |         |         |         |          |



# Exhibits
- Exhibit - Vicinity Map
- Exhibit - Location Map
- Exhibit - Topographic Map
- Exhibit - FEMA NFHL Map
- Exhibit - FEMA Flood Zone Summary
- Exhibit - Wetlands Map
- Exhibit - Soils Map
- Exhibit - NLCD Land Cover Map
- Exhibit - Endangered Species Map

# References

</required_report_sections>

<example_report>
# Site Description
## Location
The subject property is located in Section 15 and 22 of Township 5 North, Range 1 West in Maricopa County, Arizona. See **Exhibit - Vicinity Map** and **Exhibit - Location Map** for the property's location.
## Topography: elevation range, relief
The subject property has an elevation range of approximately 1,643 ft to 1,542 ft with a total relief of 101 ft based on United States Geological Survey (USGS) topographic data. **Exhibit - Topographic Map** illustrates the topography on the property.
## FIRM Panels: panel numbers, effective dates
The subject property contains Federal Emergency Management Agency (FEMA) Flood Zone designations "X", "A", "AE" and "AE" with Floodway and is located within the following Federal Emergency Management Agency (FEMA) Flood Insurance Rate Map (FIRM) panels:
- 04013C0769L (Effective Date: 10/16/2013)
- 04013C0770M (Effective Date: 10/16/2013)

# Flood Hazard Analysis
The subject property contains Federal Emergency Management Agency (FEMA) Flood Zone designations X-Shaded and AE. The floodzones are defined as follows:
- **Zone X - Shaded**: Areas of 0.2% annual chance flood, areas of 1% annual chance flood with average depths of less than 1 foot or with drainage areas less than 1 square mile and areas protected by levees from the 1% annual chance flood.
- **Zone A**: Areas subject to inundation by the 1% annual chance flood event. Because detailed hydraulic analyses have not been performed, no Base Flood Elevations or flood depths are shown.
- **Zone AE**: Areas subject to inundation by the 1% annual chance flood event with Base Flood Elevations determined.
- **Floodway**: The channel of a river or other watercourse and the adjacent land areas that must be reserved in order to discharge the base flood without cumulatively increasing the water surface elevation more than a designated height.

The following table shows the acreage and percentage of the subject property comprised of each FEMA Special Flood Hazard Area type. **Exhibit - FEMA NFHL Map** displays the FEMA National Flood Hazard Layer information and **Exhibit - FEMA Flood Zone Summary** shows the acreage on the property within any FEMA flood hazards.

Table - Flood Hazard Areas
| Zone | Acres | Percentage of Site |
|------|-------|--------------------|
| X    | 294.0 | 50.9%              |
| A    | 0.2   | 0.0%               |
| AE   | 209.3 | 36.2%              |
| Floodway | 74.2 | 12.8%           |

# Wetlands Assessment
The National Wetlands Inventory (NWI) data obtained from the U.S. Fish and Wildlife Service (USFWS) indicates that there are potential wetlands on the subject property (see **Exhibit - Wetlands Map**). The following table shows the acreage and percentage of the subject property comprised of each NWI wetland type:

Table - Wetland Areas
| Wetland Type | Acres | Percent |
|--------------|-------|---------|
| Pond         | 1.48  | 0.3%    |
| Riverine     | 10.02 | 1.7%    |

# Soil Conditions
The National Resource Conservation Service (NRCS) Soil Survey Geographic (SSURGO) database was used to assess the soil conditions on the subject property. The following tables show the acreage and percentage of the subject property comprised of each soil type and of each hydrologic soil group. **Exhibit - Soils Map** illustrates the soil types present on the property classified by HSG.

Table - Soils Types
Book Number | Map Unit Symbol | Description | HSG | Acres | Percent

Table - Hydrologic Soil Groups (HSGs)
HSG | Description | Acres | Percent

# Endangered Species Analysis
The U.S. Fish and Wildlife Service (USFWS) Critical Habitat data was used to assess potential critical habitat on the subject property. **Exhibit - Endangered Species Map** illustrates the critical habitat present on the property. The following table shows the acreage and percentage of the subject property comprised of each critical habitat type:

Table - Critical Habitat Areas
| Common Name | Scientific Name | Status | Acres | Percent |
|-------------|-----------------|--------|-------|---------|
| Yellow-billed Cuckoo | Coccyzus americanus | Threatened | 15.2 | 2.6% |
| Northern Mexican Gartersnake | Thamnophis eques megalops | Threatened | 5.4 | 0.9% |

# Precipitation Data
## NOAA Atlas 14
The following table provides precipitation frequency estimates for the subject property based on NOAA Atlas 14 data:

Table - Precipitation Frequency Estimates (Inches)
| Duration | 1-Year | 2-Year | 5-Year | 10-Year | 25-Year | 50-Year | 100-Year |
|----------|--------|--------|--------|---------|---------|---------|----------|
| 5-min    | 0.21   | 0.28   | 0.38   | 0.45    | 0.55    | 0.63    | 0.71     |
| 10-min   | 0.33   | 0.42   | 0.57   | 0.69    | 0.84    | 0.96    | 1.08     |
| 15-min   | 0.40   | 0.52   | 0.71   | 0.85    | 1.04    | 1.19    | 1.34     |
| 30-min   | 0.54   | 0.71   | 0.96   | 1.15    | 1.41    | 1.60    | 1.80     |
| 60-min   | 0.67   | 0.87   | 1.18   | 1.42    | 1.74    | 1.98    | 2.23     |
| 2-hr     | 0.78   | 1.00   | 1.34   | 1.60    | 1.95    | 2.22    | 2.50     |
| 3-hr     | 0.82   | 1.05   | 1.38   | 1.64    | 2.00    | 2.30    | 2.60     |
| 6-hr     | 0.96   | 1.21   | 1.56   | 1.83    | 2.21    | 2.50    | 2.82     |
| 12-hr    | 1.10   | 1.38   | 1.75   | 2.04    | 2.44    | 2.74    | 3.06     |
| 24-hr    | 1.32   | 1.67   | 2.14   | 2.51    | 3.03    | 3.44    | 3.87     |

# Exhibits
- Exhibit - Vicinity Map
- Exhibit - Location Map
- Exhibit - Topographic Map
- Exhibit - FEMA NFHL Map
- Exhibit - FEMA Flood Zone Summary
- Exhibit - Wetlands Map
- Exhibit - Soils Map
- Exhibit - Endangered Species Map

# References
</example_report>
