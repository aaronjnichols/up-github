import { test, expect } from '@playwright/test';

test.describe('Date Range Picker Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should open date range picker popover', async ({ page }) => {
    const trigger = page.locator('#cally1');
    await trigger.click();
    
    const popover = page.locator('#cally-popover1');
    await expect(popover).toBeVisible();
  });

  test('should select a date range', async ({ page }) => {
    const trigger = page.locator('#cally1');
    await trigger.click();
    
    const calendar = page.locator('calendar-range');
    
    // Selecting two dates by their text. 
    // We use a regex to match the exact day number.
    const day10 = calendar.locator('button, [role="button"]').filter({ hasText: /^10$/ }).first();
    const day20 = calendar.locator('button, [role="button"]').filter({ hasText: /^20$/ }).first();
    
    await day10.click();
    await day20.click();
    
    // Popover should close after range is selected (based on complete() method)
    const popover = page.locator('#cally-popover1');
    await expect(popover).not.toBeVisible();
    
    // Check if the trigger button text updated
    const triggerText = await trigger.innerText();
    expect(triggerText).toContain('10');
    expect(triggerText).toContain('20');
  });
});
