"""
Markdown to Word document conversion with Atwell branding.

Uses the markdown -> HTML -> BeautifulSoup -> python-docx pipeline
for robust parsing of all markdown elements including inline formatting.
"""

import logging
import os
import re
import importlib.util
import sys
from typing import Dict, Optional
from copy import deepcopy

import markdown
from bs4 import BeautifulSoup, NavigableString
from docx import Document
from docx.enum.section import WD_SECTION
from docx.shared import Inches, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH

try:
    from .cover_template import cover_template_exists, fill_cover_template
except ImportError:
    _cover_template_path = os.path.join(os.path.dirname(__file__), "cover_template.py")
    _cover_template_spec = importlib.util.spec_from_file_location(
        "due_diligence_agent.reporters.cover_template",
        _cover_template_path,
    )
    _cover_template_module = importlib.util.module_from_spec(_cover_template_spec)
    sys.modules["due_diligence_agent.reporters.cover_template"] = _cover_template_module
    _cover_template_spec.loader.exec_module(_cover_template_module)
    cover_template_exists = _cover_template_module.cover_template_exists
    fill_cover_template = _cover_template_module.fill_cover_template

try:
    from docxcompose.composer import Composer
except ImportError:
    Composer = None

logger = logging.getLogger(__name__)

# Caption patterns: "Table 2.1 - Title" or "Table - Title"
_TABLE_CAPTION_RE = re.compile(
    r"^Table(?:\s+\d+(?:\.\d+)?)?\s*[-:\u2013\u2014]\s+.+",
    flags=re.IGNORECASE
)

# Path to optional template with Atwell branding
TEMPLATE_PATH = os.path.join(
    os.path.dirname(__file__), "templates", "atwell_template.docx"
)


def markdown_to_docx(
    md_content: str,
    metadata: Dict[str, str],
    exhibit_paths: Dict[str, str],
    output_path: str
) -> str:
    """
    Convert markdown report to Atwell-branded Word document.

    Args:
        md_content: Markdown content from LLM.
        metadata: Project metadata for cover page.
        exhibit_paths: Dict mapping exhibit IDs to file paths.
        output_path: Path for output .docx file.

    Returns:
        Path to created document.
    """
    # Load template if available, otherwise create blank document
    if os.path.exists(TEMPLATE_PATH):
        logger.info(f"Using template: {TEMPLATE_PATH}")
        doc = Document(TEMPLATE_PATH)
    else:
        logger.info("No template found, creating document with default styles")
        doc = Document()
        _setup_default_styles(doc)

    if Composer is None:
        _add_cover_page(doc, metadata)

    normalized_md = _normalize_markdown_tables(md_content)

    # Convert markdown to HTML with extensions for tables
    html = markdown.markdown(
        normalized_md,
        extensions=['tables', 'fenced_code', 'sane_lists']
    )
    soup = BeautifulSoup(html, 'html.parser')

    # Process each top-level element
    for element in soup.children:
        _process_element(element, doc, exhibit_paths)

    # Add appendix with data sources and limitations if not in content
    _ensure_appendices(doc, normalized_md)

    if Composer is not None:
        cover_doc = _build_cover_document(metadata)
        composed_doc = _compose_cover_and_content(cover_doc, doc)
        if composed_doc is not None:
            composed_doc.save(output_path)
        else:
            doc.save(output_path)
    else:
        doc.save(output_path)

    logger.info(f"Saved Word document to {output_path}")
    return output_path


def _setup_default_styles(doc: Document) -> None:
    """
    Set up basic styles when no template is available.

    When an atwell_template.docx exists, these styles should be
    pre-defined in that template instead.
    """
    # Basic document setup - styles are mostly handled by Word defaults
    # The template approach is preferred for full branding control
    pass


def _add_default_cover_content(doc: Document, metadata: Dict[str, str]) -> None:
    """Add the default cover content to a document."""
    # Logo if provided and exists
    logo_path = metadata.get("logo_path")
    if logo_path and os.path.exists(logo_path):
        try:
            doc.add_picture(logo_path, width=Inches(2.5))
            doc.add_paragraph()
        except Exception as e:
            logger.warning(f"Could not add logo: {e}")

    # Title
    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = title.add_run("DUE DILIGENCE REPORT")
    run.bold = True
    run.font.size = Pt(28)

    doc.add_paragraph()

    # Project name
    project_name = doc.add_paragraph()
    project_name.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = project_name.add_run(metadata.get("ProjectName", metadata.get("project_name", "")))
    run.bold = True
    run.font.size = Pt(18)

    doc.add_paragraph()
    doc.add_paragraph()

    # Project details
    details = [
        ("Project Number", metadata.get("ProjectNumber", metadata.get("project_no", "TBD"))),
        ("Prepared By", metadata.get("CompanyName", metadata.get("company_name", "ATWELL"))),
        ("Drawn By", metadata.get("DrawnBy", metadata.get("drawn_by", "AI"))),
    ]

    for label, value in details:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.add_run(f"{label}: ").bold = True
        p.add_run(value)


