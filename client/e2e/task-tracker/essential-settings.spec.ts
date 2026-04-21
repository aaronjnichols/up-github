import { expect, Page, test } from '@playwright/test';
import { setupTaskTrackerApi } from './helpers';

const checkboxWithinLabel = (page: Page, label: string) =>
  page
    .locator('label')
    .filter({ has: page.getByText(label, { exact: true }) })
    .locator('input[type="checkbox"]')
    .first();

test.describe('Task Tracker Essential Settings', () => {
  test('persists personal board settings and updates project details', async ({ page }) => {
    const state = await setupTaskTrackerApi(page);

    await page.goto('/task-tracker');

    await page.locator('button[title="Personal Settings"]').click();
    await page.getByRole('button', { exact: true, name: 'Board View' }).click();
    await checkboxWithinLabel(page, 'Hide Sub-tasks').check();

    await expect.poll(() => state.updateSettingsPayloads.length).toBe(1);
    expect(state.updateSettingsPayloads[0]).toEqual({
      hideSubTasksInBoard: true,
      subTasksEnabled: true,
    });

    await page.keyboard.press('Escape');
    await page.getByRole('button', { exact: true, name: 'Board' }).click();
    await expect(page.locator('.task-card').filter({ hasText: 'Personal Parent Task' })).toBeVisible();
    await expect(page.locator('.task-card').filter({ hasText: 'Personal Sub-task' })).not.toBeVisible();

    await page.getByRole('button', { name: /Existing Project/ }).click();
    await page.locator('button[title="Project Settings"]').click();
    await page.getByRole('button', { exact: true, name: 'Notifications' }).click();
    await checkboxWithinLabel(page, 'Email me when I’m assigned a task').uncheck();

    await expect.poll(() => state.updateProjectNotificationSettingsPayloads.length).toBe(1);
    expect(state.updateProjectNotificationSettingsPayloads[0]).toEqual({
      payload: {
        taskAssignmentEmailEnabled: false,
      },
      projectId: 101,
    });

    await page.getByRole('button', { exact: true, name: 'General' }).click();
    await page.getByLabel('Project Name').fill('Existing Project Updated');
    await page.getByLabel('Description').fill('Updated from Playwright settings coverage.');
    await page.getByRole('button', { name: 'Update Project' }).click();

    await expect.poll(() => state.updateProjectPayloads.length).toBe(1);
    expect(state.updateProjectPayloads[0]).toMatchObject({
      payload: {
        description: 'Updated from Playwright settings coverage.',
        name: 'Existing Project Updated',
        subTaskAssigneesEnabled: true,
        subTasksEnabled: true,
      },
      projectId: 101,
    });

    await expect(page.getByRole('heading', { name: 'Existing Project Updated' })).toBeVisible();
    await expect(page.getByText('Updated from Playwright settings coverage.')).toBeVisible();
  });
});
