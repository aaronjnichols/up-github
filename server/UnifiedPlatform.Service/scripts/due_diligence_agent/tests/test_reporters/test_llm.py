"""
Tests for the llm module.

Tests LLM provider implementations with mocked API calls.
"""

import importlib.util
import os
import sys
from unittest.mock import MagicMock, patch

import pytest

# Import the llm module directly to avoid triggering main package imports
_llm_path = os.path.join(
    os.path.dirname(__file__), "..", "..", "src",
    "due_diligence_agent", "reporters", "llm.py"
)
_spec = importlib.util.spec_from_file_location("llm", _llm_path)
_llm_module = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_llm_module)

call_llm = _llm_module.call_llm
_call_anthropic = _llm_module._call_anthropic
_call_openai = _llm_module._call_openai
_call_google = _llm_module._call_google
_call_ollama = _llm_module._call_ollama
get_available_providers = _llm_module.get_available_providers
DEFAULT_MODELS = _llm_module.DEFAULT_MODELS


# ============================================================================
# Fixtures
# ============================================================================


@pytest.fixture
def sample_system_prompt() -> str:
    """Sample system prompt for testing."""
    return "You are a helpful assistant."


@pytest.fixture
def sample_user_message() -> str:
    """Sample user message for testing."""
    return "Generate a report for this data: {}"


# ============================================================================
# Tests: call_llm
# ============================================================================


class TestCallLLM:
    """Tests for the main call_llm function."""

    def test_unknown_provider_raises_error(self, sample_system_prompt, sample_user_message):
        """Test that unknown provider raises ValueError."""
        with pytest.raises(ValueError, match="Unknown provider"):
            call_llm(
                provider="unknown_provider",
                model=None,
                system_prompt=sample_system_prompt,
                user_message=sample_user_message,
            )

    def test_default_model_selection(self):
        """Test that default models are selected when model is None."""
        assert DEFAULT_MODELS["anthropic"] == "claude-sonnet-4-20250514"
        assert DEFAULT_MODELS["openai"] == "gpt-4o"
        assert DEFAULT_MODELS["google"] == "gemini-1.5-pro"
        assert DEFAULT_MODELS["ollama"] == "llama3.1"


# ============================================================================
# Tests: Anthropic Provider
# ============================================================================


class TestAnthropicProvider:
    """Tests for the Anthropic provider."""

    def test_missing_package_raises_import_error(self, sample_system_prompt, sample_user_message):
        """Test that missing anthropic package raises ImportError."""
        # If anthropic is not installed, calling the function should raise ImportError
        try:
            import anthropic
            pytest.skip("anthropic is installed, skipping import error test")
        except ImportError:
            with pytest.raises(ImportError, match="anthropic"):
                _call_anthropic(
                    "claude-sonnet-4-20250514",
                    sample_system_prompt,
                    sample_user_message,
                    0.3,
                    8000,
                )


# ============================================================================
# Tests: OpenAI Provider
# ============================================================================


class TestOpenAIProvider:
    """Tests for the OpenAI provider."""

    def test_missing_package_raises_import_error(self, sample_system_prompt, sample_user_message):
        """Test that missing openai package raises ImportError."""
        try:
            import openai
            pytest.skip("openai is installed, skipping import error test")
        except ImportError:
            with pytest.raises(ImportError, match="openai"):
                _call_openai(
                    "gpt-4o",
                    sample_system_prompt,
                    sample_user_message,
                    0.3,
                    8000,
                )


# ============================================================================
# Tests: Google Provider
# ============================================================================


class TestGoogleProvider:
    """Tests for the Google Gemini provider."""

    def test_missing_package_raises_import_error(self, sample_system_prompt, sample_user_message):
        """Test that missing google-generativeai package raises ImportError."""
        try:
            import google.generativeai
            pytest.skip("google-generativeai is installed, skipping import error test")
        except ImportError:
            with pytest.raises(ImportError, match="google-generativeai"):
                _call_google(
                    "gemini-1.5-pro",
                    sample_system_prompt,
                    sample_user_message,
                    0.3,
                    8000,
                )


# ============================================================================
# Tests: Ollama Provider
# ============================================================================


