"""
Tests for PDF utility helpers used in report generation.
"""

from __future__ import annotations

import subprocess

import pytest

from due_diligence_agent.reporters import pdf_utils


def test_convert_docx_to_pdf_uses_csharp_converter(tmp_path, monkeypatch):
    """Ensure DOCX->PDF conversion uses the C# converter script."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")
    output_dir = tmp_path / "out"
    output_dir.mkdir()
    pdf_path = output_dir / "report-final.pdf"

    monkeypatch.setattr(pdf_utils, "_resolve_converter_script_path", lambda: r"C:\tools\word-to-pdf.cs")
    observed = {}

    def fake_run(cmd, **kwargs):
        observed["cmd"] = cmd
        observed["kwargs"] = kwargs
        produced_pdf = docx_path.with_suffix(".pdf")
        produced_pdf.write_bytes(b"%PDF-1.4\n%fake")
        return subprocess.CompletedProcess(cmd, 0, "ok", "")

    monkeypatch.setattr(pdf_utils.subprocess, "run", fake_run)
    result = pdf_utils.convert_docx_to_pdf(str(docx_path), str(pdf_path))

    assert result == str(pdf_path)
    assert pdf_path.exists()
    assert observed["cmd"] == ["dotnet", "run", r"C:\tools\word-to-pdf.cs", "--", str(docx_path)]
    assert observed["kwargs"]["capture_output"] is True
    assert observed["kwargs"]["text"] is True


def test_convert_docx_to_pdf_missing_converter_script(tmp_path, monkeypatch):
    """Raise when the converter script cannot be resolved."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")
    pdf_path = tmp_path / "report.pdf"

    monkeypatch.setattr(
        pdf_utils,
        "_resolve_converter_script_path",
        lambda: (_ for _ in ()).throw(RuntimeError("Unable to locate word-to-pdf.cs converter script")),
    )

    with pytest.raises(RuntimeError, match="Unable to locate word-to-pdf.cs converter script"):
        pdf_utils.convert_docx_to_pdf(str(docx_path), str(pdf_path))


def test_convert_docx_to_pdf_non_zero_exit_raises(tmp_path, monkeypatch):
    """Raise a runtime error when converter exits with a non-zero code."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")
    pdf_path = tmp_path / "report.pdf"

    monkeypatch.setattr(pdf_utils, "_resolve_converter_script_path", lambda: r"C:\tools\word-to-pdf.cs")
    monkeypatch.setattr(
        pdf_utils.subprocess,
        "run",
        lambda cmd, **kwargs: subprocess.CompletedProcess(cmd, 1, "stdout-text", "stderr-text"),
    )

    with pytest.raises(RuntimeError, match="non-zero exit code"):
        pdf_utils.convert_docx_to_pdf(str(docx_path), str(pdf_path))


def test_convert_docx_to_pdf_timeout_raises(tmp_path, monkeypatch):
    """Raise a runtime error when converter execution times out."""
    docx_path = tmp_path / "report.docx"
    docx_path.write_text("dummy docx content")
    pdf_path = tmp_path / "report.pdf"

    monkeypatch.setattr(pdf_utils, "_resolve_converter_script_path", lambda: r"C:\tools\word-to-pdf.cs")

    def fake_run(cmd, **kwargs):
        raise subprocess.TimeoutExpired(cmd=cmd, timeout=1, output="out", stderr="err")

    monkeypatch.setattr(pdf_utils.subprocess, "run", fake_run)

    with pytest.raises(RuntimeError, match="timed out"):
        pdf_utils.convert_docx_to_pdf(str(docx_path), str(pdf_path))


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
