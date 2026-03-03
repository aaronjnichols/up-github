@echo off
setlocal

set "SCRIPT_DIR=%~dp0"
for %%I in ("%SCRIPT_DIR%..") do set "PROJECT_DIR=%%~fI"
for %%I in ("%PROJECT_DIR%\..") do set "SERVER_DIR=%%~fI"

set "INPUT_DIR=C:\_Python\title-research-agent\sample_data\scanned_handwritten\png_unified_platform_test_multipage"
set "OUTPUT_DIR="
set "URL=http://127.0.0.1:1234/v1"
set "MODEL=qwen/qwen3.5-35b-a3b"
set "API_KEY=not-needed"
set "PYTHON_PATH=C:\_Python\title-research-agent\.venv\Scripts\python.exe"
set "MAX_PAGES_PER_REQUEST=1"
set "REQUEST_TIMEOUT_SECONDS=300"
set "IMAGE_OVERSIZE_POLICY=auto_optimize_retry"
set "IMAGE_OPTIMIZATION_SCOPE=only_when_oversize"
set "IMAGE_MAX_BYTES=20971520"
set "SYSTEM_PROMPT_FILE=%PROJECT_DIR%\prompts\system_title_agent_json_with_bboxes.md"
set "TASK_PROMPT_FILE=%PROJECT_DIR%\prompts\extract_runsheet_json_with_bboxes.md"

if not "%~1"=="" set "INPUT_DIR=%~1"
if not "%~2"=="" set "OUTPUT_DIR=%~2"
if not "%~3"=="" set "MODEL=%~3"
if not "%~4"=="" set "MAX_PAGES_PER_REQUEST=%~4"
if not "%~5"=="" set "REQUEST_TIMEOUT_SECONDS=%~5"

if "%INPUT_DIR%"=="" (
  echo Usage: run-text-extraction.bat ^<input_dir^> [output_dir] [model_id] [max_pages_per_request] [request_timeout_seconds]
  echo Example: run-text-extraction.bat "C:\data\pngs" "C:\data\out" "qwen/qwen3.5-35b-a3b" 1 300
  echo Note: files are grouped by ^<prefix^>_pageNNN, and each group becomes one runsheet document.
  exit /b 1
)

if "%OUTPUT_DIR%"=="" set "OUTPUT_DIR=%INPUT_DIR%\extraction-output"

echo.
echo Building UnifiedPlatform.TextExtraction...
pushd "%SERVER_DIR%"
dotnet build "%PROJECT_DIR%\UnifiedPlatform.TextExtraction.csproj" -v minimal
if errorlevel 1 (
  echo Build failed.
  popd
  exit /b 1
)

echo.
echo Running extraction...
dotnet run --project "%PROJECT_DIR%\UnifiedPlatform.TextExtraction.csproj" -- ^
  --input-dir "%INPUT_DIR%" ^
  --output-dir "%OUTPUT_DIR%" ^
  --url "%URL%" ^
  --model "%MODEL%" ^
  --api-key "%API_KEY%" ^
  --system-prompt-file "%SYSTEM_PROMPT_FILE%" ^
  --task-prompt-file "%TASK_PROMPT_FILE%" ^
  --max-pages-per-request "%MAX_PAGES_PER_REQUEST%" ^
  --request-timeout-seconds "%REQUEST_TIMEOUT_SECONDS%" ^
  --image-oversize-policy "%IMAGE_OVERSIZE_POLICY%" ^
  --image-optimization-scope "%IMAGE_OPTIMIZATION_SCOPE%" ^
  --image-max-bytes "%IMAGE_MAX_BYTES%" ^
  --fail-on-chunk-error ^
  --python-path "%PYTHON_PATH%" ^
  --fail-on-postprocess-error

set "EXIT_CODE=%ERRORLEVEL%"
popd

echo.
if "%EXIT_CODE%"=="0" (
  echo Complete. Output: "%OUTPUT_DIR%"
) else (
  echo Failed with exit code %EXIT_CODE%.
)

echo.
pause

exit /b %EXIT_CODE%
