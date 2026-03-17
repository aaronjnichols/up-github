import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const filePath = new URL('./duration-format.ts', import.meta.url);
const source = await readFile(filePath, 'utf8');
const moduleUrl = `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;
const exports = await import(moduleUrl);

assert.equal(exports.formatDuration(0), '0s');
assert.equal(exports.formatDuration(-1), '0s');
assert.equal(exports.formatDuration(90_000), '1m 30s');
assert.equal(exports.formatDuration(3_600_000), '1h');
assert.equal(exports.formatDuration(5_400_000), '1h 30m');

console.log('duration-format validator passed');
