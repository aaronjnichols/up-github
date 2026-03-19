import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const filePath = new URL('./sort-key.ts', import.meta.url);
const source = await readFile(filePath, 'utf8');
const moduleUrl = `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;
const exports = await import(moduleUrl);

const items = [
  { id: 1, priority: 2, name: 'Bravo' },
  { id: 2, priority: 1, name: 'Charlie' },
  { id: 3, priority: 2, name: 'Alpha' },
];

assert.deepEqual(
  exports.sortByFields(items, [{ key: 'priority', direction: 'asc' }]).map((item) => item.id),
  [2, 1, 3],
);
assert.deepEqual(
  exports.sortByFields(items, [{ key: 'priority', direction: 'desc' }]).map((item) => item.id),
  [1, 3, 2],
);
assert.deepEqual(
  exports
    .sortByFields(items, [
      { key: 'priority', direction: 'asc' },
      { key: 'name', direction: 'asc' },
    ])
    .map((item) => item.id),
  [2, 3, 1],
);
assert.deepEqual(
  exports.sortByFields(items, [{ key: 'name', direction: 'asc' }]).map((item) => item.id),
  [3, 1, 2],
);

console.log('sort-key validator passed');
