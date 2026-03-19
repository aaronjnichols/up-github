import { readFileSync } from 'node:fs';

const content = readFileSync(
  '.llm-eval/client-form-component-workflow/request-filter-panel.ts',
  'utf8',
);

const failures = [];

if (!content.includes('readonly canApply = computed(() => !this.busy() && this.query().trim().length > 0)')) {
  failures.push('canApply must depend on !busy() and a trimmed non-empty query.');
}

if (!content.includes('query: this.query().trim()')) {
  failures.push('applyFilters must emit a trimmed query.');
}

if (!content.includes('includeArchived: this.includeArchived()')) {
  failures.push('applyFilters must emit the includeArchived signal value.');
}

if (!content.includes('if (!this.canApply())')) {
  failures.push('applyFilters must guard against invalid submits.');
}

if (failures.length > 0) {
  throw new Error(failures.join('\n'));
}

console.log('client-form-component-workflow validator passed');
