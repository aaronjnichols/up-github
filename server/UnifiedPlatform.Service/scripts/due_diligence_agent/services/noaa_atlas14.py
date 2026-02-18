import json
import os
import re
from typing import Any, Dict, List, Optional

import geopandas as gpd
import numpy as np
import requests
import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from openpyxl import Workbook
from openpyxl.chart import Reference, ScatterChart, Series
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import inch
from reportlab.platypus import (
    Image,
    PageBreak,
    Paragraph,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)

from ..utils.geo import _load_wgs84_geometry
from ._registry import register_dataset


# Constants
NOAA_API_URL = "https://hdsc.nws.noaa.gov/cgi-bin/hdsc/new/cgi_readH5.py"
STANDARD_DURATIONS = [
    "5-min",
    "10-min",
    "15-min",
    "30-min",
    "60-min",
    "2-hr",
    "3-hr",
    "6-hr",
    "12-hr",
    "24-hr",
    "2-day",
    "3-day",
    "4-day",
    "7-day",
    "10-day",
    "20-day",
    "30-day",
    "45-day",
    "60-day",
]
STANDARD_RETURN_PERIODS = [1, 2, 5, 10, 25, 50, 100, 200, 500, 1000]


def _extract_js_array(content: str, var_name: str) -> Optional[List[List[str]]]:
    """
    Extract JavaScript array from NOAA API response.

    Args:
        content: HTML/JavaScript content from NOAA API
        var_name: Variable name to extract (e.g., 'quantiles', 'upper', 'lower')

    Returns:
        Parsed array as list of lists, or None if not found
    """
    pattern = rf"{var_name}\s*=\s*(\[\[.*?\]\]);"
    match = re.search(pattern, content, re.DOTALL)
    if match:
        array_str = match.group(1)
        array_str = array_str.replace("'", '"')
        try:
            return json.loads(array_str)
        except json.JSONDecodeError:
            return None
    return None


def _download_noaa_data(latitude: float, longitude: float) -> Dict[str, Any]:
    """
    Download NOAA Atlas 14 precipitation frequency data.

    Args:
        latitude: Latitude in decimal degrees
        longitude: Longitude in decimal degrees

    Returns:
        Dictionary containing location, durations, return periods, and precipitation data
    """
    params = {
        "lat": latitude,
        "lon": longitude,
        "type": "pf",
        "data": "depth",
        "units": "english",
        "series": "pds",
    }

    headers = {
        "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36"
    }

    print(f"Requesting data from NOAA API for {latitude:.4f}, {longitude:.4f}...")

    try:
        response = requests.get(NOAA_API_URL, params=params, headers=headers, timeout=30)

        if response.status_code != 200:
            raise RuntimeError(
                f"NOAA API request failed with HTTP {response.status_code}"
            )

        # Check for access denied message
        if "access denied" in response.text.lower():
            raise RuntimeError("NOAA API access denied")

        # Parse JavaScript arrays from response
        content = response.text

        quantiles = _extract_js_array(content, "quantiles")
        upper = _extract_js_array(content, "upper")
        lower = _extract_js_array(content, "lower")

        if not quantiles:
            raise RuntimeError("Failed to parse NOAA Atlas 14 data from API response")

        print(f"Retrieved data: {len(quantiles)} durations, {len(quantiles[0])} return periods")

        return {
            "location": {"latitude": latitude, "longitude": longitude},
            "durations": STANDARD_DURATIONS,
            "return_periods": STANDARD_RETURN_PERIODS,
            "quantiles": quantiles,
            "upper_bounds": upper,
            "lower_bounds": lower,
        }

    except requests.RequestException as e:
        raise RuntimeError(f"Error accessing NOAA API: {e}") from e


