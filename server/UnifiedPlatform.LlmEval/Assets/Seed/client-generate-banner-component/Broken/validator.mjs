import { execSync } from 'node:child_process';

execSync('npx vitest run .llm-eval/client-generate-banner-component/banner.spec.ts', {
  stdio: 'inherit',
});
