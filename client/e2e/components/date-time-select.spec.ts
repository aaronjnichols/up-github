import { test, expect } from '@playwright/test';

test.describe('Date Time Select Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
  });

  test('should allow changing start date and time', async ({ page }) => {
    const startDateInput = page.locator('#startDate');
    const startTimeInput = page.locator('app-date-time-select input[type="time"]').first();
    
    await startDateInput.fill('2025-12-26');
    await startDateInput.blur();
    await startTimeInput.fill('09:00');
    await startTimeInput.blur();
    
    await expect(startDateInput).toHaveValue('2025-12-26');
    await expect(startTimeInput).toHaveValue('09:00');
  });

  test('should allow changing end date and time', async ({ page }) => {
    const endDateInput = page.locator('#endDate');
    const endTimeInput = page.locator('app-date-time-select input[type="time"]').last();
    
    await endDateInput.fill('2025-12-27');
    await endDateInput.blur();
    await endTimeInput.fill('18:00');
    await endTimeInput.blur();
    
    await expect(endDateInput).toHaveValue('2025-12-27');
    await expect(endTimeInput).toHaveValue('18:00');
  });

  test('should sync end date to start date if end date is earlier', async ({ page }) => {
    const startDateInput = page.locator('#startDate');
    const endDateInput = page.locator('#endDate');
    
    // Set end date first
    await endDateInput.fill('2025-01-01');
    await endDateInput.blur();
    
    // Then set start date to something later
    await startDateInput.fill('2025-12-26');
    await startDateInput.blur();
    
    // In demo, it should sync end date to start date
    await expect(endDateInput).toHaveValue('2025-12-26');
  });
});