class TestOllamaProvider:
    """Tests for the Ollama provider."""

    def test_connection_error_message(self, mocker, sample_system_prompt, sample_user_message):
        """Test that connection error has helpful message."""
        import requests
        mocker.patch(
            "requests.post",
            side_effect=requests.exceptions.ConnectionError("Connection refused"),
        )

        with pytest.raises(ConnectionError, match="Could not connect to Ollama"):
            _call_ollama(
                "llama3.1",
                sample_system_prompt,
                sample_user_message,
                0.3,
                8000,
            )

    def test_timeout_error_message(self, mocker, sample_system_prompt, sample_user_message):
        """Test that timeout error has helpful message."""
        import requests
        mocker.patch(
            "requests.post",
            side_effect=requests.exceptions.Timeout("Request timed out"),
        )

        with pytest.raises(TimeoutError, match="timed out"):
            _call_ollama(
                "llama3.1",
                sample_system_prompt,
                sample_user_message,
                0.3,
                8000,
            )

    def test_successful_api_call(self, mocker, sample_system_prompt, sample_user_message):
        """Test successful Ollama API call."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "message": {"content": "# Generated Report\n\nThis is the report."}
        }
        mock_response.raise_for_status = MagicMock()

        mocker.patch("requests.post", return_value=mock_response)

        result = _call_ollama(
            "llama3.1",
            sample_system_prompt,
            sample_user_message,
            0.3,
            8000,
        )

        assert "Generated Report" in result

    def test_custom_base_url(self, mocker, sample_system_prompt, sample_user_message):
        """Test that custom base URL is used."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "message": {"content": "# Generated Report"}
        }
        mock_response.raise_for_status = MagicMock()

        mock_post = mocker.patch("requests.post", return_value=mock_response)
        mocker.patch.dict(os.environ, {"OLLAMA_BASE_URL": "http://custom:8080"})

        _call_ollama(
            "llama3.1",
            sample_system_prompt,
            sample_user_message,
            0.3,
            8000,
        )

        # Check the URL used
        call_args = mock_post.call_args
        assert "http://custom:8080" in call_args[0][0]

    def test_default_base_url(self, mocker, sample_system_prompt, sample_user_message):
        """Test that default base URL is used when not set."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "message": {"content": "# Generated Report"}
        }
        mock_response.raise_for_status = MagicMock()

        mock_post = mocker.patch("requests.post", return_value=mock_response)
        # Clear the env var
        env_without_ollama = {k: v for k, v in os.environ.items() if k != "OLLAMA_BASE_URL"}
        mocker.patch.dict(os.environ, env_without_ollama, clear=True)

        _call_ollama(
            "llama3.1",
            sample_system_prompt,
            sample_user_message,
            0.3,
            8000,
        )

        # Check default URL is used
        call_args = mock_post.call_args
        assert "localhost:11434" in call_args[0][0]

    def test_request_payload(self, mocker, sample_system_prompt, sample_user_message):
        """Test that request payload is correct."""
        mock_response = MagicMock()
        mock_response.json.return_value = {
            "message": {"content": "# Generated Report"}
        }
        mock_response.raise_for_status = MagicMock()

        mock_post = mocker.patch("requests.post", return_value=mock_response)

        _call_ollama(
            "llama3.1",
            sample_system_prompt,
            sample_user_message,
            0.5,
            4000,
        )

        call_args = mock_post.call_args
        payload = call_args[1]["json"]

        assert payload["model"] == "llama3.1"
        assert payload["options"]["temperature"] == 0.5
        assert payload["options"]["num_predict"] == 4000
        assert payload["stream"] is False
        assert len(payload["messages"]) == 2


# ============================================================================
# Tests: get_available_providers
# ============================================================================


class TestGetAvailableProviders:
    """Tests for the get_available_providers function."""

    def test_returns_all_providers(self):
        """Test that all providers are returned."""
        providers = get_available_providers()

        assert "anthropic" in providers
        assert "openai" in providers
        assert "google" in providers
        assert "ollama" in providers

    def test_provider_info_structure(self):
        """Test that provider info has correct structure."""
        providers = get_available_providers()

        for name, info in providers.items():
            assert "default_model" in info
            assert "env_var" in info
            assert "install" in info

    def test_default_models_match(self):
        """Test that default models match DEFAULT_MODELS constant."""
        providers = get_available_providers()

        assert providers["anthropic"]["default_model"] == DEFAULT_MODELS["anthropic"]
        assert providers["openai"]["default_model"] == DEFAULT_MODELS["openai"]
        assert providers["google"]["default_model"] == DEFAULT_MODELS["google"]
        assert providers["ollama"]["default_model"] == DEFAULT_MODELS["ollama"]
