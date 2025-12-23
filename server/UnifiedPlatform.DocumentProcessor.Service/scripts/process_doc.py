"""Document processing utility with optional Docling support.

This script processes documents (DOCX, TXT, etc.) and converts them to markdown
with JSON chunks. It attempts to use Docling if installed; otherwise it falls
back to a simple extraction and chunking implementation.

Usage:
    python process_doc.py <input_path> <out_md> <out_chunks_json> <out_html> [options]

Example:
    python process_doc.py "\\\\server\\share\\file.docx" "C:\\path\\to\\out.md" "C:\\path\\to\\out.chunks.json" "C:\\path\\to\\out.html"

Options:
    --chunking-strategy STRATEGY    Chunking strategy: hierarchical or hybrid (default: hierarchical)
    --max-chunk-tokens TOKENS       Maximum tokens per chunk (default: 800)
    --preserve-structure BOOL       Preserve document structure (default: true)
    --pdf-table-handling HANDLING   PDF table handling: standard, simple, or ignore (default: standard)
    --ocr-enabled BOOL              Enable OCR for scanned documents (default: false)
    --export-format FORMAT          Export format: markdown, json, or html (default: markdown)
"""

import json
import logging
import os
import sys
import argparse
import re
from pathlib import Path

# Configure logging to be less verbose for dependencies
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    stream=sys.stderr
)
# Suppress noisy logs from deep learning libraries
logging.getLogger("onnxruntime").setLevel(logging.ERROR)
logging.getLogger("docling").setLevel(logging.INFO)

logger = logging.getLogger(__name__)

def print_progress(message, percentage=None):
    """Print progress information to stdout for tracking."""
    if percentage is not None:
        progress_data = {"type": "progress", "message": message, "percentage": percentage}
    else:
        progress_data = {"type": "progress", "message": message}

    print(json.dumps(progress_data), flush=True)

def str2bool(v):
    if isinstance(v, bool):
       return v
    if v.lower() in ('yes', 'true', 't', 'y', '1'):
        return True
    elif v.lower() in ('no', 'false', 'f', 'n', '0'):
        return False
    else:
        raise argparse.ArgumentTypeError('Boolean value expected.')

def parse_arguments():
    """Parse command line arguments."""
    parser = argparse.ArgumentParser(description='Process documents with Docling')
    parser.add_argument('input_path', help='Path to input document')
    parser.add_argument('out_md', help='Output markdown file path')
    parser.add_argument('out_chunks_json', help='Output chunks JSON file path')
    parser.add_argument('out_html', help='Output HTML file path')

    # Configuration options
    parser.add_argument('--chunking-strategy', default='hierarchical',
                        choices=['hierarchical', 'hybrid', 'auto'],
                        help='Chunking strategy: hierarchical, hybrid, or auto (default: hierarchical)')
    parser.add_argument('--max-chunk-tokens', type=int, default=800,
                        help='Maximum tokens per chunk (default: 800)')
    parser.add_argument('--preserve-structure', type=str2bool, nargs='?',
                        const=True, default=False,
                        help='Preserve document structure (default: false)')
    parser.add_argument('--pdf-table-handling', default='standard',
                       choices=['standard', 'simple', 'ignore'],
                       help='PDF table handling: standard, simple, or ignore (default: standard)')
    parser.add_argument('--ocr-enabled', type=str2bool, nargs='?',
                        const=True, default=False,
                       help='Enable OCR for scanned documents (default: false)')
    parser.add_argument('--export-format', default='markdown',
                       choices=['markdown', 'json', 'html'],
                       help='Export format: markdown, json, or html (default: markdown)')

    return parser.parse_args()

def extract_text(path: str) -> str:
    """Extract text from a document file.

    Args:
        path: Path to the document file (.docx or plain text).

    Returns:
        Extracted text content.

    Raises:
        FileNotFoundError: If the file does not exist.
        RuntimeError: If required dependencies (python-docx) are missing.
    """
    path = str(Path(path).resolve())

    if not os.path.exists(path):
        raise FileNotFoundError(f"File not found: {path}")

    if path.lower().endswith(".docx"):
        try:
            from docx import Document as DocxDocument
        except ImportError as e:
            raise RuntimeError(
                f"python-docx is required to read .docx files: {e}"
            ) from e

        doc = DocxDocument(path)
        paragraphs = [
            p.text for p in doc.paragraphs if p.text and p.text.strip()
        ]
        return "\n\n".join(paragraphs)

    # For other files, read as plain text
    with open(path, encoding="utf-8", errors="ignore") as f:
        return f.read()

