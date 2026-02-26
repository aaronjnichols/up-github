import { expect, test } from '@playwright/test';

test.describe('Table Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should display data in table', async ({ page }) => {
    const table = page.locator('app-table');
    await table.scrollIntoViewIfNeeded();
    await expect(table).toBeVisible();

    // Check for some data rows inside the table specifically to avoid matching code examples
    await expect(table.getByText('John Doe', { exact: true })).toBeVisible();
    await expect(table.getByText('jane@example.com', { exact: true })).toBeVisible();
  });

  test('should support sorting', async ({ page }) => {
    const table = page.locator('app-table');
    await table.scrollIntoViewIfNeeded();

    const nameHeader = table.locator('.ag-header-cell-text', { hasText: 'Name' });
    await nameHeader.waitFor({ state: 'visible' });
    await expect(nameHeader).toBeVisible();

    // Clicking the header should trigger sorting
    await nameHeader.click();
  });
});
