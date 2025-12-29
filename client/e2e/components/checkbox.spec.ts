import { test, expect } from '@playwright/test';

test.describe('Checkbox Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should toggle checkbox', async ({ page }) => {
    // Find checkbox input within the app-checkbox component that has the text "Option 1"
    const checkbox = page.locator('app-checkbox').filter({ hasText: 'Option 1' }).locator('input');
    
    // Initial state (Option 1 is false in demo)
    await expect(checkbox).not.toBeChecked();
    
    // Click to check
    await checkbox.check();
    await expect(checkbox).toBeChecked();
    
    // Click to uncheck
    await checkbox.uncheck();
    await expect(checkbox).not.toBeChecked();
  });

  test('should have initial checked state', async ({ page }) => {
    // Option 2 is true in demo
    const checkbox = page.locator('app-checkbox').filter({ hasText: 'Option 2' }).locator('input');
    await expect(checkbox).toBeChecked();
  });
});
