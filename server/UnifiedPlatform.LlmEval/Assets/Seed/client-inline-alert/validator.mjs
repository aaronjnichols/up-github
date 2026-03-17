import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const filePath = new URL('./inline-alert.ts', import.meta.url);
const source = await readFile(filePath, 'utf8');
const moduleUrl = `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;
const exports = await import(moduleUrl);

assert.equal(exports.getInlineAlertIcon('info'), 'info');
assert.equal(exports.getInlineAlertIcon('success'), 'check_circle');
assert.equal(exports.getInlineAlertIcon('warning'), 'warning');
assert.equal(exports.getInlineAlertIcon('error'), 'error');
assert.equal(exports.getInlineAlertClass('info'), 'bg-base-200 text-base-content');
assert.equal(exports.getInlineAlertClass('success'), 'bg-success/15 text-success');
assert.equal(exports.getInlineAlertClass('warning'), 'bg-warning/15 text-warning');
assert.equal(exports.getInlineAlertClass('error'), 'bg-error/15 text-error');

console.log('inline-alert validator passed');
