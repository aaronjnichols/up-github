"""
PDF utilities for report generation.

Provides DOCX->PDF conversion and PDF merging helpers.
"""

from __future__ import annotations

import logging
import os
import shutil
import subprocess
from typing import Iterable, List

logger = logging.getLogger(__name__)


def convert_docx_to_pdf(docx_path: str, pdf_path: str) -> str:
    """Convert a DOCX file to PDF using docx2pdf or LibreOffice."""
    if not os.path.exists(docx_path):
        raise FileNotFoundError(f"DOCX not found: {docx_path}")

    out_dir = os.path.dirname(pdf_path) or "."
    os.makedirs(out_dir, exist_ok=True)
    base_pdf = os.path.splitext(os.path.basename(docx_path))[0] + ".pdf"
    produced_pdf = os.path.join(out_dir, base_pdf)

    tried_docx2pdf = False
    try:
        from docx2pdf import convert as docx2pdf_convert
        tried_docx2pdf = True
        logger.info("Converting DOCX to PDF with docx2pdf")
        docx2pdf_convert(docx_path, out_dir)
        if os.path.exists(produced_pdf):
            if produced_pdf != pdf_path:
                os.replace(produced_pdf, pdf_path)
            return pdf_path
    except ImportError:
        pass
    except Exception as exc:  # pylint: disable=broad-except
        logger.warning(f"docx2pdf failed: {exc}")

    soffice = shutil.which("soffice") or shutil.which("libreoffice")
    if soffice:
        logger.info(f"Converting DOCX to PDF with {soffice}")
        cmd = [
            soffice,
            "--headless",
            "--convert-to",
            "pdf",
            "--outdir",
            out_dir,
            docx_path,
        ]
        subprocess.run(cmd, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        if os.path.exists(produced_pdf):
            if produced_pdf != pdf_path:
                os.replace(produced_pdf, pdf_path)
            return pdf_path

    if tried_docx2pdf:
        raise RuntimeError(
            "docx2pdf failed and LibreOffice was not available to "
            "convert the DOCX to PDF."
        )

    raise ImportError(
        "docx2pdf not installed and LibreOffice not found. "
        "Install docx2pdf (pip install docx2pdf) or install LibreOffice."
    )


def merge_pdfs(pdf_paths: Iterable[str], output_path: str) -> str:
    """Merge multiple PDFs into a single file."""
    try:
        from pypdf import PdfWriter
    except ImportError:
        raise ImportError(
            "pypdf not installed. Install with: pip install pypdf"
        )

    valid_paths: List[str] = []
    for path in pdf_paths:
        if path and os.path.exists(path):
            valid_paths.append(path)
        else:
            logger.warning(f"PDF not found, skipping: {path}")

    if not valid_paths:
        raise ValueError("No PDF files found to merge.")

    out_dir = os.path.dirname(output_path) or "."
    os.makedirs(out_dir, exist_ok=True)

    writer = PdfWriter()
    for path in valid_paths:
        writer.append(path)
    with open(output_path, "wb") as f:
        writer.write(f)

    return output_path
