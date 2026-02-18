import { expect, test } from '@playwright/test';

test.describe('Dropdown Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should open dropdown and select an item', async ({ page }) => {
    const dropdown = page.locator('app-dropdown').first();
    const trigger = dropdown.locator('button').first();

    // Open dropdown
    await trigger.click();

    // Check if dropdown list is visible
    const list = dropdown.getByRole('listbox');
    await expect(list).toBeVisible();

    // Select "Option 2"
    const option2 = list.getByText('Option 2');
    await option2.click({ force: true });

    // Check if dropdown is closed
    await expect(list).not.toBeVisible();

    // Check if selection is displayed (the Demo page shows "Selected: Option 2" below)
    await expect(page.getByText('Selected: Option 2')).toBeVisible();
  });

  test('should filter items when typing', async ({ page }) => {
    const dropdown = page.locator('app-dropdown').first();
    const trigger = dropdown.locator('button').first();
    await trigger.click();

    const input = dropdown.locator('input[type="text"]');
    await input.pressSequentially('Option 39', { delay: 100 });

    // Check if list is visible
    const list = dropdown.getByRole('listbox');
    await expect(list).toBeVisible();

    // Check that only one option is visible in the list (Option 39 is unique enough)
    const options = list.getByRole('option');
    await expect(options).toHaveCount(1);
    await expect(options).toHaveText(/Option 39/);
  });
});
