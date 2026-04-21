import { environment } from 'environments/environment';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { loadRuntimeEnvironmentConfig } from './runtime-environment';

describe('loadRuntimeEnvironmentConfig', () => {
  const originalApiUrl = environment.apiUrl;
  const originalEnvironmentName = environment.environmentName;

  afterEach(() => {
    environment.apiUrl = originalApiUrl;
    environment.environmentName = originalEnvironmentName;
    vi.restoreAllMocks();
  });

  it('updates the development api url when runtime config exists', async () => {
    environment.environmentName = 'development';
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
      new Response(
        JSON.stringify({
          apiUrl: 'https://localhost:9001',
        }),
        {
          status: 200,
          headers: {
            'Content-Type': 'application/json',
          },
        },
      ),
    );

    await loadRuntimeEnvironmentConfig(fetchMock);

    expect(fetchMock).toHaveBeenCalledWith('/.up-local/client-runtime.json', {
      cache: 'no-store',
    });
    expect(environment.apiUrl).toBe('https://localhost:9001');
  });

  it('keeps the default api url when runtime config is missing', async () => {
    environment.environmentName = 'development';
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
      new Response(null, {
        status: 404,
      }),
    );

    await loadRuntimeEnvironmentConfig(fetchMock);

    expect(fetchMock).toHaveBeenCalledWith('/.up-local/client-runtime.json', {
      cache: 'no-store',
    });
    expect(environment.apiUrl).toBe(originalApiUrl);
  });
});
