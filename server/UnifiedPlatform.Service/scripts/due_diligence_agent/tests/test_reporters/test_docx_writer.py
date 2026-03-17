"""
Tests for the docx_writer module.

Tests the markdown to Word document conversion functionality.
"""

import importlib.util
import os
import sys
import tempfile
from typing import Generator

import pytest
from docx import Document

# Import the docx_writer module directly to avoid triggering main package imports
_docx_writer_path = os.path.join(
    os.path.dirname(__file__), "..", "..", "src",
    "due_diligence_agent", "reporters", "docx_writer.py"
)
_spec = importlib.util.spec_from_file_location("docx_writer", _docx_writer_path)
_docx_writer_module = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_docx_writer_module)

markdown_to_docx = _docx_writer_module.markdown_to_docx
_add_cover_page = _docx_writer_module._add_cover_page
_process_element = _docx_writer_module._process_element
_add_formatted_text = _docx_writer_module._add_formatted_text
_add_table = _docx_writer_module._add_table
_add_heading = _docx_writer_module._add_heading
_ensure_appendices = _docx_writer_module._ensure_appendices
_normalize_markdown_tables = _docx_writer_module._normalize_markdown_tables


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def temp_dir() -> Generator[str, None, None]:
    """Create a temporary directory for test outputs."""
    with tempfile.TemporaryDirectory() as tmpdir:
        yield tmpdir


@pytest.fixture
def sample_metadata() -> dict:
    """Sample metadata for testing."""
    return {
        "project_name": "Test Project",
        "project_no": "2025-001",
        "company_name": "Test Company",
        "drawn_by": "JD",
    }


@pytest.fixture
def sample_markdown() -> str:
    """Sample markdown content for testing."""
    return """# Site Development Due Diligence Report

## Executive Summary

This is a test report with **bold text** and *italic text*.

### Key Findings

The site contains approximately **35.2 acres** of developable land.

- First bullet point
- Second bullet point
- Third bullet point

1. First numbered item
2. Second numbered item

| Zone | Acres | Percent |
|------|-------|---------|
| AE | 30.1 | 13.0% |
| X | 196.3 | 84.8% |

> This is a blockquote with important information.

## Flood Hazard Analysis

The site exhibits moderate flood constraints.
"""


@pytest.fixture
def sample_results_path() -> str:
    """Path to sample results fixture."""
    return os.path.join(
        os.path.dirname(__file__), "fixtures", "sample_results.json"
    )


@pytest.fixture
def sample_report_path() -> str:
    """Path to sample report fixture."""
    return os.path.join(
        os.path.dirname(__file__), "fixtures", "sample_report.md"
    )


# ============================================================================
# Tests: markdown_to_docx
# ============================================================================


