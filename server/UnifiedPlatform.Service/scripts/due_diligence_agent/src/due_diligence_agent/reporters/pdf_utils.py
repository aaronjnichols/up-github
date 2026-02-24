"""
PDF utilities for report generation.

Provides DOCX->PDF conversion and PDF merging helpers.
"""

from __future__ import annotations

import logging
import os
import subprocess
from typing import Iterable, List

logger = logging.getLogger(__name__)
_CONVERTER_TIMEOUT_SECONDS = 120


def _get_converter_path_candidates() -> List[str]:
    """Return candidate paths for the C# converter script."""
    module_dir = os.path.dirname(__file__)
    return [
        # Published service layout
        os.path.abspath(
            os.path.join(module_dir, "..", "..", "..", "..", "word-to-pdf.cs")
        ),
        # Local source-tree layout
        os.path.abspath(
            os.path.join(
                module_dir,
                "..",
                "..",
                "..",
                "..",
                "..",
                "..",
                "scripts",
                "word-to-pdf.cs",
            )
        ),
    ]


def _resolve_converter_script_path() -> str:
    """Resolve the first existing path for the converter script."""
    for candidate in _get_converter_path_candidates():
        if os.path.exists(candidate):
            return candidate
    raise RuntimeError(
        "Unable to locate word-to-pdf.cs converter script. "
        "Expected script in service scripts folder."
    )


def convert_docx_to_pdf(docx_path: str, pdf_path: str) -> str:
    """Convert a DOCX file to PDF using the C# word-to-pdf converter script."""
    if not os.path.exists(docx_path):
        raise FileNotFoundError(f"DOCX not found: {docx_path}")

    out_dir = os.path.dirname(pdf_path) or "."
    os.makedirs(out_dir, exist_ok=True)
    script_path = _resolve_converter_script_path()
    docx_path_abs = os.path.abspath(docx_path)
    requested_pdf_abs = os.path.abspath(pdf_path)
    script_output_pdf = os.path.join(
        os.path.dirname(docx_path_abs),
        f"{os.path.splitext(os.path.basename(docx_path_abs))[0]}.pdf",
    )
    if os.path.exists(script_output_pdf):
        os.remove(script_output_pdf)

    cmd = ["dotnet", "run", script_path, "--", docx_path_abs]
    logger.info(f"Converting DOCX to PDF with command: {' '.join(cmd)}")
    try:
        result = subprocess.run(
            cmd,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=_CONVERTER_TIMEOUT_SECONDS,
            cwd=os.path.dirname(script_path),
            check=False,
        )
    except subprocess.TimeoutExpired as exc:
        raise RuntimeError(
            f"C# converter timed out after {_CONVERTER_TIMEOUT_SECONDS} seconds. "
            f"stdout={exc.output or ''}; stderr={exc.stderr or ''}"
        ) from exc
    except Exception as exc:  # pylint: disable=broad-except
        raise RuntimeError(f"C# converter failed to start: {exc}") from exc

    if result.returncode != 0:
        raise RuntimeError(
            "C# converter failed with non-zero exit code "
            f"{result.returncode}. stdout={result.stdout}; stderr={result.stderr}"
        )

    if not os.path.exists(script_output_pdf):
        raise RuntimeError(
            "C# converter completed but expected output PDF was not found: "
            f"{script_output_pdf}"
        )

    if os.path.abspath(script_output_pdf) != requested_pdf_abs:
        os.replace(script_output_pdf, requested_pdf_abs)
    return requested_pdf_abs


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
