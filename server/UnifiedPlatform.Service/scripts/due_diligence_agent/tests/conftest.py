"""
Pytest configuration and shared fixtures for the test suite.
"""

import os
import sys

# Force a headless Matplotlib backend for exhibit smoke tests.
import matplotlib

matplotlib.use("Agg")

# Add the project root to the Python path so imports work correctly
project_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src_path = os.path.join(project_root, "src")
if src_path not in sys.path:
    sys.path.insert(0, src_path)
