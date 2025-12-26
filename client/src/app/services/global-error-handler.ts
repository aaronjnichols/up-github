import { ErrorHandler, Injectable } from '@angular/core';

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  handleError(error: unknown): void {
    if (this.isChunkLoadError(error)) {
      window.location.reload();
      return;
    }

    console.error('Unhandled error:', error);
  }

  private isChunkLoadError(error: unknown): boolean {
    if (!error) {
      return false;
    }

    const errorString = error.toString().toLowerCase();
    const chunkLoadErrorPatterns = [
      'loading chunk',
      'failed to fetch',
      'dynamically imported module',
      'import() error',
    ];

    return chunkLoadErrorPatterns.some((pattern) => errorString.includes(pattern));
  }
}
