@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\scripts\cleanup-efcpt-usings.ps1" -ModelsPath "%~dp0"
