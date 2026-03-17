import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const filePath = new URL('./status-badge.ts', import.meta.url);
const source = await readFile(filePath, 'utf8');
const moduleUrl = `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;
const exports = await import(moduleUrl);

assert.equal(exports.getStatusBadgeLabel('active'), 'Active');
assert.equal(exports.getStatusBadgeLabel('blocked'), 'Blocked');
assert.equal(exports.getStatusBadgeClass('active'), 'badge-success');
assert.equal(exports.getStatusBadgeClass('blocked'), 'badge-error');
assert.equal(exports.getStatusBadgeClass('paused'), 'badge-warning');

console.log('status-badge validator passed');
