"""
Tests for PDF utility helpers used in report generation.
"""

from __future__ import annotations

import builtins
import sys
import types
from pathlib import Path

import pytest

from due_diligence_agent.reporters import pdf_utils


def test_convert_docx_to_pdf_uses_docx2pdf(tmp_path, monkeypatch):
    """Ensure DOCX->PDF conversion uses docx2pdf when available."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")

    def fake_convert(src, out_dir):
        pdf_name = Path(src).with_suffix(".pdf").name
        pdf_path = Path(out_dir) / pdf_name
        pdf_path.write_bytes(b"%PDF-1.4\n%fake")

    fake_module = types.ModuleType("docx2pdf")
    fake_module.convert = fake_convert
    monkeypatch.setitem(sys.modules, "docx2pdf", fake_module)

    pdf_path = tmp_path / "report.pdf"
    result = pdf_utils.convert_docx_to_pdf(str(docx_path), str(pdf_path))

    assert result == str(pdf_path)
    assert pdf_path.exists()


def test_convert_docx_to_pdf_missing_converters(tmp_path, monkeypatch):
    """Raise when no conversion backends are available."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")

    real_import = builtins.__import__

    def fake_import(name, *args, **kwargs):
        if name == "docx2pdf":
            raise ImportError("docx2pdf not installed")
        return real_import(name, *args, **kwargs)

    monkeypatch.setattr(builtins, "__import__", fake_import)
    monkeypatch.setattr(pdf_utils.shutil, "which", lambda *_: None)

    with pytest.raises(ImportError):
        pdf_utils.convert_docx_to_pdf(
            str(docx_path),
            str(tmp_path / "report.pdf")
        )


def test_merge_pdfs(tmp_path):
    """Merge two PDFs into a single file."""
    pypdf = pytest.importorskip("pypdf")

    from pypdf import PdfWriter

    pdf_paths = []
    for idx in range(2):
        writer = PdfWriter()
        writer.add_blank_page(width=72, height=72)
        path = tmp_path / f"input_{idx}.pdf"
        with open(path, "wb") as f:
            writer.write(f)
        pdf_paths.append(str(path))

    output_path = tmp_path / "merged.pdf"
    result = pdf_utils.merge_pdfs(pdf_paths, str(output_path))

    assert result == str(output_path)
    assert output_path.exists()