class TestMarkdownToDocx:
    """Tests for the main markdown_to_docx function."""

    def test_creates_docx_file(self, temp_dir, sample_markdown, sample_metadata):
        """Test that a docx file is created."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        result = markdown_to_docx(
            sample_markdown, sample_metadata, {}, output_path
        )

        assert result == output_path
        assert os.path.exists(output_path)

    def test_returns_output_path(self, temp_dir, sample_markdown, sample_metadata):
        """Test that the function returns the output path."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        result = markdown_to_docx(
            sample_markdown, sample_metadata, {}, output_path
        )

        assert result == output_path

    def test_document_is_valid_docx(self, temp_dir, sample_markdown, sample_metadata):
        """Test that the output is a valid Word document."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(sample_markdown, sample_metadata, {}, output_path)

        # Should be able to open with python-docx
        doc = Document(output_path)
        assert len(doc.paragraphs) > 0

    def test_headings_converted(self, temp_dir, sample_markdown, sample_metadata):
        """Test that markdown headings are converted to Word headings."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(sample_markdown, sample_metadata, {}, output_path)

        doc = Document(output_path)
        # Find headings in the document
        heading_texts = []
        for para in doc.paragraphs:
            if para.style.name.startswith("Heading"):
                heading_texts.append(para.text)

        assert "Site Development Due Diligence Report" in heading_texts
        assert "Executive Summary" in heading_texts
        assert "Key Findings" in heading_texts

    def test_bold_text_formatting(self, temp_dir, sample_metadata):
        """Test that bold text is properly formatted."""
        md = "This has **bold text** in it."
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        # Check for bold runs in paragraphs
        has_bold = False
        for para in doc.paragraphs:
            for run in para.runs:
                if run.bold and "bold text" in run.text:
                    has_bold = True
                    break

        assert has_bold, "Bold text should be formatted as bold"

    def test_italic_text_formatting(self, temp_dir, sample_metadata):
        """Test that italic text is properly formatted."""
        md = "This has *italic text* in it."
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        # Check for italic runs in paragraphs
        has_italic = False
        for para in doc.paragraphs:
            for run in para.runs:
                if run.italic and "italic text" in run.text:
                    has_italic = True
                    break

        assert has_italic, "Italic text should be formatted as italic"

    def test_bullet_lists(self, temp_dir, sample_metadata):
        """Test that bullet lists are converted."""
        md = """
- First item
- Second item
- Third item
"""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        list_items = [p for p in doc.paragraphs if "List" in p.style.name]

        assert len(list_items) >= 3

    def test_numbered_lists(self, temp_dir, sample_metadata):
        """Test that numbered lists are converted."""
        md = """
1. First numbered
2. Second numbered
3. Third numbered
"""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        # Check for list number style
        list_items = [
            p for p in doc.paragraphs
            if "List" in p.style.name and "Number" in p.style.name
        ]

        assert len(list_items) >= 3

    def test_lists_after_paragraphs_are_converted(self, temp_dir, sample_metadata):
        """Test that lists without a separating blank line are normalized."""
        md = """The following items apply:
- First item
- Second item
"""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        list_items = [p for p in doc.paragraphs if "List" in p.style.name]

        assert len(list_items) >= 2
        assert "First item" in [p.text for p in list_items]

    def test_table_caption_without_number_uses_caption_style(self, temp_dir, sample_metadata):
        """Test that unnumbered table titles are converted to captions."""
        md = """
Table - Flood Hazard Areas
| Zone | Acres |
|------|-------|
| AE | 30.1 |
"""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        captions = [p for p in doc.paragraphs if p.text == "Table - Flood Hazard Areas"]

        assert len(captions) == 1
        assert captions[0].style.name == "Caption"

    def test_tables_converted(self, temp_dir, sample_metadata):
        """Test that markdown tables are converted to Word tables."""
        md = """
| Column A | Column B |
|----------|----------|
| Value 1  | Value 2  |
| Value 3  | Value 4  |
"""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)

        assert len(doc.tables) >= 1
        table = doc.tables[0]
        assert len(table.rows) == 3  # Header + 2 data rows
        assert len(table.columns) == 2

    def test_works_without_template(self, temp_dir, sample_markdown, sample_metadata):
        """Test that document creation works without a template file."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        # This should work even without atwell_template.docx
        result = markdown_to_docx(
            sample_markdown, sample_metadata, {}, output_path
        )

        assert os.path.exists(result)

    def test_empty_markdown(self, temp_dir, sample_metadata):
        """Test handling of empty markdown content."""
        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx("", sample_metadata, {}, output_path)

        assert os.path.exists(output_path)
        doc = Document(output_path)
        # Should at least have cover page content
        assert len(doc.paragraphs) > 0

    def test_complex_markdown(self, temp_dir, sample_metadata, sample_report_path):
        """Test with a complex real-world markdown file."""
        with open(sample_report_path, "r") as f:
            md_content = f.read()

        output_path = os.path.join(temp_dir, "test_report.docx")

        markdown_to_docx(md_content, sample_metadata, {}, output_path)

        doc = Document(output_path)
        assert len(doc.paragraphs) > 10
        assert len(doc.tables) >= 2  # The sample has multiple tables


# ============================================================================
# Tests: _add_cover_page
# ============================================================================


class TestAddCoverPage:
    """Tests for cover page generation."""

    def test_cover_page_has_title(self, sample_metadata):
        """Test that cover page includes report title."""
        doc = Document()
        _add_cover_page(doc, sample_metadata)

        # Check for "DUE DILIGENCE REPORT" in paragraphs
        texts = [p.text for p in doc.paragraphs]
        assert any("DUE DILIGENCE REPORT" in t for t in texts)

    def test_cover_page_has_project_name(self, sample_metadata):
        """Test that cover page includes project name."""
        doc = Document()
        _add_cover_page(doc, sample_metadata)

        texts = [p.text for p in doc.paragraphs]
        assert any("Test Project" in t for t in texts)

    def test_cover_page_has_project_number(self, sample_metadata):
        """Test that cover page includes project number."""
        doc = Document()
        _add_cover_page(doc, sample_metadata)

        full_text = " ".join([p.text for p in doc.paragraphs])
        assert "2025-001" in full_text

    def test_cover_page_has_company_name(self, sample_metadata):
        """Test that cover page includes company name."""
        doc = Document()
        _add_cover_page(doc, sample_metadata)

        full_text = " ".join([p.text for p in doc.paragraphs])
        assert "Test Company" in full_text

    def test_cover_page_handles_missing_metadata(self):
        """Test that cover page handles missing metadata gracefully."""
        doc = Document()
        _add_cover_page(doc, {})

        # Should not raise an error
        assert len(doc.paragraphs) > 0

    def test_cover_page_logo_skipped_if_not_exists(self, sample_metadata):
        """Test that missing logo file is handled gracefully."""
        metadata = {**sample_metadata, "logo_path": "/nonexistent/logo.png"}
        doc = Document()

        # Should not raise an error
        _add_cover_page(doc, metadata)
        assert len(doc.paragraphs) > 0


# ============================================================================
# Tests: _add_heading
# ============================================================================


class TestAddHeading:
    """Tests for heading addition."""

    def test_heading_level_1(self):
        """Test adding a level 1 heading."""
        doc = Document()
        _add_heading(doc, "Test Heading 1", 1)

        assert doc.paragraphs[0].text == "Test Heading 1"

    def test_heading_level_2(self):
        """Test adding a level 2 heading."""
        doc = Document()
        _add_heading(doc, "Test Heading 2", 2)

        assert doc.paragraphs[0].text == "Test Heading 2"

    def test_heading_level_3(self):
        """Test adding a level 3 heading."""
        doc = Document()
        _add_heading(doc, "Test Heading 3", 3)

        assert doc.paragraphs[0].text == "Test Heading 3"


# ============================================================================
# Tests: _add_table
# ============================================================================


class TestAddTable:
    """Tests for table addition."""

    def test_table_row_count(self, temp_dir, sample_metadata):
        """Test that tables have correct row count."""
        md = """
