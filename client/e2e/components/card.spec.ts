import { test, expect } from '@playwright/test';

test.describe('Card Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should display cards with titles', async ({ page }) => {
    const buttonCard = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Button Component")') });
    await expect(buttonCard).toBeVisible();
    await expect(buttonCard.locator('.card-title')).toHaveText('Button Component');
  });

  test('should have shadow and hover effects', async ({ page }) => {
    const card = page.locator('app-card .card').first();
    await expect(card).toHaveClass(/shadow-sm/);
    
    await card.hover();
    await expect(card).toHaveClass(/hover:shadow-md/);
  });
});