def naive_chunk(text: str, max_words: int = 400) -> list[dict]:
    """Split text into chunks of approximately max_words each.

    Args:
        text: The text to chunk.
        max_words: Maximum words per chunk (default: 400).

    Returns:
        List of chunks with 'id' and 'text' keys.
    """
    words = text.split()
    chunks = []

    for chunk_id, i in enumerate(range(0, len(words), max_words)):
        chunk_words = words[i : i + max_words]
        chunk_text = " ".join(chunk_words)
        chunks.append({"id": chunk_id, "text": chunk_text})

    return chunks

def sentence_chunk(text: str, max_tokens: int = 800, overlap_tokens: int = 100) -> list[dict]:
    """Split text into chunks using sentence boundaries with token awareness and overlap.

    Args:
        text: The text to chunk.
        max_tokens: Maximum tokens per chunk (default: 800).
        overlap_tokens: Number of tokens to overlap between chunks (default: 100).

    Returns:
        List of chunks with 'id', 'text', and metadata.
    """
    # Simple sentence splitter - split on sentence endings
    sentences = re.split(r'(?<!\w\.\w.)(?<![A-Z][a-z]\.)(?<=\.|\!|\?)\s', text)

    chunks = []
    current_chunk = []
    current_token_count = 0

    for i, sentence in enumerate(sentences):
        # Estimate token count (approximate - actual tokenization would be more accurate)
        sentence_tokens = len(sentence.split())

        # If adding this sentence would exceed the limit, finalize current chunk
        if current_token_count + sentence_tokens > max_tokens and current_chunk:
            # Join the sentences in current chunk
            chunk_text = ' '.join(current_chunk).strip()
            if chunk_text:
                chunks.append({"id": len(chunks), "text": chunk_text})

            # Start new chunk with overlap from previous chunk
            current_chunk = []
            current_token_count = 0

            # Add overlapping content from the last sentence of the previous chunk
            if i > 0:
                prev_sentence = sentences[i-1]
                prev_tokens = len(prev_sentence.split())
                if prev_tokens <= overlap_tokens:
                    # Add the overlapping sentence to maintain context
                    current_chunk.append(prev_sentence)
                    current_token_count += prev_tokens

        # Add current sentence to chunk
        current_chunk.append(sentence)
        current_token_count += sentence_tokens

    # Handle remaining content
    if current_chunk:
        chunk_text = ' '.join(current_chunk).strip()
        if chunk_text:
            chunks.append({"id": len(chunks), "text": chunk_text})

    return chunks

def smart_chunk(text: str, max_tokens: int = 800, overlap_tokens: int = 100) -> list[dict]:
    """Split text into chunks with intelligent boundaries and overlap.

    Args:
        text: The text to chunk.
        max_tokens: Maximum tokens per chunk (default: 800).
        overlap_tokens: Number of tokens to overlap between chunks (default: 100).

    Returns:
        List of chunks with 'id', 'text', and metadata.
    """
    # Try to split on paragraph boundaries first
    paragraphs = text.split('\n\n')

    chunks = []
    current_chunk = []
    current_token_count = 0

    for i, para in enumerate(paragraphs):
        para_tokens = len(para.split())

        # If adding this paragraph would exceed the limit, finalize current chunk
        if current_token_count + para_tokens > max_tokens and current_chunk:
            # Join the paragraphs in current chunk
            chunk_text = '\n\n'.join(current_chunk).strip()
            if chunk_text:
                chunks.append({"id": len(chunks), "text": chunk_text})

            # Start new chunk with overlap from previous chunk
            current_chunk = []
            current_token_count = 0

            # Add overlapping content from last paragraph of previous chunk
            if i > 0:
                prev_para = paragraphs[i-1]
                prev_tokens = len(prev_para.split())
                if prev_tokens <= overlap_tokens:
                    current_chunk.append(prev_para)
                    current_token_count += prev_tokens

        # Add current paragraph to chunk
        current_chunk.append(para)
        current_token_count += para_tokens

    # Handle remaining content
    if current_chunk:
        chunk_text = '\n\n'.join(current_chunk).strip()
        if chunk_text:
            chunks.append({"id": len(chunks), "text": chunk_text})

    return chunks

