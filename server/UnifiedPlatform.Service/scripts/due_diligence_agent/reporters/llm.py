"""
LLM provider implementations for report generation.

Supports multiple providers with a simple if/elif pattern.
Each provider has sensible defaults and environment-based configuration.
"""

import logging
import os
from typing import Optional

logger = logging.getLogger(__name__)

# Default models per provider
DEFAULT_MODELS = {
    "anthropic": "claude-sonnet-4-20250514",
    "openai": "gpt-4o",
    "google": "gemini-1.5-pro",
    "ollama": "llama3.1",
}


def call_llm(
    provider: str,
    model: Optional[str],
    system_prompt: str,
    user_message: str,
    temperature: float = 0.3,
    max_tokens: int = 2000
) -> str:
    """
    Call LLM provider and return generated text.

    Args:
        provider: Provider name (anthropic, openai, google, ollama).
        model: Model name or None for provider default.
        system_prompt: System prompt with instructions and report guide.
        user_message: User message with analysis data.
        temperature: Sampling temperature (lower = more focused).
        max_tokens: Maximum tokens to generate.

    Returns:
        Generated markdown report content.

    Raises:
        ValueError: If provider is unknown or credentials are missing.
        Exception: If API call fails.
    """
    model = model or DEFAULT_MODELS.get(provider)

    if provider == "anthropic":
        return _call_anthropic(model, system_prompt, user_message, temperature, max_tokens)

    elif provider == "openai":
        return _call_openai(model, system_prompt, user_message, temperature, max_tokens)

    elif provider == "google":
        return _call_google(model, system_prompt, user_message, temperature, max_tokens)

    elif provider == "ollama":
        return _call_ollama(model, system_prompt, user_message, temperature, max_tokens)

    else:
        raise ValueError(
            f"Unknown provider: {provider}. "
            f"Supported providers: anthropic, openai, google, ollama"
        )


def _call_anthropic(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int
) -> str:
    """Call Anthropic Claude API."""
    try:
        import anthropic
    except ImportError:
        raise ImportError(
            "anthropic package not installed. "
            "Install with: pip install anthropic"
        )

    api_key = os.environ.get("ANTHROPIC_API_KEY")
    if not api_key:
        raise ValueError(
            "ANTHROPIC_API_KEY environment variable not set. "
            "Get your API key from https://console.anthropic.com/"
        )

    client = anthropic.Anthropic(api_key=api_key)

    logger.info(f"Calling Anthropic API with model {model}")

    message = client.messages.create(
        model=model,
        max_tokens=max_tokens,
        temperature=temp,
        system=system,
        messages=[{"role": "user", "content": user}]
    )

    # Log token usage
    input_tokens = message.usage.input_tokens
    output_tokens = message.usage.output_tokens
    logger.info(f"Anthropic API: {input_tokens} input tokens, {output_tokens} output tokens")

    return message.content[0].text


def _call_openai(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int
) -> str:
    """Call OpenAI API (also works with Azure OpenAI and LM Studio)."""
    try:
        import openai
    except ImportError:
        raise ImportError(
            "openai package not installed. "
            "Install with: pip install openai"
        )

    # Check for custom base URL (LM Studio, vLLM, etc.)
    base_url = os.environ.get("OPENAI_BASE_URL")

    # For local servers like LM Studio, API key is not validated
    api_key = os.environ.get("OPENAI_API_KEY", "not-needed" if base_url else None)
    if not api_key and not base_url:
        raise ValueError(
            "OPENAI_API_KEY environment variable not set. "
            "Get your API key from https://platform.openai.com/ "
            "or set OPENAI_BASE_URL for local servers like LM Studio."
        )

    # Check for Azure OpenAI configuration
    azure_endpoint = os.environ.get("AZURE_OPENAI_ENDPOINT")
    if azure_endpoint:
        client = openai.AzureOpenAI(
            api_key=api_key,
            api_version=os.environ.get("AZURE_OPENAI_API_VERSION", "2024-02-15-preview"),
            azure_endpoint=azure_endpoint
        )
    elif base_url:
        logger.info(f"Using custom OpenAI-compatible endpoint: {base_url}")
        client = openai.OpenAI(api_key=api_key, base_url=base_url)
    else:
        client = openai.OpenAI(api_key=api_key)

    logger.info(f"Calling OpenAI API with model {model}")

    response = client.chat.completions.create(
        model=model,
        max_tokens=max_tokens,
        temperature=temp,
        messages=[
            {"role": "system", "content": system},
            {"role": "user", "content": user}
        ]
    )

    # Log token usage
    if response.usage:
        logger.info(
            f"OpenAI API: {response.usage.prompt_tokens} input tokens, "
            f"{response.usage.completion_tokens} output tokens"
        )

    return response.choices[0].message.content


def _call_google(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int
) -> str:
    """Call Google Gemini API."""
    try:
        import google.generativeai as genai
    except ImportError:
        raise ImportError(
            "google-generativeai package not installed. "
            "Install with: pip install google-generativeai"
        )

    api_key = os.environ.get("GOOGLE_API_KEY")
    if not api_key:
        raise ValueError(
            "GOOGLE_API_KEY environment variable not set. "
            "Get your API key from https://makersuite.google.com/app/apikey"
        )

    genai.configure(api_key=api_key)

    logger.info(f"Calling Google Gemini API with model {model}")

    model_obj = genai.GenerativeModel(
        model_name=model,
        system_instruction=system,
        generation_config=genai.GenerationConfig(
            temperature=temp,
            max_output_tokens=max_tokens,
        )
    )

    response = model_obj.generate_content(user)

    return response.text


def _call_ollama(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int
) -> str:
    """Call local Ollama instance."""
    try:
        import requests
    except ImportError:
        raise ImportError(
            "requests package not installed. "
            "Install with: pip install requests"
        )

    base_url = os.environ.get("OLLAMA_BASE_URL", "http://localhost:11434")

    logger.info(f"Calling Ollama API at {base_url} with model {model}")

    try:
        response = requests.post(
            f"{base_url}/api/chat",
            json={
                "model": model,
                "messages": [
                    {"role": "system", "content": system},
                    {"role": "user", "content": user}
                ],
                "options": {
                    "temperature": temp,
                    "num_predict": max_tokens
                },
                "stream": False
            },
            timeout=600  # 10 min timeout for local models
        )
        response.raise_for_status()
    except requests.exceptions.ConnectionError:
        raise ConnectionError(
            f"Could not connect to Ollama at {base_url}. "
            f"Make sure Ollama is running: ollama serve"
        )
    except requests.exceptions.Timeout:
        raise TimeoutError(
            f"Ollama request timed out. The model may be too slow or "
            f"the request too large."
        )

    result = response.json()
    return result["message"]["content"]


def get_available_providers() -> dict:
    """
    Get information about available providers.

    Returns:
        Dict with provider information for each supported provider.
    """
    return {
        "anthropic": {
            "default_model": DEFAULT_MODELS["anthropic"],
            "env_var": "ANTHROPIC_API_KEY",
            "install": "pip install anthropic",
        },
        "openai": {
            "default_model": DEFAULT_MODELS["openai"],
            "env_var": "OPENAI_API_KEY",
            "install": "pip install openai",
        },
        "google": {
            "default_model": DEFAULT_MODELS["google"],
            "env_var": "GOOGLE_API_KEY",
            "install": "pip install google-generativeai",
        },
        "ollama": {
            "default_model": DEFAULT_MODELS["ollama"],
            "env_var": "OLLAMA_BASE_URL (optional)",
            "install": "Install Ollama from https://ollama.ai",
        },
    }
