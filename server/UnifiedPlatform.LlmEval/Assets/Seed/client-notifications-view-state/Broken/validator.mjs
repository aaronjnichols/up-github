import { readFileSync } from 'node:fs';

const content = readFileSync(
  '.llm-eval/client-notifications-view-state/notifications-view.ts',
  'utf8',
);

const failures = [];

if (!content.includes('const notifications = this.filteredNotifications()')) {
  failures.push('notificationSummary must use the filtered notifications.');
}

if (
  !content.includes('getUTCFullYear()') ||
  !content.includes('getUTCMonth()') ||
  !content.includes('getUTCDate()')
) {
  failures.push('filteredNotifications must compare the selected day using UTC calendar parts.');
}

if (!content.includes('readTimeUtc: Date.now()')) {
  failures.push('markAsRead must stamp readTimeUtc with Date.now().');
}

if (failures.length > 0) {
  throw new Error(failures.join('\n'));
}

console.log('client-notifications-view-state validator passed');
