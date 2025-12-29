import { test, expect } from '@playwright/test';

test.describe('TextArea Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should allow typing in textarea', async ({ page }) => {
    const textarea = page.locator('app-textarea').filter({ hasText: 'Comments (Required)' }).locator('textarea');
    await textarea.fill('This is a test comment');
    await expect(textarea).toHaveValue('This is a test comment');
  });

  test('should show validation error when blurred and empty', async ({ page }) => {
    const textareaGroup = page.locator('app-textarea').filter({ hasText: 'Comments (Required)' });
    const textarea = textareaGroup.locator('textarea');
    
    await textarea.focus();
    await textarea.blur();
    
    const errorMessage = textareaGroup.getByText('This field is required');
    await expect(errorMessage).toBeVisible();
  });
});
