import { defineConfig } from 'vitest/config';
import { fileURLToPath } from 'node:url';

export default defineConfig({
  resolve: {
    alias: {
      app: fileURLToPath(new URL('./src/app', import.meta.url)),
      environments: fileURLToPath(new URL('./src/environments', import.meta.url)),
    },
  },
  test: {
    globals: true,
    environment: 'jsdom',
    setupFiles: ['src/test-setup.ts'],
    coverage: {
      enabled: false,
      provider: 'v8',
      reporter: ['text', 'html', 'lcov', 'json'],
      reportsDirectory: './coverage',
      exclude: [
        'node_modules/**',
        'src/test-setup.ts',
        'src/test-providers.ts',
        '**/*.spec.ts',
        '**/*.config.ts',
        '**/environments/**',
        'src/main.ts',
        '**/*.routes.ts',
        '**/viewmodels/**',
        '**/models/**',
      ],
      all: true,
      include: ['src/**/*.ts'],
      thresholds: {
        lines: 50,
        functions: 50,
        branches: 40,
        statements: 50,
        autoUpdate: false,
      },
    },
    pool: 'threads',
    isolate: false,
    maxThreads: 8,
    testTimeout: 10000,
    hookTimeout: 10000,
    teardownTimeout: 10000,
    include: ['src/**/*.spec.ts'],
    exclude: ['node_modules/**', 'dist/**', 'coverage/**'],
    reporters: ['verbose'],
    onConsoleLog: (log: string) => {
      if (
        log.includes('matchMedia') ||
        log.includes('AbortSignal') ||
        log.includes('ResizeObserver')
      ) {
        return false;
      }
    },
    silent: false,
    passWithNoTests: false,
  },
});