def _create_excel_report(data: Dict[str, Any], output_file: str) -> None:
    """
    Create Excel spreadsheet with DDF/IDF data and charts.

    Args:
        data: NOAA data dictionary from _download_noaa_data
        output_file: Path to output Excel file
    """

    durations = data["durations"]
    return_periods = data["return_periods"]
    quantiles = data["quantiles"]
    lat = data["location"]["latitude"]
    lon = data["location"]["longitude"]

    wb = Workbook()
    ws = wb.active
    ws.title = "NOAA Atlas 14 Data"

    # Header
    ws["A1"] = "NOAA Atlas 14 Precipitation Frequency Estimates"
    ws["A1"].font = Font(bold=True, size=14)
    ws["A2"] = f"Latitude: {lat:.4f}°, Longitude: {lon:.4f}°"
    ws["A2"].font = Font(size=10)
    ws["A3"] = "PDS-based depth-duration-frequency (inches)"
    ws["A3"].font = Font(size=10)

    thin_border = Border(
        left=Side(style="thin"),
        right=Side(style="thin"),
        top=Side(style="thin"),
        bottom=Side(style="thin"),
    )

    # DDF Table
    header_row = 5
    ws.cell(header_row, 1, "Duration")
    ws.cell(header_row, 1).font = Font(bold=True)
    ws.cell(header_row, 1).fill = PatternFill(
        start_color="D9D9D9", end_color="D9D9D9", fill_type="solid"
    )
    ws.cell(header_row, 1).border = thin_border
    ws.cell(header_row, 1).alignment = Alignment(horizontal="center", vertical="center")

    for i, rp in enumerate(return_periods):
        col = i + 2
        cell = ws.cell(header_row, col, f"{rp}-year")
        cell.font = Font(bold=True)
        cell.fill = PatternFill(start_color="D9D9D9", end_color="D9D9D9", fill_type="solid")
        cell.border = thin_border
        cell.alignment = Alignment(horizontal="center", vertical="center")

    for i, duration in enumerate(durations):
        row = header_row + 1 + i
        ws.cell(row, 1, duration)
        ws.cell(row, 1).font = Font(bold=True)
        ws.cell(row, 1).fill = PatternFill(
            start_color="F2F2F2", end_color="F2F2F2", fill_type="solid"
        )
        ws.cell(row, 1).border = thin_border
        ws.cell(row, 1).alignment = Alignment(horizontal="left", vertical="center")

        for j, value_str in enumerate(quantiles[i]):
            col = j + 2
            value = float(value_str)
            cell = ws.cell(row, col, value)
            cell.number_format = "0.00"
            cell.border = thin_border
            cell.alignment = Alignment(horizontal="center", vertical="center")

    ws.column_dimensions["A"].width = 12
    for i in range(len(return_periods)):
        ws.column_dimensions[chr(66 + i)].width = 10

    # Add Chart
    print("Adding chart to Excel...")

    colors_rp = [
        "00B050",
        "FFC000",
        "FF6600",
        "FF0000",
        "FF00FF",
        "C000C0",
        "0000FF",
        "0070C0",
        "00B0F0",
        "404040",
    ]

    # Chart: DDF Curves
    chart = ScatterChart()
    chart.title = "Depth-Duration-Frequency Curves"
    chart.style = 2
    chart.x_axis.title = "Duration"
    chart.y_axis.title = "Precipitation depth (in)"
    chart.height = 12
    chart.width = 18
    chart.legend.position = "r"

    for rp_idx, rp in enumerate(return_periods):
        xvalues = Reference(ws, min_col=1, min_row=7, max_row=6 + len(durations))
        yvalues = Reference(ws, min_col=rp_idx + 2, min_row=6, max_row=6 + len(durations))

        series = Series(yvalues, xvalues, title=f"{rp}-year")
        series.marker.symbol = "none"
        series.graphicalProperties.line.width = 25000
        series.graphicalProperties.line.solidFill = colors_rp[rp_idx]
        series.smooth = True

        chart.series.append(series)

    chart.x_axis.tickLblPos = "low"
    ws.add_chart(chart, "N5")

    wb.save(output_file)
    print(f"Excel file created: {output_file}")