def enhanced_chunk(text: str, max_tokens: int = 800, overlap_tokens: int = 100) -> list[dict]:
    """Split text into chunks with enhanced semantic awareness and overlap.

    Args:
        text: The text to chunk.
        max_tokens: Maximum tokens per chunk (default: 800).
        overlap_tokens: Number of tokens to overlap between chunks (default: 100).

    Returns:
        List of chunks with 'id', 'text', and metadata.
    """
    # Split by common structural elements
    sections = re.split(r'(\n\n|\r\n\r\n)', text)

    chunks = []
    current_chunk = []
    current_token_count = 0

    for i, section in enumerate(sections):
        if not section.strip():
            continue

        section_tokens = len(section.split())

        # If adding this section would exceed the limit, finalize current chunk
        if current_token_count + section_tokens > max_tokens and current_chunk:
            # Join the sections in current chunk
            chunk_text = ''.join(current_chunk).strip()
            if chunk_text:
                chunks.append({"id": len(chunks), "text": chunk_text})

            # Start new chunk with overlap from previous chunk
            current_chunk = []
            current_token_count = 0

            # Add overlapping content from last section of previous chunk
            if i > 0:
                prev_section = sections[i-1]
                prev_tokens = len(prev_section.split())
                if prev_tokens <= overlap_tokens:
                    current_chunk.append(prev_section)
                    current_token_count += prev_tokens

        # Add current section to chunk
        current_chunk.append(section)
        current_token_count += section_tokens

    # Handle remaining content
    if current_chunk:
        chunk_text = ''.join(current_chunk).strip()
        if chunk_text:
            chunks.append({"id": len(chunks), "text": chunk_text})

    return chunks

def select_chunking_strategy(path: str, chunking_strategy: str = "hierarchical") -> str:
    """Select appropriate chunking strategy based on document type.

    Args:
        path: Path to the document file.
        chunking_strategy: The base strategy to use (default: hierarchical).

    Returns:
        The selected chunking strategy ("hierarchical" or "hybrid").
    """
    if chunking_strategy != "auto":
        return chunking_strategy

    # Auto-select based on file extension
    ext = os.path.splitext(path)[1].lower()

    # PDFs with complex structures benefit from hierarchical chunking
    if ext in [".pdf"]:
        return "hierarchical"

    # Mixed content documents benefit from hybrid chunking
    elif ext in [".docx", ".txt"]:
        return "hybrid"

    # Default to hierarchical for other document types
    else:
        return "hierarchical"

def process_with_docling(path: str, output_dir: str, chunking_strategy: str = "hierarchical",
                          max_chunk_tokens: int = 800, preserve_structure: bool = True,
                          pdf_table_handling: str = "standard", ocr_enabled: bool = False,
                          export_format: str = "markdown") -> tuple[str | None, str | None, list[dict] | None]:
    """Attempt to convert document using Docling.

    Args:
        path: Path to the document file.
        output_dir: Directory to save images to.
        chunking_strategy: Chunking strategy to use (hierarchical or hybrid).
        max_chunk_tokens: Maximum tokens per chunk.
        preserve_structure: Whether to preserve document structure in chunks.
        pdf_table_handling: How to handle tables in PDFs.
        ocr_enabled: Whether to enable OCR for scanned documents.
        export_format: Export format to use.

    Returns:
        Tuple of (markdown, html, chunks) or (None, None, None) if Docling is unavailable/fails.
    """
    try:
        from docling.document_converter import DocumentConverter
        from docling.datamodel.base_models import InputFormat
        from docling_core.types.doc.base import ImageRefMode
        from docling.chunking import HybridChunker
        from docling_core.transforms.chunker import HierarchicalChunker

        print_progress("Initializing Docling converter", 10)

        # Auto-select chunking strategy based on document type
        actual_strategy = select_chunking_strategy(path, chunking_strategy)

        converter = DocumentConverter()

        # Configure PDF processing options
        if pdf_table_handling == "ignore":
            converter.format_to_options[InputFormat.PDF].pipeline_options.do_table_structure = False
        elif pdf_table_handling == "simple":
            converter.format_to_options[InputFormat.PDF].pipeline_options.do_table_structure = True
            converter.format_to_options[InputFormat.PDF].pipeline_options.do_cell_matching = False

        # Enable OCR if requested
        if ocr_enabled:
            print_progress("Enabling Docling OCR", 35)
            converter.format_to_options[InputFormat.PDF].pipeline_options.do_ocr = True

        # Set image generation
        converter.format_to_options[InputFormat.PDF].pipeline_options.generate_picture_images = True

        print_progress("Converting document with Docling", 40)
        result = converter.convert(path)

        # Save images
        if hasattr(result.document, "pictures") and result.document.pictures:
            for i, picture in enumerate(result.document.pictures):
                # Try to get image
                img = None
                if hasattr(picture, "get_image"):
                    img = picture.get_image(result.document)
                elif picture.image and hasattr(picture.image, "pil_image"):
                    img = picture.image.pil_image

                if img:
                    image_filename = f"picture_{i}.png"
                    image_path = os.path.join(output_dir, image_filename)
                    img.save(image_path)

                    # Update URI for markdown reference
                    if picture.image:
                        picture.image.uri = image_filename

        # Export to appropriate format
        print_progress("Exporting document", 60)
        markdown = result.document.export_to_markdown(image_mode=ImageRefMode.REFERENCED)
        html = result.document.export_to_html()

        # Apply chunking based on strategy
        chunks = []
        print_progress("Applying chunking", 80)
        if actual_strategy == "hybrid":
            chunker = HybridChunker()
        else:  # hierarchical
            chunker = HierarchicalChunker()

        # Apply chunking with token limit
        for i, chunk in enumerate(chunker.chunk(result.document)):
            chunk_data = {
                "id": i,
                "text": chunk.text,
                "meta": chunk.meta.model_dump() if hasattr(chunk.meta, "model_dump") else chunk.meta
            }

            # If we're preserving structure, add metadata about document elements
            if preserve_structure and hasattr(chunk, 'element'):
                chunk_data['element_type'] = getattr(chunk.element, 'type', None)

            chunks.append(chunk_data)

        print_progress("Docling processing completed", 100)
        return markdown, html, chunks

    except ImportError:
        return None, None, None
    except Exception as e:
        import traceback
        traceback.print_exc(file=sys.stderr)
        print(f"Docling processing failed: {e}", file=sys.stderr)
        return None, None, None