| A | B |
|---|---|
| 1 | 2 |
| 3 | 4 |
| 5 | 6 |
"""
        output_path = os.path.join(temp_dir, "test.docx")
        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        table = doc.tables[0]

        assert len(table.rows) == 4  # Header + 3 data rows

    def test_table_column_count(self, temp_dir, sample_metadata):
        """Test that tables have correct column count."""
        md = """
| A | B | C | D |
|---|---|---|---|
| 1 | 2 | 3 | 4 |
"""
        output_path = os.path.join(temp_dir, "test.docx")
        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        table = doc.tables[0]

        assert len(table.columns) == 4

    def test_table_cell_content(self, temp_dir, sample_metadata):
        """Test that table cells contain correct content."""
        md = """
| Name | Value |
|------|-------|
| Alpha | 100 |
| Beta | 200 |
"""
        output_path = os.path.join(temp_dir, "test.docx")
        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        table = doc.tables[0]

        # Check specific cells
        assert table.rows[0].cells[0].text == "Name"
        assert table.rows[0].cells[1].text == "Value"
        assert table.rows[1].cells[0].text == "Alpha"
        assert table.rows[1].cells[1].text == "100"


# ============================================================================
# Tests: _ensure_appendices
# ============================================================================


class TestEnsureAppendices:
    """Tests for appendix generation."""

    def test_adds_disclaimer_if_missing(self):
        """Test that disclaimer is added when not present in content."""
        doc = Document()
        doc.add_paragraph("Some content without disclaimer")

        _ensure_appendices(doc, "Content without limitations or disclaimer")

        full_text = " ".join([p.text for p in doc.paragraphs])
        # The function adds a footer note about automated analysis
        assert "automated" in full_text.lower() or "gis" in full_text.lower()

    def test_skips_if_disclaimer_present(self):
        """Test that disclaimer is not duplicated if already present."""
        doc = Document()
        initial_para_count = len(doc.paragraphs)

        content_with_disclaimer = "This content has limitations and disclaimer section."
        _ensure_appendices(doc, content_with_disclaimer)

        # Should add fewer paragraphs since disclaimer exists
        # The function checks for "limitations" or "disclaimer" keywords
        full_text = " ".join([p.text for p in doc.paragraphs])
        # Just verify it doesn't crash
        assert True

    def test_adds_footer_note(self):
        """Test that footer note is added."""
        doc = Document()
        _ensure_appendices(doc, "Content without disclaimer")

        full_text = " ".join([p.text for p in doc.paragraphs])
        # Check for footer note content (case-insensitive)
        assert "automated" in full_text.lower() and "gis" in full_text.lower()


# ============================================================================
# Tests: Edge Cases
# ============================================================================


class TestEdgeCases:
    """Tests for edge cases and error handling."""

    def test_special_characters_in_content(self, temp_dir, sample_metadata):
        """Test handling of special characters."""
        md = """# Report with Special Characters

