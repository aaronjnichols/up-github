import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const filePath = new URL('./pagination-state.ts', import.meta.url);
const source = await readFile(filePath, 'utf8');
const moduleUrl = `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;
const exports = await import(moduleUrl);

assert.equal(exports.getTotalPages(11, 5), 3);
assert.equal(exports.getTotalPages(0, 5), 0);
assert.deepEqual(exports.getPageWindow(1, 10, 5), [1, 2, 3, 4, 5]);
assert.deepEqual(exports.getPageWindow(5, 10, 5), [3, 4, 5, 6, 7]);
assert.deepEqual(exports.getPageWindow(10, 10, 5), [6, 7, 8, 9, 10]);

console.log('pagination-state validator passed');