def main() -> int:
    """Process a document and output markdown and chunks.

    Returns:
        Exit code (0 for success, 1 for error, 2 for usage error).
    """
    try:
        args = parse_arguments()

        print_progress("Starting document processing", 5)

        # Try Docling first on the file path
        print_progress("Attempting Docling processing", 15)
        markdown, html, chunks = process_with_docling(
            args.input_path,
            os.path.dirname(args.out_md),
            args.chunking_strategy,
            args.max_chunk_tokens,
            args.preserve_structure,
            args.pdf_table_handling,
            args.ocr_enabled,
            args.export_format
        )
        used_docling = markdown is not None

        if not used_docling:
            # Fallback to text extraction
            print_progress("Falling back to text extraction", 20)
            # Check if file is binary (PDF, images, etc) and fail if so
            ext = os.path.splitext(args.input_path)[1].lower()
            if ext in [".pdf", ".png", ".jpg", ".jpeg", ".tiff", ".bmp", ".gif"]:
                print(f"Error: Docling failed and fallback not supported for {ext} files.", file=sys.stderr)
                return 1

            text = extract_text(args.input_path)
            markdown = "\n\n".join(
                line.strip() for line in text.splitlines() if line.strip()
            )
            html = f"<html><body><pre>{markdown}</pre></body></html>"
            chunks = enhanced_chunk(text, args.max_chunk_tokens)
        elif chunks is None:
            # If docling worked but didn't chunk, chunk the markdown
            print_progress("Chunking markdown output", 90)
            chunks = enhanced_chunk(markdown, args.max_chunk_tokens)

        # Write outputs
        print_progress("Writing output files", 95)
        with open(args.out_md, "w", encoding="utf-8") as f:
            f.write(markdown)

        with open(args.out_html, "w", encoding="utf-8") as f:
            f.write(html)

        output_data = {
            "source": args.input_path,
            "chunks": chunks,
            "used_docling": used_docling,
            "config": {
                "chunking_strategy": args.chunking_strategy,
                "max_chunk_tokens": args.max_chunk_tokens,
                "preserve_structure": args.preserve_structure,
                "pdf_table_handling": args.pdf_table_handling,
                "ocr_enabled": args.ocr_enabled,
                "export_format": args.export_format
            }
        }
        with open(args.out_chunks_json, "w", encoding="utf-8") as f:
            json.dump(output_data, f, indent=2)

        print_progress("Processing completed successfully", 100)
        print(f"Wrote markdown to: {args.out_md}")
        print(f"Wrote chunks to: {args.out_chunks_json}")
        print(f"Wrote html to: {args.out_html}")
        return 0

    except FileNotFoundError as e:
        print(f"Error: {e}", file=sys.stderr)
        return 1
    except Exception as e:  # noqa: BLE001
        print(f"Error: {e}", file=sys.stderr)
        logger.exception("Unexpected error during processing")
        return 1

if __name__ == "__main__":
    sys.exit(main())

