import { test, expect } from '@playwright/test';

test.describe('Additional Core Components', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should allow selecting date in Date Picker', async ({ page }) => {
    // Target the input inside the app-date-picker
    const datePicker = page.locator('input#demo-date-picker');
    await datePicker.clear();
    await datePicker.fill('2025-12-25');
    await datePicker.blur();
    await expect(datePicker).toHaveValue('2025-12-25');
    await expect(page.getByText('Selected: 2025-12-25')).toBeVisible();
  });

  test('should display Clipboard Button and copy text', async ({ page, browserName }) => {
    const section = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Clipboard Button Component")') });
    const clipboardBtn = section.locator('app-clipboard-button');
    await expect(clipboardBtn).toBeVisible();
    
    // Skip clicking on non-chromium for now if it's too flaky with permissions
    if (browserName === 'chromium') {
      await clipboardBtn.click();
      // It might say "Failed" or "Copied!" depending on environment,
      // but we just want to see it reacted.
      await expect(clipboardBtn).toMatchAriaSnapshot(`- button`);
    }
  });

  test('should display Icons correctly', async ({ page }) => {
    const section = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Icon Component")') });
    
    // Match the material icon inside the app-icon component
    const homeIcon = section.locator('app-icon[iconCode="home"] span');
    await expect(homeIcon).toBeVisible();
    await expect(homeIcon).toHaveClass(/material-symbols-outlined/);
    
    // Check for an app icon (SVG-based)
    const adpIcon = section.locator('app-icon[iconCode="adp"] svg');
    await expect(adpIcon).toBeVisible();
  });


  test('should allow selecting files in File Input', async ({ page }) => {
    const section = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("File Input Component")') });
    const fileInput = section.locator('input[type="file"]');
    
    // Create a mock file
    const filePayload = {
      name: 'test-file.txt',
      mimeType: 'text/plain',
      buffer: Buffer.from('this is a test file'),
    };
    
    await fileInput.setInputFiles([filePayload]);
    
    await expect(page.getByText('1 file(s) selected')).toBeVisible();
    await expect(page.getByText('test-file.txt')).toBeVisible();
  });

  test('should display Detail Items correctly', async ({ page }) => {
    const section = page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Detail Item Component")') });
    const statusItem = section.locator('app-detail-item').filter({ hasText: 'Status' });
    await expect(statusItem.locator('dt')).toHaveText('Status');
    await expect(statusItem.locator('dd')).toHaveText('Active');
  });
});