def _build_cover_document(metadata: Dict[str, str]) -> Document:
    """Create a cover document using the template if available."""
    if cover_template_exists() and Composer is not None:
        logger.info("Using cover template")
        cover_doc = fill_cover_template(metadata)
        if cover_doc:
            return cover_doc

    logger.info("No cover template found, generating default cover")
    cover_doc = Document()
    _add_default_cover_content(cover_doc, metadata)
    return cover_doc


def _ensure_cover_section_break(cover_doc: Document) -> None:
    """Ensure the cover ends with a section break for header/footer isolation."""
    if len(cover_doc.sections) > 1:
        return
    cover_doc.add_section(WD_SECTION.NEW_PAGE)


def _clear_section_header_footer_refs(section) -> None:
    """Remove header/footer references from a section."""
    sect_pr = section._sectPr
    refs = sect_pr.xpath("./w:headerReference|./w:footerReference")
    for ref in refs:
        ref.getparent().remove(ref)


def _get_part_relationship(doc: Document, part):
    """Find the relationship object for a part in a document."""
    for rel in doc.part.rels.values():
        if hasattr(rel, "target_part") and rel.target_part == part:
            return rel
    return None


def _copy_section_layout(src_section, dst_section) -> None:
    """Copy page setup and header/footer flags from one section to another."""
    dst_section.page_width = src_section.page_width
    dst_section.page_height = src_section.page_height
    dst_section.orientation = src_section.orientation
    dst_section.left_margin = src_section.left_margin
    dst_section.right_margin = src_section.right_margin
    dst_section.top_margin = src_section.top_margin
    dst_section.bottom_margin = src_section.bottom_margin
    dst_section.gutter = src_section.gutter
    dst_section.header_distance = src_section.header_distance
    dst_section.footer_distance = src_section.footer_distance
    dst_section.different_first_page_header_footer = (
        src_section.different_first_page_header_footer
    )


def _apply_hdrftr_part(
    composer: "Composer",
    src_doc: Document,
    src_hdrftr,
    dst_section,
    is_header: bool
) -> None:
    """Apply a header/footer part from the source section to the destination."""
    if not src_hdrftr._has_definition:
        return

    rel = _get_part_relationship(src_doc, src_hdrftr.part)
    if rel is None:
        return
    new_rel = composer.add_relationship(src_doc.part, composer.doc.part, rel)

    if is_header:
        dst_section._sectPr.add_headerReference(
            src_hdrftr._hdrftr_index,
            new_rel.rId
        )
    else:
        dst_section._sectPr.add_footerReference(
            src_hdrftr._hdrftr_index,
            new_rel.rId
        )


def _apply_report_section_template(
    composer: "Composer",
    content_doc: Document
) -> None:
    """Apply report template headers/footers to all non-cover sections."""
    if len(composer.doc.sections) < 2:
        return

    src_section = content_doc.sections[0]
    composer.doc.settings.odd_and_even_pages_header_footer = (
        content_doc.settings.odd_and_even_pages_header_footer
    )
    for idx in range(1, len(composer.doc.sections)):
        dst_section = composer.doc.sections[idx]
        _copy_section_layout(src_section, dst_section)
        _clear_section_header_footer_refs(dst_section)

        _apply_hdrftr_part(composer, content_doc, src_section.header, dst_section, True)
        _apply_hdrftr_part(composer, content_doc, src_section.first_page_header, dst_section, True)
        _apply_hdrftr_part(composer, content_doc, src_section.even_page_header, dst_section, True)
        _apply_hdrftr_part(composer, content_doc, src_section.footer, dst_section, False)
        _apply_hdrftr_part(composer, content_doc, src_section.first_page_footer, dst_section, False)
        _apply_hdrftr_part(composer, content_doc, src_section.even_page_footer, dst_section, False)


def _replace_style_from_template(
    composed_doc: Document,
    template_doc: Document,
    style_name: str
) -> None:
    """Replace a style in the composed doc with the template version."""
    try:
        template_style = template_doc.styles[style_name]
    except KeyError:
        return

    style_id = template_style.style_id
    template_style_el = template_doc.styles.element.get_by_id(style_id)
    if template_style_el is None:
        return

    composed_styles = composed_doc.styles.element
    existing = composed_styles.get_by_id(style_id)
    if existing is not None:
        composed_styles.remove(existing)
    composed_styles.append(deepcopy(template_style_el))