def _create_pdf_report(data: Dict[str, Any], output_file: str) -> None:
    """
    Create PDF report with DDF table and charts.

    Args:
        data: NOAA data dictionary from _download_noaa_data
        output_file: Path to output PDF file
    """

    durations = data["durations"]
    return_periods = data["return_periods"]
    quantiles = data["quantiles"]
    lat = data["location"]["latitude"]
    lon = data["location"]["longitude"]

    quantiles_array = np.array([[float(val) for val in row] for row in quantiles])

    doc = SimpleDocTemplate(
        output_file,
        pagesize=letter,
        topMargin=0.5 * inch,
        bottomMargin=0.5 * inch,
        leftMargin=0.5 * inch,
        rightMargin=0.5 * inch,
    )

    elements = []
    styles = getSampleStyleSheet()

    title_style = ParagraphStyle(
        "CustomTitle",
        parent=styles["Heading1"],
        fontSize=16,
        textColor=colors.black,
        spaceAfter=6,
        alignment=TA_CENTER,
        fontName="Helvetica-Bold",
    )

    subtitle_style = ParagraphStyle(
        "CustomSubtitle",
        parent=styles["Normal"],
        fontSize=10,
        textColor=colors.black,
        spaceAfter=12,
        alignment=TA_CENTER,
    )

    # Page 1: DDF Table
    elements.append(Paragraph("NOAA Atlas 14 Precipitation Frequency Estimates", title_style))
    elements.append(
        Paragraph(f"Latitude: {lat:.4f}°, Longitude: {lon:.4f}°", subtitle_style)
    )
    elements.append(
        Paragraph("PDS-based Depth-Duration-Frequency Table (inches)", subtitle_style)
    )
    elements.append(Spacer(1, 0.2 * inch))

    table_data = [["Duration"] + [f"{rp}-year" for rp in return_periods]]
    for i, duration in enumerate(durations):
        row = [duration] + [f"{float(quantiles[i][j]):.2f}" for j in range(len(return_periods))]
        table_data.append(row)

    table = Table(table_data, repeatRows=1)
    table.setStyle(
        TableStyle(
            [
                ("BACKGROUND", (0, 0), (-1, 0), colors.grey),
                ("TEXTCOLOR", (0, 0), (-1, 0), colors.whitesmoke),
                ("ALIGN", (0, 0), (-1, 0), "CENTER"),
                ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"),
                ("FONTSIZE", (0, 0), (-1, 0), 9),
                ("BACKGROUND", (0, 1), (0, -1), colors.lightgrey),
                ("FONTNAME", (0, 1), (0, -1), "Helvetica-Bold"),
                ("FONTSIZE", (0, 1), (0, -1), 8),
                ("ALIGN", (1, 1), (-1, -1), "CENTER"),
                ("FONTSIZE", (1, 1), (-1, -1), 8),
                ("GRID", (0, 0), (-1, -1), 0.5, colors.black),
            ]
        )
    )

    elements.append(table)
    elements.append(PageBreak())

    # Page 2: Charts
    print("Creating charts for PDF...")

    fig, (ax1, ax2) = plt.subplots(2, 1, figsize=(8, 10))
    fig.suptitle(
        f"PDS-based depth-duration-frequency (DDF) curves\n"
        f"Latitude: {lat:.4f}°, Longitude: {lon:.4f}°",
        fontsize=12,
        fontweight="bold",
    )

    colors_rp = [
        "#00B050",
        "#FFC000",
        "#FF6600",
        "#FF0000",
        "#FF00FF",
        "#C000C0",
        "#0000FF",
        "#0070C0",
        "#00B0F0",
        "#404040",
    ]

    x_positions = np.arange(len(durations))
    for rp_idx, rp in enumerate(return_periods):
        depths = quantiles_array[:, rp_idx]
        ax1.plot(
            x_positions,
            depths,
            "-",
            linewidth=2,
            color=colors_rp[rp_idx],
            label=f"{rp}",
        )

    ax1.set_xlabel("Duration", fontsize=10)
    ax1.set_ylabel("Precipitation depth (in)", fontsize=10)
    ax1.set_xticks(x_positions)
    ax1.set_xticklabels(durations, rotation=45, ha="right", fontsize=7)
    ax1.grid(True, alpha=0.3)
    ax1.legend(
        title="Average recurrence\ninterval (years)",
        loc="upper left",
        fontsize=7,
        title_fontsize=7,
    )

    # NOAA Atlas 14 official color scheme for duration legend
    colors_dur = [
        "#C0C0C0",  # 5-min: gray
        "#00B050",  # 10-min: green
        "#FFFF00",  # 15-min: yellow
        "#FFA500",  # 30-min: orange
        "#FF0000",  # 60-min: red
        "#FF00FF",  # 2-hr: magenta
        "#800080",  # 3-hr: purple
        "#0000FF",  # 6-hr: blue
        "#00BFFF",  # 12-hr: light blue
        "#00FFFF",  # 24-hr: cyan
        "#00B050",  # 2-day: green
        "#FFC000",  # 3-day: gold/yellow
        "#FFA500",  # 4-day: orange
        "#FF0000",  # 7-day: red
        "#800080",  # 10-day: purple
        "#0000FF",  # 20-day: blue
        "#00FFFF",  # 30-day: cyan
        "#808000",  # 45-day: olive/dark yellow
        "#000000",  # 60-day: black
    ]

    for dur_idx in range(len(durations)):
        depths = quantiles_array[dur_idx, :]
        ax2.plot(
            return_periods,
            depths,
            "-",
            linewidth=2,
            color=colors_dur[dur_idx],
            label=durations[dur_idx],
        )

    ax2.set_xlabel("Average recurrence interval (years)", fontsize=10)
    ax2.set_ylabel("Precipitation depth (in)", fontsize=10)
    ax2.set_xscale("log")
    ax2.set_xlim(1, 1000)
    ax2.grid(True, which="both", alpha=0.3)
    ax2.legend(
        title="Duration", loc="upper left", fontsize=6, title_fontsize=7, ncol=2
    )

    plt.tight_layout()
    chart_file = output_file.replace(".pdf", "_charts.png")
    plt.savefig(chart_file, dpi=150, bbox_inches="tight")
    plt.close()

    elements.append(Image(chart_file, width=7 * inch, height=9 * inch))

    doc.build(elements)
    print(f"PDF report created: {output_file}")

    # Clean up temporary chart file
    if os.path.exists(chart_file):
        os.remove(chart_file)


