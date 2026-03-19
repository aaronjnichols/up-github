import { execSync } from 'node:child_process';

execSync('npx vitest run .llm-eval/client-refactor-legacy-component-to-repo-style/legacy-pill.spec.ts', {
  stdio: 'inherit',
});
