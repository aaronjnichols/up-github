import { execSync } from 'node:child_process';

execSync('npx vitest run .llm-eval/client-test-toast-service/toast.service.spec.ts', {
  stdio: 'inherit',
});
