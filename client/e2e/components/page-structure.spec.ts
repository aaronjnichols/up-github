import { test, expect } from '@playwright/test';

test.describe('Page and NavBar Components', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should display nav bar with correct title', async ({ page }) => {
    const navBar = page.locator('app-nav-bar');
    await expect(navBar).toBeVisible();
    await expect(navBar.locator('h1')).toHaveText('Component Showcase');
  });

  test('should have a scrollable main content area', async ({ page }) => {
    const main = page.locator('main');
    await expect(main).toBeVisible();
    await expect(main).toHaveClass(/overflow-auto/);
  });
});