def _compose_cover_and_content(
    cover_doc: Document,
    content_doc: Document
) -> Optional[Document]:
    """Compose cover and report documents while preserving headers/footers."""
    if Composer is None:
        return None

    _ensure_cover_section_break(cover_doc)
    composer = Composer(cover_doc)
    composer.append(content_doc)
    _apply_report_section_template(composer, content_doc)
    _replace_style_from_template(composer.doc, content_doc, "Heading 1")
    return composer.doc


def _add_cover_page(doc: Document, metadata: Dict[str, str]) -> None:
    """
    Add cover page with project information.

    Cover templates are handled by the composer path. This inline helper
    always generates the default cover and adds a page break.
    """
    if cover_template_exists():
        logger.warning(
            "Cover template detected; inline cover uses default layout."
        )

    _add_default_cover_content(doc, metadata)
    doc.add_page_break()


def _process_element(
    element,
    doc: Document,
    exhibit_paths: Dict[str, str]
) -> None:
    """Process a single HTML element and add to document."""
    # Skip empty text nodes
    if isinstance(element, NavigableString):
        text = str(element).strip()
        if text:
            doc.add_paragraph(text)
        return

    # Skip if no tag name (shouldn't happen with BeautifulSoup)
    if not hasattr(element, 'name') or element.name is None:
        return

    # Headings
    if element.name == 'h1':
        _add_heading(doc, element.get_text(), 1)

    elif element.name == 'h2':
        _add_heading(doc, element.get_text(), 2)

    elif element.name == 'h3':
        _add_heading(doc, element.get_text(), 3)

    elif element.name in ('h4', 'h5', 'h6'):
        _add_heading(doc, element.get_text(), 3)  # Treat as h3

    # Paragraphs
    elif element.name == 'p':
        text = element.get_text().strip()
        if _is_table_caption(text):
            _add_caption(doc, text)
        else:
            p = doc.add_paragraph()
            _add_formatted_text(p, element)

    # Unordered lists
    elif element.name == 'ul':
        for li in element.find_all('li', recursive=False):
            p = doc.add_paragraph(style='List Bullet')
            _add_formatted_text(p, li)

    # Ordered lists
    elif element.name == 'ol':
        for li in element.find_all('li', recursive=False):
            p = doc.add_paragraph(style='List Number')
            _add_formatted_text(p, li)

    # Tables
    elif element.name == 'table':
        _add_table(element, doc)

    # Blockquotes
    elif element.name == 'blockquote':
        for child in element.children:
            if hasattr(child, 'get_text'):
                p = doc.add_paragraph()
                p.paragraph_format.left_indent = Inches(0.5)
                run = p.add_run(child.get_text())
                run.italic = True

    # Horizontal rules
    elif element.name == 'hr':
        doc.add_paragraph("_" * 50)

    # Pre/code blocks
    elif element.name == 'pre':
        code = element.get_text()
        p = doc.add_paragraph()
        run = p.add_run(code)
        run.font.name = 'Consolas'
        run.font.size = Pt(9)

    # Divs or other containers - process children
    elif element.name in ('div', 'section', 'article'):
        for child in element.children:
            _process_element(child, doc, exhibit_paths)


def _add_heading(doc: Document, text: str, level: int) -> None:
    """Add a heading with the appropriate style."""
    # Use built-in heading styles
    style_name = f'Heading {level}'
    try:
        doc.add_paragraph(text, style=style_name)
    except KeyError:
        # Fallback if style doesn't exist
        p = doc.add_paragraph(text)
        p.runs[0].bold = True
        if level == 1:
            p.runs[0].font.size = Pt(18)
        elif level == 2:
            p.runs[0].font.size = Pt(14)
        else:
            p.runs[0].font.size = Pt(12)


def _add_formatted_text(paragraph, element) -> None:
    """
    Add text with inline formatting (bold, italic, code) to a paragraph.

    Recursively processes child elements to handle nested formatting.
    """
    for child in element.children:
        if isinstance(child, NavigableString):
            text = str(child)
            if text:
                paragraph.add_run(text)

        elif child.name in ('strong', 'b'):
            run = paragraph.add_run(child.get_text())
            run.bold = True

        elif child.name in ('em', 'i'):
            run = paragraph.add_run(child.get_text())
            run.italic = True

        elif child.name == 'code':
            run = paragraph.add_run(child.get_text())
            run.font.name = 'Consolas'

        elif child.name == 'a':
            # Links - just show the text (Word hyperlinks are complex)
            run = paragraph.add_run(child.get_text())
            run.underline = True

        elif child.name == 'br':
            paragraph.add_run('\n')

        else:
            # For any other nested elements, recurse
            _add_formatted_text(paragraph, child)


