import { test, expect } from '@playwright/test';

test.describe('Modal Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should open and close modal', async ({ page }) => {
    const openBtn = page.getByRole('button', { name: 'Open Modal' });
    const modal = page.locator('app-modal');
    const dialog = modal.locator('dialog');
    
    // Initially hidden
    await expect(dialog).not.toBeVisible();
    
        // Open modal
    
        await openBtn.click();
    
        await expect(dialog).toBeVisible();
    
        await expect(page.getByText('This is a modal dialog with customizable content.', { exact: true })).toBeVisible();
    
        
    
        // Close modal via Confirm button in footer
    
    
    const confirmBtn = modal.getByRole('button', { name: 'Confirm' });
    await confirmBtn.click();
    await expect(dialog).not.toBeVisible();
  });
});
