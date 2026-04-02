import { provideHttpClient } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { GlobalErrorHandler } from 'app/services/global-error-handler';
import { LoggingService } from 'app/services/logging/logging-service';
import { of, Subject } from 'rxjs';
import { vi } from 'vitest';

describe('GlobalErrorHandler', () => {
  let handler: GlobalErrorHandler;
  let loggingServiceSpy: {
    logBreakingError: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    loggingServiceSpy = {
      logBreakingError: vi.fn().mockReturnValue(of(null)),
    };

    TestBed.configureTestingModule({
      providers: [
        GlobalErrorHandler,
        provideHttpClient(),
        provideZonelessChangeDetection(),
        { provide: LoggingService, useValue: loggingServiceSpy as unknown as LoggingService },
      ],
    });

    handler = TestBed.inject(GlobalErrorHandler);
  });

  it('should forward runtime errors to breaking logs', () => {
    const consoleErrorSpy = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const error = new Error('runtime failure');

    handler.handleError(error);

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        category: 'runtime',
        message: 'Unhandled client runtime error: runtime failure',
      }),
    );

    consoleErrorSpy.mockRestore();
  });

  it('should keep generic fetch failures on the runtime path', () => {
    const consoleErrorSpy = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const error = new TypeError('Failed to fetch');

    handler.handleError(error);

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        category: 'runtime',
        message: 'Unhandled client runtime error: Failed to fetch',
      }),
    );

    consoleErrorSpy.mockRestore();
  });

  it('should wait for chunk-load logging before reloading', () => {
    vi.useFakeTimers();
    const setTimeoutSpy = vi.spyOn(window, 'setTimeout');
    const clearTimeoutSpy = vi.spyOn(window, 'clearTimeout');
    const logSubject = new Subject<null>();
    loggingServiceSpy.logBreakingError.mockReturnValue(logSubject.asObservable());

    handler.handleError(new Error('Loading chunk 7 failed.'));

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        category: 'chunk-load',
        transport: 'keepalive',
      }),
    );
    expect(setTimeoutSpy).toHaveBeenCalledWith(expect.any(Function), 1_000);
    expect(clearTimeoutSpy).not.toHaveBeenCalled();
    vi.useRealTimers();
  });
});