def _add_table(table_element, doc: Document) -> None:
    """Convert HTML table to Word table."""
    rows = table_element.find_all('tr')
    if not rows:
        return

    # Count columns from first row (header or data)
    first_row_cells = rows[0].find_all(['th', 'td'])
    num_cols = len(first_row_cells)

    if num_cols == 0:
        return

    # Create table
    table = doc.add_table(rows=len(rows), cols=num_cols)
    table.style = 'Table Grid'

    for i, row in enumerate(rows):
        cells = row.find_all(['th', 'td'])
        for j, cell in enumerate(cells):
            if j < num_cols:
                cell_text = cell.get_text().strip()
                table.rows[i].cells[j].text = cell_text

                # Bold header cells
                if cell.name == 'th':
                    for paragraph in table.rows[i].cells[j].paragraphs:
                        for run in paragraph.runs:
                            run.bold = True

    # Prevent row splitting; keep rows together with the next row when possible
    for i, row in enumerate(table.rows):
        row.allow_break_across_pages = False
        if i < len(table.rows) - 1:
            for cell in row.cells:
                for paragraph in cell.paragraphs:
                    paragraph.paragraph_format.keep_with_next = True
                    paragraph.paragraph_format.keep_together = True

    # Add spacing after table
    doc.add_paragraph()


def _add_caption(doc: Document, text: str) -> None:
    """Add a table caption paragraph."""
    try:
        p = doc.add_paragraph(text, style='Caption')
    except KeyError:
        p = doc.add_paragraph(text)
        for run in p.runs:
            run.bold = True
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.keep_together = True


def _is_table_caption(text: str) -> bool:
    """Check if text matches a table caption pattern."""
    return bool(_TABLE_CAPTION_RE.match(text))


def _looks_like_table_row(line: str) -> bool:
    """Heuristic to identify markdown table rows."""
    stripped = line.strip()
    if not stripped or "|" not in stripped:
        return False
    return stripped.startswith("|") or stripped.endswith("|")


def _looks_like_list_item(line: str) -> bool:
    """Heuristic to identify markdown unordered and ordered list items."""
    stripped = line.strip()
    if not stripped:
        return False
    if re.match(r"^[-*+]\s+.+", stripped):
        return True
    return bool(re.match(r"^\d+[.)]\s+.+", stripped))


def _normalize_markdown_tables(md_content: str) -> str:
    """Normalize markdown tables and lists so they parse reliably."""
    lines = md_content.splitlines()
    out = []
    in_code_block = False

    for idx, line in enumerate(lines):
        stripped = line.strip()
        next_line = lines[idx + 1] if idx + 1 < len(lines) else ""

        if stripped.startswith("```"):
            in_code_block = not in_code_block
            out.append(line)
            continue

        if not in_code_block and _is_table_caption(stripped):
            out.append(line)
            if _looks_like_table_row(next_line):
                out.append("")
            continue

        if not in_code_block and _looks_like_list_item(line):
            if (
                out
                and out[-1].strip()
                and not _looks_like_list_item(out[-1])
                and not _looks_like_table_row(out[-1])
            ):
                out.append("")

            out.append(line)

            if next_line.strip() and not _looks_like_list_item(next_line):
                out.append("")
            continue

        if not in_code_block and _looks_like_table_row(line):
            if out and out[-1].strip() and not _looks_like_table_row(out[-1]):
                out.append("")

        out.append(line)

    return "\n".join(out)

def _ensure_appendices(doc: Document, md_content: str) -> None:
    """
    Add standard appendices if not already present in content.

    Checks for Appendix sections and adds them if missing.
    """
    content_lower = md_content.lower()

    # Check if limitations disclaimer exists
    if "limitations" not in content_lower and "disclaimer" not in content_lower:
        doc.add_page_break()
        doc.add_paragraph("Limitations and Disclaimer", style='Heading 1')

        disclaimer = doc.add_paragraph()
        disclaimer.add_run(
            "This preliminary due diligence report is based on publicly available "
            "GIS data for the user-specified area of interest. The AI-generated text "
            "in this report is based on the available GIS data obtained for the area. "
            "Expert review of the contents of this report is required. This is not intended "
            "to be a final deliverable."
        ).italic = True
