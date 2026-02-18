"""
Cover page template handling for due diligence reports.

Supports a Word template with placeholder text that gets replaced
with actual project data, or generates a default cover programmatically.
"""

import os
from datetime import datetime
from typing import Dict, Optional

from docx import Document
from docx.shared import Inches, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH

# Path to cover template
COVER_TEMPLATE_PATH = os.path.join(
    os.path.dirname(__file__), "templates", "cover_template.docx"
)

# Placeholder markers used in the template
PLACEHOLDERS = {
    "{{PROJECT_NAME}}": ["ProjectName", "project_name"],
    "{{PROJECT_NUMBER}}": ["ProjectNumber", "project_no"],
    "{{COMPANY_NAME}}": ["CompanyName", "company_name"],
    "{{PREPARED_BY}}": ["DrawnBy", "drawn_by"],
    "{{DATE}}": ["date"],
    "{{COUNTY}}": ["county"],
    "{{STATE}}": ["state"],
}


def fill_cover_template(
    metadata: Dict[str, str],
    output_path: Optional[str] = None
) -> Optional[Document]:
    """
    Fill the cover template with project metadata.

    Args:
        metadata: Project metadata dictionary.
        output_path: Optional path to save the filled template.

    Returns:
        Filled Document object, or None if template doesn't exist.
    """
    if not os.path.exists(COVER_TEMPLATE_PATH):
        return None

    doc = Document(COVER_TEMPLATE_PATH)

    # Add current date if not provided
    if "date" not in metadata:
        metadata["date"] = datetime.now().strftime("%B %d, %Y")

    # Replace placeholders in all paragraphs
    for paragraph in doc.paragraphs:
        _replace_placeholders_in_paragraph(paragraph, metadata)

    # Replace placeholders in tables
    for table in doc.tables:
        for row in table.rows:
            for cell in row.cells:
                for paragraph in cell.paragraphs:
                    _replace_placeholders_in_paragraph(paragraph, metadata)

    # Replace placeholders in headers and footers
    for section in doc.sections:
        for header in [section.header, section.first_page_header]:
            if header:
                for paragraph in header.paragraphs:
                    _replace_placeholders_in_paragraph(paragraph, metadata)
        for footer in [section.footer, section.first_page_footer]:
            if footer:
                for paragraph in footer.paragraphs:
                    _replace_placeholders_in_paragraph(paragraph, metadata)

    if output_path:
        doc.save(output_path)

    return doc


def _replace_placeholders_in_paragraph(
    paragraph,
    metadata: Dict[str, str]
) -> None:
    """Replace placeholder text in a paragraph while preserving formatting."""
    for placeholder, keys in PLACEHOLDERS.items():
        if placeholder in paragraph.text:
            # Handle both single key (string) and multiple keys (list) for backward compatibility
            if isinstance(keys, str):
                keys = [keys]
            
            value = ""
            for key in keys:
                if key in metadata and metadata[key]:
                    value = metadata[key]
                    break
            
            # Handle the replacement across runs to preserve formatting
            _replace_text_preserving_format(paragraph, placeholder, str(value))


def _replace_text_preserving_format(paragraph, old_text: str, new_text: str) -> None:
    """
    Replace text in paragraph while preserving run formatting.

    Handles cases where placeholder spans multiple runs.
    """
    # Simple case: placeholder is within a single run
    for run in paragraph.runs:
        if old_text in run.text:
            run.text = run.text.replace(old_text, new_text)
            return

    # Complex case: placeholder spans multiple runs
    # Rebuild the paragraph text and find the placeholder
    full_text = paragraph.text
    if old_text not in full_text:
        return

    # Find start position
    start_pos = full_text.find(old_text)
    end_pos = start_pos + len(old_text)

    # Track position across runs
    current_pos = 0
    start_run_idx = None
    end_run_idx = None
    start_char_idx = None
    end_char_idx = None

    for i, run in enumerate(paragraph.runs):
        run_start = current_pos
        run_end = current_pos + len(run.text)

        if start_run_idx is None and run_end > start_pos:
            start_run_idx = i
            start_char_idx = start_pos - run_start

        if end_run_idx is None and run_end >= end_pos:
            end_run_idx = i
            end_char_idx = end_pos - run_start
            break

        current_pos = run_end

    if start_run_idx is None or end_run_idx is None:
        return

    # Replace across runs
    if start_run_idx == end_run_idx:
        # Same run
        run = paragraph.runs[start_run_idx]
        run.text = run.text[:start_char_idx] + new_text + run.text[end_char_idx:]
    else:
        # Multiple runs - put replacement in first run, clear others
        paragraph.runs[start_run_idx].text = (
            paragraph.runs[start_run_idx].text[:start_char_idx] + new_text
        )
        for i in range(start_run_idx + 1, end_run_idx):
            paragraph.runs[i].text = ""
        paragraph.runs[end_run_idx].text = (
            paragraph.runs[end_run_idx].text[end_char_idx:]
        )


def create_default_cover_template(output_path: Optional[str] = None) -> Document:
    """
    Create a default cover template with placeholder text.

    This generates a starting template that can be customized in Word.

    Args:
        output_path: Path to save the template. Defaults to COVER_TEMPLATE_PATH.

    Returns:
        Document object with placeholder text.
    """
    doc = Document()

    # Set up page margins
    for section in doc.sections:
        section.top_margin = Inches(1)
        section.bottom_margin = Inches(1)
        section.left_margin = Inches(1.25)
        section.right_margin = Inches(1)

    # Add spacing at top
    for _ in range(3):
        doc.add_paragraph()

    # Company name / logo placeholder
    company = doc.add_paragraph()
    company.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = company.add_run("{{COMPANY_NAME}}")
    run.bold = True
    run.font.size = Pt(24)

    doc.add_paragraph()
    doc.add_paragraph()

    # Report title
    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = title.add_run("DUE DILIGENCE REPORT")
    run.bold = True
    run.font.size = Pt(28)

    doc.add_paragraph()

    # Project name
    project = doc.add_paragraph()
    project.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = project.add_run("{{PROJECT_NAME}}")
    run.bold = True
    run.font.size = Pt(20)

    doc.add_paragraph()
    doc.add_paragraph()
    doc.add_paragraph()

    # Project details table
    table = doc.add_table(rows=3, cols=2)
    table.style = 'Table Grid'

    details = [
        ("Project Number:", "{{PROJECT_NUMBER}}"),
        ("Prepared By:", "{{PREPARED_BY}}"),
        ("Date:", "{{DATE}}"),
    ]

    for i, (label, value) in enumerate(details):
        label_cell = table.rows[i].cells[0]
        value_cell = table.rows[i].cells[1]

        label_cell.text = label
        for paragraph in label_cell.paragraphs:
            for run in paragraph.runs:
                run.bold = True

        value_cell.text = value

    doc.add_paragraph()

    # Add page break after cover
    doc.add_page_break()

    # Save
    save_path = output_path or COVER_TEMPLATE_PATH
    os.makedirs(os.path.dirname(save_path), exist_ok=True)
    doc.save(save_path)

    return doc


def cover_template_exists() -> bool:
    """Check if a cover template file exists."""
    return os.path.exists(COVER_TEMPLATE_PATH)