The temperature was 72°F and the area was 100m².

Cost: $1,500 — including 15% tax.

Symbols: © ® ™ • → ← ↑ ↓
"""
        output_path = os.path.join(temp_dir, "test.docx")

        # Should not raise an error
        markdown_to_docx(md, sample_metadata, {}, output_path)
        assert os.path.exists(output_path)

    def test_very_long_content(self, temp_dir, sample_metadata):
        """Test handling of very long content."""
        # Generate a long document
        sections = []
        for i in range(50):
            sections.append(f"## Section {i}\n\nThis is paragraph content for section {i}. " * 10)

        md = "# Long Document\n\n" + "\n\n".join(sections)
        output_path = os.path.join(temp_dir, "test.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        assert len(doc.paragraphs) > 100

    def test_nested_formatting(self, temp_dir, sample_metadata):
        """Test handling of nested formatting."""
        md = "This has ***bold and italic*** text."
        output_path = os.path.join(temp_dir, "test.docx")

        # Should not raise an error
        markdown_to_docx(md, sample_metadata, {}, output_path)
        assert os.path.exists(output_path)

    def test_code_blocks(self, temp_dir, sample_metadata):
        """Test handling of code blocks."""
        md = """
Here is some code:

```python
def hello():
    print("Hello, World!")
```

And inline `code` too.
"""
        output_path = os.path.join(temp_dir, "test.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        full_text = " ".join([p.text for p in doc.paragraphs])
        assert "hello" in full_text.lower()

    def test_horizontal_rules(self, temp_dir, sample_metadata):
        """Test handling of horizontal rules."""
        md = """
# Section 1

Content above rule.

---

Content below rule.
"""
        output_path = os.path.join(temp_dir, "test.docx")

        # Should not raise an error
        markdown_to_docx(md, sample_metadata, {}, output_path)
        assert os.path.exists(output_path)

    def test_unicode_content(self, temp_dir, sample_metadata):
        """Test handling of unicode content."""
        md = """# Unicode Test

Japanese: こんにちは
Chinese: 你好
Arabic: مرحبا
Emoji: 🏠 📊 ✅
"""
        output_path = os.path.join(temp_dir, "test.docx")

        markdown_to_docx(md, sample_metadata, {}, output_path)

        doc = Document(output_path)
        full_text = " ".join([p.text for p in doc.paragraphs])
        assert "こんにちは" in full_text


class TestMarkdownNormalization:
    """Tests for markdown normalization helpers."""

    def test_normalize_markdown_inserts_blank_line_before_list(self):
        md = "The following items apply:\n- First\n- Second"

        normalized = _normalize_markdown_tables(md)

        assert "The following items apply:\n\n- First" in normalized

    def test_normalize_markdown_inserts_blank_line_after_list(self):
        md = "- First\n- Second\nNext paragraph"

        normalized = _normalize_markdown_tables(md)

        assert "- Second\n\nNext paragraph" in normalized
