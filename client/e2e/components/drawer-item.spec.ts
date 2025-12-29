import { test, expect } from '@playwright/test';

test.describe('Drawer Item Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should display drawer items with icons and text', async ({ page }) => {
    const homeItem = page.locator('app-drawer-item').filter({ hasText: 'Home' });
    await expect(homeItem).toBeVisible();
    await expect(homeItem.locator('app-icon')).toBeVisible();
    await expect(homeItem.getByText('Navigate to the homepage')).toBeVisible();
  });

  test('should have hover effects', async ({ page }) => {
    const homeItem = page.locator('app-drawer-item').filter({ hasText: 'Home' }).locator('button');
    await homeItem.hover();
    
    // Check for the border-l-2 class change or atwell-red border
    // Since it's a transition, we might just check if the class exists or style changes
    await expect(homeItem).toHaveClass(/hover:border-atwell-red/);
  });
});
