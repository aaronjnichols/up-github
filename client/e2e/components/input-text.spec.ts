import { test, expect } from '@playwright/test';

test.describe('Input Text Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should allow typing in input', async ({ page }) => {
    const usernameInput = page.locator('app-input-text').filter({ hasText: 'Username' }).locator('input');
    await usernameInput.fill('testuser');
    await expect(usernameInput).toHaveValue('testuser');
  });

  test('should show validation error for invalid email', async ({ page }) => {
    const emailGroup = page.locator('app-input-text').filter({ hasText: 'Email' });
    const emailInput = emailGroup.locator('input');
    
    await emailInput.fill('invalid-email');
    await emailInput.blur();
    
    // Target the error message specifically by its text to avoid matching the required asterisk
    const errorMessage = emailGroup.getByText('Enter a valid email please');
    await expect(errorMessage).toBeVisible();
  });
});
