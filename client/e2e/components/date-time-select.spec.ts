import { test, expect } from '@playwright/test';

test.describe('Date Time Select Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should allow changing start date and time', async ({ page }) => {
    const startDateInput = page.locator('#startDate');
    const startTimeInput = page.locator('app-date-time-select input[type="time"]').first();

    await startDateInput.clear();
    await startDateInput.fill('2025-12-26');
    await startDateInput.blur();
    await startTimeInput.clear();
    await startTimeInput.fill('09:00');
    await startTimeInput.blur();

    await expect(startDateInput).toHaveValue('2025-12-26');
    await expect(startTimeInput).toHaveValue('09:00');
  });

  test('should allow changing end date and time', async ({ page }) => {
    const endDateInput = page.locator('#endDate');
    const endTimeInput = page.locator('app-date-time-select input[type="time"]').last();

    await endDateInput.clear();
    await endDateInput.fill('2025-12-27');
    await endDateInput.blur();
    await endTimeInput.clear();
    await endTimeInput.fill('18:00');
    await endTimeInput.blur();

    await expect(endDateInput).toHaveValue('2025-12-27');
    await expect(endTimeInput).toHaveValue('18:00');
  });

  test('should sync end date to start date if end date is earlier', async ({ page }) => {
    const startDateInput = page.locator('#startDate');
    const endDateInput = page.locator('#endDate');

    await endDateInput.clear();
    await endDateInput.fill('2025-01-01');
    await endDateInput.blur();
    await page.waitForTimeout(100);

    await startDateInput.clear();
    await startDateInput.fill('2025-12-26');
    await startDateInput.blur();
    await page.waitForTimeout(100);

    await expect(endDateInput).toHaveValue('2025-12-26');
  });
});
