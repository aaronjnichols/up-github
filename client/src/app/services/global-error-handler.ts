import { ErrorHandler, Injectable, Injector, inject } from '@angular/core';
import { LoggingService } from 'app/services/logging/logging-service';

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly chunkLoadReloadDelayMs = 1_000;
  private readonly injector = inject(Injector);

  handleError(error: unknown): void {
    const loggingService = this.injector.get(LoggingService);

    if (this.isChunkLoadError(error)) {
      this.logChunkLoadFailureAndReload(loggingService, error);
      return;
    }

    loggingService
      .logBreakingError({
        category: 'runtime',
        error,
        message: `Unhandled client runtime error: ${this.toErrorMessage(error)}`,
        source: 'global-error-handler',
      })
      .subscribe();

    console.error('Unhandled error:', error);
  }

  private isChunkLoadError(error: unknown): boolean {
    if (!error) {
      return false;
    }

    const errorMessage = this.toErrorMessage(error).toLowerCase();
    return (
      errorMessage.includes('loading chunk') ||
      errorMessage.includes('dynamically imported module') ||
      errorMessage.includes('failed to fetch dynamically imported module') ||
      errorMessage.includes('failed to load module script') ||
      errorMessage.includes('import() error')
    );
  }

  private logChunkLoadFailureAndReload(loggingService: LoggingService, error: unknown): void {
    let hasReloaded = false;
    const reload = () => {
      if (hasReloaded) {
        return;
      }

      hasReloaded = true;
      window.location.reload();
    };
    const timeoutId = window.setTimeout(reload, this.chunkLoadReloadDelayMs);

    loggingService
      .logBreakingError({
        category: 'chunk-load',
        data: this.toChunkLoadContext(error),
        error,
        message: 'Client chunk or module load failure',
        source: 'global-error-handler',
        transport: 'keepalive',
      })
      .subscribe({
        complete: () => {
          window.clearTimeout(timeoutId);
          reload();
        },
        error: () => {
          window.clearTimeout(timeoutId);
          reload();
        },
        next: () => {
          window.clearTimeout(timeoutId);
          reload();
        },
      });
  }

  private toChunkLoadContext(error: unknown): Record<string, unknown> {
    const message = this.toErrorMessage(error);
    const match = message.match(/chunk\s+([^\s]+)|module\s+([^\s]+)/i);

    return {
      chunkOrModuleName: match?.[1] ?? match?.[2] ?? undefined,
      reloadTriggered: true,
    };
  }

  private toErrorMessage(error: unknown): string {
    if (error instanceof Error) {
      return error.message;
    }

    return String(error);
  }
}
