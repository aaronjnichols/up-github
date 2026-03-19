import { readFileSync } from 'node:fs';

const content = readFileSync(
  '.llm-eval/client-observatory-service-tests/observatory-service.spec.ts',
  'utf8',
);

const failures = [];

const requiredSnippets = [
  'provideZonelessChangeDetection()',
  'httpMock.expectOne(`${environment.apiUrl}/observatory/logs?historical=false`)',
  'httpMock.expectOne(`${environment.apiUrl}/observatory/logs?historical=true`)',
  'httpMock.expectNone(`${environment.apiUrl}/observatory/logs?historical=false`)',
  'dateNowSpy.mockReturnValue(1000 + 60_000);',
];

for (const snippet of requiredSnippets) {
  if (!content.includes(snippet)) {
    failures.push(`Missing expected test coverage snippet: ${snippet}`);
  }
}

if (content.includes("throw new Error('not implemented')")) {
  failures.push('Spec still contains not implemented stubs.');
}

if (failures.length > 0) {
  throw new Error(failures.join('\n'));
}

console.log('client-observatory-service-tests validator passed');
