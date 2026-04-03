"""
LLM provider implementations for report generation.

Simplified to OpenAI-compatible provider only, with automatic Azure OpenAI
routing via OpenAI SDK base_url when AZURE_OPENAI_ENDPOINT is configured.
"""

import logging
import os
from typing import Optional

logger = logging.getLogger(__name__)

DEFAULT_MODELS = {
    "openai": "gpt-5.4-mini",
}


def call_llm(
    provider: str,
    model: Optional[str],
    system_prompt: str,
    user_message: str,
    temperature: float = 0,
    max_tokens: int = 48000,
    reasoning_effort: Optional[str] = None,
) -> str:
    """
    Call LLM provider and return generated text.

    Args:
        provider: Provider name (openai).
        model: Model name or None for provider default.
        system_prompt: System prompt with instructions and report guide.
        user_message: User message with analysis data.
        temperature: Sampling temperature (lower = more focused).
        max_tokens: Maximum tokens to generate.
        reasoning_effort: GPT-5 reasoning effort level, if supported.

    Returns:
        Generated markdown report content.

    Raises:
        ValueError: If provider is unknown or credentials are missing.
        Exception: If API call fails.
    """
    model = model or DEFAULT_MODELS.get(provider)

    if provider == "openai":
        return _call_openai(
            model,
            system_prompt,
            user_message,
            temperature,
            max_tokens,
            reasoning_effort,
        )

    raise ValueError(
        f"Unknown provider: {provider}. "
        f"Supported providers: openai"
    )


def _call_openai(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int,
    reasoning_effort: Optional[str],
) -> str:
    """Call OpenAI API (also works with Azure OpenAI and local compatible APIs)."""
    azure_endpoint = os.environ.get("AZURE_OPENAI_ENDPOINT")
    if azure_endpoint:
        return _call_azure_openai_sdk(
            model,
            system,
            user,
            temp,
            max_tokens,
            reasoning_effort,
        )

    try:
        import openai
    except ImportError:
        raise ImportError(
            "openai package not installed. "
            "Install with: pip install openai"
        )

    base_url = os.environ.get("OPENAI_BASE_URL")
    api_key = os.environ.get("OPENAI_API_KEY", "not-needed" if base_url else None)
    if not api_key and not base_url:
        raise ValueError(
            "OPENAI_API_KEY environment variable not set. "
            "Get your API key from https://platform.openai.com/ "
            "or set OPENAI_BASE_URL for local servers like LM Studio."
        )

    if base_url:
        logger.info(f"Using custom OpenAI-compatible endpoint: {base_url}")
        client = openai.OpenAI(api_key=api_key, base_url=base_url)
    else:
        client = openai.OpenAI(api_key=api_key)

    logger.info(f"Calling OpenAI API with model {model}")

    response = _create_chat_completion(
        client=client,
        model=model,
        system=system,
        user=user,
        temp=temp,
        max_tokens=max_tokens,
        reasoning_effort=reasoning_effort,
    )

    if response.usage:
        logger.info(
            f"OpenAI API: {response.usage.prompt_tokens} input tokens, "
            f"{response.usage.completion_tokens} output tokens"
        )

    return response.choices[0].message.content


def _call_azure_openai_sdk(
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int,
    reasoning_effort: Optional[str],
) -> str:
    """Call Azure OpenAI chat completions using the OpenAI SDK."""
    try:
        import openai
    except ImportError:
        raise ImportError(
            "openai package not installed. "
            "Install with: pip install openai"
        )

    api_key = os.environ.get("AZURE_OPENAI_API_KEY") or os.environ.get("OPENAI_API_KEY")
    if not api_key:
        raise ValueError(
            "AZURE_OPENAI_API_KEY (or OPENAI_API_KEY) environment variable not set."
        )

    azure_endpoint = os.environ.get("AZURE_OPENAI_ENDPOINT")
    if not azure_endpoint:
        raise ValueError("AZURE_OPENAI_ENDPOINT environment variable not set.")
    timeout = float(os.environ.get("AZURE_OPENAI_TIMEOUT_SECONDS", "600"))
    base_url = _normalize_azure_base_url(azure_endpoint)
    client = openai.OpenAI(api_key=api_key, base_url=base_url, timeout=timeout)

    logger.info(f"Calling Azure OpenAI via OpenAI SDK with deployment {model}")

    response = _create_chat_completion(
        client=client,
        model=model,
        system=system,
        user=user,
        temp=temp,
        max_tokens=max_tokens,
        reasoning_effort=reasoning_effort,
    )

    if response.usage:
        logger.info(
            f"Azure OpenAI API: {response.usage.prompt_tokens} input tokens, "
            f"{response.usage.completion_tokens} output tokens"
        )

    if not response.choices:
        raise RuntimeError("Azure OpenAI returned no choices.")
    choice = response.choices[0]
    content = choice.message.content if choice.message else None
    if content:
        return content

    finish_reason = getattr(choice, "finish_reason", None)
    content_filter_results = getattr(choice, "content_filter_results", None)
    refusal = getattr(choice.message, "refusal", None) if choice.message else None
    raise RuntimeError(
        "Azure OpenAI returned empty content. "
        f"finish_reason={finish_reason}, refusal={refusal}, "
        f"content_filter_results={content_filter_results}"
    )