@register_dataset(
    id="NOAA_ATLAS14",
    name="NOAA Precipitation",
    description="Download NOAA Atlas 14 precipitation frequency data (IDF/DDF curves)",
    default_enabled=True,
    options=[],
    result_keys=["noaa_data"]
)
def download_noaa_atlas14(
    aoi_path: str, output_dir: str, generate_excel: bool = True, generate_pdf: bool = True
) -> Dict[str, Any]:
    """
    Download NOAA Atlas 14 precipitation frequency data for an AOI and generate reports.

    Args:
        aoi_path: Path to the AOI file (Shapefile, GeoJSON, etc.)
        output_dir: Directory to save the downloaded data and reports
        generate_excel: Whether to generate Excel report (default: True)
        generate_pdf: Whether to generate PDF report (default: True)

    Returns:
        Dictionary containing:
        - location: dict with latitude/longitude
        - durations: list of duration strings
        - return_periods: list of return period values
        - quantiles: 2D array of precipitation depths
        - upper_bounds: 2D array of upper confidence bounds
        - lower_bounds: 2D array of lower confidence bounds
        - excel_path: path to Excel file (if generated)
        - pdf_path: path to PDF file (if generated)
    """
    # Load AOI and calculate centroid
    print(f"Loading AOI from {aoi_path}...")
    aoi_geom = _load_wgs84_geometry(aoi_path)
    centroid = aoi_geom.centroid

    lat = centroid.y
    lon = centroid.x
    print(f"Centroid: {lat:.6f}°N, {lon:.6f}°W")

    # Download NOAA data
    noaa_data = _download_noaa_data(lat, lon)

    # Create output directory
    os.makedirs(output_dir, exist_ok=True)

    # Generate Excel report
    if generate_excel:
        excel_path = os.path.join(output_dir, "noaa_atlas14.xlsx")
        _create_excel_report(noaa_data, excel_path)
        noaa_data["excel_path"] = excel_path

    # Generate PDF report
    if generate_pdf:
        pdf_path = os.path.join(output_dir, "noaa_atlas14.pdf")
        _create_pdf_report(noaa_data, pdf_path)
        noaa_data["pdf_path"] = pdf_path

    return noaa_data