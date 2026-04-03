import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { vi } from 'vitest';
import { ApplicationInsightsService } from './application-insights-service';

describe('ApplicationInsightsService', () => {
  let fetchSpy: ReturnType<typeof vi.fn>;
  let service: ApplicationInsightsService;

  beforeEach(() => {
    fetchSpy = vi.fn().mockResolvedValue({ ok: true });
    vi.stubGlobal('fetch', fetchSpy);
    environment.applicationInsightsConnectionString = '';
    environment.environmentName = 'production';
    TestBed.configureTestingModule({
      providers: [
        ApplicationInsightsService,
        TelemetryContextService,
        provideZonelessChangeDetection(),
      ],
    });
    service = TestBed.inject(ApplicationInsightsService);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('should post missing-connection-string alert when environment is not development', () => {
    service.initialize();

    expect(fetchSpy).toHaveBeenCalledTimes(1);
    const [url, options] = fetchSpy.mock.calls[0] as [string, RequestInit];
    expect(url).toContain('/logs');
    expect(options.method).toBe('POST');
    expect(options.headers).toEqual({ 'Content-Type': 'application/json' });

    const body = JSON.parse(String(options.body));
    expect(body.level).toBe('error');
    expect(body.data.isBreaking).toBe(true);
    expect(body.data.category).toBe('runtime');
    expect(body.data.errorCode).toBe('ClientTelemetry.AppInsightsConnectionStringMissing');
    expect(body.data.source).toBe('application-insights-service');
  });

  it('should only post missing-connection-string alert once', () => {
    service.initialize();
    service.initialize();

    expect(fetchSpy).toHaveBeenCalledTimes(1);
  });

  it('should skip missing-connection-string alert in development', () => {
    environment.environmentName = 'development';

    service.initialize();

    expect(fetchSpy).not.toHaveBeenCalled();
  });

  it('should enrich telemetry payloads with display name and user id', () => {
    service.setAuthenticatedUser('user-123', 'test.user');
    const telemetryItem = { data: {} } as {
      data: Record<string, unknown>;
    };

    (
      service as unknown as { enrichTelemetry: (item: typeof telemetryItem) => boolean }
    ).enrichTelemetry(telemetryItem);

    expect(telemetryItem.data['userId']).toBe('user-123');
    expect(telemetryItem.data['displayName']).toBe('test.user');
    expect(telemetryItem.data).not.toHaveProperty('Username');
  });
});