def _normalize_azure_base_url(endpoint: str) -> str:
    """Normalize Azure endpoint to OpenAI SDK base_url format."""
    cleaned = endpoint.strip()
    if not cleaned:
        raise ValueError("AZURE_OPENAI_ENDPOINT is empty.")
    cleaned = cleaned.split("?", 1)[0].rstrip("/")
    lower = cleaned.lower()
    deployment_marker = "/openai/deployments/"
    marker_index = lower.find(deployment_marker)
    if marker_index >= 0:
        cleaned = cleaned[:marker_index]
        lower = cleaned.lower()
    trailing_operation_suffixes = (
        "/responses",
        "/chat/completions",
        "/completions",
        "/embeddings",
    )
    for suffix in trailing_operation_suffixes:
        if lower.endswith(suffix):
            cleaned = cleaned[:-len(suffix)].rstrip("/")
            lower = cleaned.lower()
            break
    if lower.endswith("/openai/v1"):
        return f"{cleaned}/"
    if lower.endswith("/openai"):
        return f"{cleaned}/v1/"
    return f"{cleaned}/openai/v1/"


def _create_chat_completion(
    client,
    model: str,
    system: str,
    user: str,
    temp: float,
    max_tokens: int,
    reasoning_effort: Optional[str],
):
    """Create chat completion with compatibility fallbacks for model-specific parameter constraints."""
    messages = [
        {"role": "system", "content": system},
        {"role": "user", "content": user}
    ]

    use_max_completion_tokens = False
    force_default_temperature = False
    token_budget = max_tokens
    length_retry_used = False
    requested_reasoning_effort = reasoning_effort

    for _ in range(5):
        payload = {
            "model": model,
            "messages": messages,
            "temperature": 1 if force_default_temperature else temp
        }
        if requested_reasoning_effort:
            payload["reasoning_effort"] = requested_reasoning_effort
        if use_max_completion_tokens:
            payload["max_completion_tokens"] = token_budget
        else:
            payload["max_tokens"] = token_budget

        try:
            response = client.chat.completions.create(**payload)
            if response.choices:
                first_choice = response.choices[0]
                content = _extract_message_content(first_choice)
                finish_reason = getattr(first_choice, "finish_reason", None)
                if (
                    not content
                    and finish_reason == "length"
                    and not length_retry_used
                ):
                    next_budget = _get_length_retry_budget(token_budget)
                    if next_budget > token_budget:
                        logger.info(
                            f"Retrying chat completion after empty length response; "
                            f"increasing token budget from {token_budget} to {next_budget}"
                        )
                        token_budget = next_budget
                        length_retry_used = True
                        continue
            return response
        except Exception as exc:
            error_text = str(exc)
            error_lower = error_text.lower()
            handled = False

            if not use_max_completion_tokens and "Unsupported parameter" in error_text and "'max_tokens'" in error_text:
                logger.info("Retrying chat completion with max_completion_tokens parameter")
                use_max_completion_tokens = True
                handled = True

            if (
                not handled
                and requested_reasoning_effort
                and "reasoning_effort" in error_lower
                and (
                    "unsupported parameter" in error_lower
                    or "unknown parameter" in error_lower
                    or "extra inputs are not permitted" in error_lower
                    or "not support" in error_lower
                )
            ):
                logger.info("Retrying chat completion without reasoning_effort parameter")
                requested_reasoning_effort = None
                handled = True

            if (
                not force_default_temperature
                and "'temperature'" in error_text
                and (
                    "Unsupported value" in error_text
                    or "does not support" in error_text
                    or "Only the default (1) value is supported" in error_text
                )
            ):
                logger.info("Retrying chat completion with default temperature=1")
                force_default_temperature = True
                handled = True

            if handled:
                continue
            raise

    raise RuntimeError("Failed to create chat completion after compatibility retries.")


def _extract_message_content(choice) -> Optional[str]:
    """Extract text content from a chat completion choice message."""
    message = getattr(choice, "message", None)
    if not message:
        return None
    content = getattr(message, "content", None)
    if isinstance(content, str):
        cleaned = content.strip()
        return cleaned if cleaned else None
    if isinstance(content, list):
        text_parts = []
        for part in content:
            if isinstance(part, dict):
                text_value = part.get("text")
            else:
                text_value = getattr(part, "text", None)
            if isinstance(text_value, str) and text_value:
                text_parts.append(text_value)
        if text_parts:
            joined = "".join(text_parts).strip()
            return joined if joined else None
    return None


def _get_length_retry_budget(current_budget: int) -> int:
    """Return an increased token budget for one retry after empty length responses."""
    retry_cap = int(os.environ.get("LLM_LENGTH_RETRY_TOKEN_CAP", "64000"))
    growth = max(current_budget, 4000)
    return min(retry_cap, current_budget + growth)


def get_available_providers() -> dict:
    """
    Get information about available providers.

    Returns:
        Dict with provider information for each supported provider.
    """
    return {
        "openai": {
            "default_model": DEFAULT_MODELS["openai"],
            "env_var": "OPENAI_API_KEY (or AZURE_OPENAI_API_KEY + AZURE_OPENAI_ENDPOINT)",
            "install": "pip install openai",
        },
    }
