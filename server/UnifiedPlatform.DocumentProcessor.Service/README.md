# Document Processor Service

## Setup Instructions

### 1. Install uv

This project uses `uv` for fast Python package management. Install it via winget:

```powershell
winget install --id=astral-sh.uv  -e
```

### 2. Setup Python Environment and Install docling

The service requires a Python environment with `docling` installed. It will look for a `.venv` directory in the project hierarchy.

Navigate to the root of the repository (or the solution root) and run the following commands:

1. Create a virtual environment:
   ```powershell
   uv venv --python 3.12
   ```

2. Install `docling` into the virtual environment:
   ```powershell
   uv pip install docling
   ```

3. [Optional] Install `easyocr` into the virtual environment:
   ```powershell
   uv pip install easyocr
   ```

4. [Optional] Install easyocr into docling:
   ```powershell
   uv pip install docling[easyocr]
   ```


The `DoclingWorker` will automatically locate the python executable in the `.venv` folder.
