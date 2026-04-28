"""
Report generation module.

This module provides LLM-based narrative report generation from
analysis results, with output to markdown and Word document formats.
"""

import json
import logging
import os
from typing import Any, Dict, List, Optional, Sequence, Tuple

from .llm import call_llm
from .docx_writer import markdown_to_docx
from .pdf_utils import convert_docx_to_pdf, merge_pdfs

logger = logging.getLogger(__name__)

_EXHIBIT_FILES: Sequence[Tuple[str, str]] = (
    ("vicinity_map", "vicinity_map.pdf"),
    ("location_map", "location_map.pdf"),
    ("contour_exhibit", "contour_exhibit.pdf"),
    ("fema_exhibit", "fema_exhibit.pdf"),
    ("fema_flood_zones_exhibit", "fema_flood_zones_exhibit.pdf"),
    ("wetlands_exhibit", "wetlands_exhibit.pdf"),
    ("soils_exhibit", "soils_exhibit.pdf"),
    ("nlcd_exhibit", "nlcd_exhibit.pdf"),
    ("endangered_species_exhibit", "endangered_species_exhibit.pdf"),
)


def generate_report(
    provider: str,
    model: Optional[str],
    results: Dict[str, Any],
    metadata: Dict[str, str],
    output_dir: str,
    formats: List[str],
    temperature: float = 0,
    max_tokens: int = 48000,
    reasoning_effort: Optional[str] = "high",
    prompts: Optional[Dict[str, str]] = None,
) -> Dict[str, Optional[str]]:
    """
    Generate narrative report from analysis results.

    Args:
        provider: LLM provider name (anthropic, openai, google, ollama).
        model: Specific model or None for provider default.
        results: Formatted analysis results (from analysis_results.json).
        metadata: Project metadata (name, number, company, etc.).
        output_dir: Directory for output files.
        formats: List of output formats ("markdown", "docx", "pdf").
        temperature: LLM sampling temperature (default 0.3).
        max_tokens: Maximum tokens to generate (default 48000).
        reasoning_effort: GPT-5 reasoning effort level for report generation.
        prompts: Optional portal-supplied prompt text keyed by prompt type.

    Returns:
        Dict with paths to generated files {"markdown": path, "docx": path, "pdf": path}.

    Raises:
        ValueError: If provider is unknown or credentials missing.
    """
    prompts_dir = os.path.join(os.path.dirname(__file__), "prompts")
    prompt_values = {
        key.upper(): value
        for key, value in (prompts or {}).items()
        if isinstance(key, str) and isinstance(value, str) and value.strip()
    }

    system_prompt = prompt_values.get("SYSTEM") or _load_prompt(prompts_dir, "system.md")
    report_guide = prompt_values.get("REPORT_GUIDE") or _load_prompt(prompts_dir, "report_guide.md")

    # Build user message with analysis data
    user_message = _build_user_message(results, metadata)

    # Combine system prompt and report guide
    full_system_prompt = system_prompt + "\n\n" + report_guide

    logger.info(f"Generating report using {provider} (model: {model or 'default'})")

    # Call LLM
    markdown_content = call_llm(
        provider=provider,
        model=model,
        system_prompt=full_system_prompt,
        user_message=user_message,
        temperature=temperature,
        max_tokens=max_tokens,
        reasoning_effort=reasoning_effort,
    )

    format_set = {fmt.lower() for fmt in formats}
    outputs: Dict[str, Optional[str]] = {"markdown": None, "docx": None, "pdf": None}

    # Save markdown
    if "markdown" in format_set:
        md_path = os.path.join(output_dir, "report.md")
        with open(md_path, "w", encoding="utf-8") as f:
            f.write(markdown_content)
        outputs["markdown"] = md_path
        logger.info(f"Saved markdown report to {md_path}")

    docx_requested = "docx" in format_set
    pdf_requested = "pdf" in format_set
    docx_path: Optional[str] = None

    # Convert to Word (needed for docx output and PDF conversion)
    if docx_requested or pdf_requested:
        docx_path = os.path.join(output_dir, "report.docx")
        exhibit_paths = _get_exhibit_paths(output_dir)
        markdown_to_docx(markdown_content, metadata, exhibit_paths, docx_path)
        if docx_requested:
            outputs["docx"] = docx_path
            logger.info(f"Saved Word document to {docx_path}")

    if pdf_requested:
        if not docx_path:
            raise RuntimeError("PDF report requested but DOCX was not generated.")

        report_pdf_path = os.path.join(output_dir, "report.pdf")
        combined_pdf_path = os.path.join(output_dir, "report_with_exhibits.pdf")
        try:
            convert_docx_to_pdf(docx_path, report_pdf_path)
            merged_paths = [report_pdf_path] + _get_exhibit_pdf_paths(output_dir)
            noaa_pdf_path = _get_noaa_pdf_path(output_dir)
            if noaa_pdf_path:
                merged_paths.append(noaa_pdf_path)
            merge_pdfs(merged_paths, combined_pdf_path)
            outputs["pdf"] = combined_pdf_path
            logger.info(f"Saved combined PDF report to {combined_pdf_path}")

            if os.path.exists(report_pdf_path) and report_pdf_path != combined_pdf_path:
                os.remove(report_pdf_path)

            if not docx_requested and os.path.exists(docx_path):
                os.remove(docx_path)
        except Exception as exc:  # pylint: disable=broad-except
            outputs["pdf"] = None
            outputs["docx"] = docx_path
            logger.warning(f"Skipping PDF output because conversion failed: {exc}")

    return outputs


