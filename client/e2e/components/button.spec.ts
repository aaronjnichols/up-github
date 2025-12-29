import { test, expect } from '@playwright/test';

test.describe('Button Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should display all button colors', async ({ page }) => {
    const buttons = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Button Component")') }).locator('app-button');
    await expect(buttons).toHaveCount(28); 
    
    const primaryButton = page.getByRole('button', { name: 'Primary' }).first();
    await expect(primaryButton).toBeVisible();
  });

  test('should handle clicks', async ({ page }) => {
    const btn = page.getByRole('button', { name: 'Default' }).first();
    await btn.click();
  });

  test('should show disabled state', async ({ page }) => {
    const disabledBtn = page.getByRole('button', { name: 'Disabled Button' });
    await expect(disabledBtn).toBeDisabled();
  });

  test('should show loading state', async ({ page }) => {
    // Find the button that contains a loading spinner
    const loadingBtn = page.locator('app-button').filter({ has: page.locator('.loading') }).first();
    await expect(loadingBtn).toBeVisible();
    await expect(loadingBtn.locator('.loading')).toBeVisible();
  });
});
