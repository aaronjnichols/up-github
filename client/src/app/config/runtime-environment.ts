import { environment } from 'environments/environment';

type RuntimeEnvironmentConfig = {
  apiUrl?: string;
  ApiUrl?: string;
};

const runtimeEnvironmentUrls = ['/.up-local/client-runtime.json'];

export async function loadRuntimeEnvironmentConfig(fetchImpl: typeof fetch = fetch) {
  if (environment.environmentName !== 'development') {
    return;
  }

  for (const runtimeEnvironmentUrl of runtimeEnvironmentUrls) {
    try {
      const response = await fetchImpl(runtimeEnvironmentUrl, {
        cache: 'no-store',
      });

      if (!response.ok) {
        continue;
      }

      const config = (await response.json()) as RuntimeEnvironmentConfig;
      const configuredApiUrl = config.apiUrl ?? config.ApiUrl;

      if (typeof configuredApiUrl === 'string' && configuredApiUrl.trim().length > 0) {
        environment.apiUrl = configuredApiUrl;
        return;
      }
    } catch {
      continue;
    }
  }
}