def _load_prompt(prompts_dir: str, filename: str) -> str:
    """Load a prompt file from the prompts directory."""
    path = os.path.join(prompts_dir, filename)
    if not os.path.exists(path):
        raise FileNotFoundError(f"Prompt file not found: {path}")

    with open(path, "r", encoding="utf-8") as f:
        return f.read()


def _build_user_message(results: Dict[str, Any], metadata: Dict[str, str]) -> str:
    """Build the user message containing analysis data."""
    available_keys = sorted(results.keys())
    return f"""Generate a due diligence report for this site:

**Project:** {metadata.get('project_name', 'TBD')} | {metadata.get('project_no', 'TBD')}
**By:** {metadata.get('company_name', 'ATWELL')}

## Available data sections
The JSON contains ONLY these top-level keys: {', '.join(f'`{k}`' for k in available_keys)}
Any report section whose required key is NOT in this list must be completely omitted.
Write only the sections supported by the JSON data above.
Omit any section whose data is missing, empty, or has no site-specific values.
Include exhibit references only when the corresponding exhibit should appear in the report.

## Data
{json.dumps(results, separators=(',', ':'))}
"""


def _get_exhibit_paths(output_dir: str) -> Dict[str, str]:
    """Get paths to generated exhibit PDFs."""
    exhibits_dir = os.path.join(output_dir, "exhibits")
    paths: Dict[str, str] = {}

    for key, filename in _EXHIBIT_FILES:
        path = os.path.join(exhibits_dir, filename)
        if os.path.exists(path):
            paths[key] = path

    return paths


def _get_exhibit_pdf_paths(output_dir: str) -> List[str]:
    """Get exhibit PDF paths in report order."""
    exhibits_dir = os.path.join(output_dir, "exhibits")
    paths: List[str] = []

    for _, filename in _EXHIBIT_FILES:
        path = os.path.join(exhibits_dir, filename)
        if os.path.exists(path):
            paths.append(path)

    return paths


def _get_noaa_pdf_path(output_dir: str) -> Optional[str]:
    """Get NOAA Atlas 14 PDF path if it exists."""
    noaa_pdf_path = os.path.join(output_dir, "noaa", "noaa_atlas14.pdf")
    if os.path.exists(noaa_pdf_path):
        return noaa_pdf_path
    return None
