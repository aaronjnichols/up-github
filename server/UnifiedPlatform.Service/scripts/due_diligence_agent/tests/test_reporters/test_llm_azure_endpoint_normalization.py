import importlib.util
import os

import pytest


_llm_path = os.path.join(
    os.path.dirname(__file__), "..", "..", "src",
    "due_diligence_agent", "reporters", "llm.py"
)
_spec = importlib.util.spec_from_file_location("llm", _llm_path)
_llm_module = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_llm_module)

_normalize_azure_base_url = _llm_module._normalize_azure_base_url


def test_normalize_azure_base_url_accepts_foundry_responses_endpoint():
    endpoint = (
        "https://atwell-ai-east-us-2-resource.services.ai.azure.com/"
        "api/projects/atwell-ai-east-us-2/openai/v1/responses"
    )

    assert _normalize_azure_base_url(endpoint) == (
        "https://atwell-ai-east-us-2-resource.services.ai.azure.com/"
        "api/projects/atwell-ai-east-us-2/openai/v1/"
    )


@pytest.mark.parametrize("deployment_name", ["responses", "completions", "embeddings"])
def test_normalize_azure_base_url_keeps_deployment_names_that_match_operation_suffixes(
    deployment_name: str,
):
    endpoint = (
        "https://example-resource.openai.azure.com/"
        f"openai/deployments/{deployment_name}"
    )

    assert _normalize_azure_base_url(endpoint) == (
        "https://example-resource.openai.azure.com/openai/v1/"
    )
