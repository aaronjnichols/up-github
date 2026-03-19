import { execSync } from 'node:child_process';

execSync(
  'node ./node_modules/vitest/vitest.mjs run .llm-eval/client-task-filter-store/task-filter-store.spec.ts --config .llm-eval/client-task-filter-store/vitest.config.mjs',
  {
    stdio: 'inherit',
  },
);
