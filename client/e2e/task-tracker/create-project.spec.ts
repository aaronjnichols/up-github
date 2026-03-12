import { expect, test } from '@playwright/test';
import { setupTaskTrackerApi } from './helpers';

test.describe('Task Tracker Project Creation', () => {
  test('creates a blank project from the sidebar modal', async ({ page }) => {
    const state = await setupTaskTrackerApi(page);
    const projectName = 'Playwright Blank Project';
    const projectDescription = 'Created through the task tracker modal.';

    await page.goto('/task-tracker');

    await expect(page.getByRole('heading', { name: 'My Tasks' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Add Project' })).toBeVisible();

    await page.getByRole('button', { name: 'Add Project' }).click();

    const dialog = page.locator('app-modal').filter({
      has: page.getByText('Create New Project', { exact: true }),
    });
    await expect(dialog.locator('.modal-box')).toBeVisible();

    await dialog.locator('input').first().fill(projectName);
    await dialog.locator('textarea').fill(projectDescription);
    await expect(dialog.locator('#templateSelect')).toContainText('No Template (Blank Project)');
    await expect(dialog.getByRole('button', { name: 'Create Project' })).toBeEnabled();

    await dialog.getByRole('button', { name: 'Create Project' }).click();

    await expect.poll(() => state.createProjectPayloads.length).toBe(1);
    expect(state.createProjectPayloads[0]).toEqual({
      name: projectName,
      description: projectDescription,
      subTasksEnabled: false,
      subTaskAssigneesEnabled: true,
      templateId: null,
    });

    await expect(dialog.locator('.modal-box')).not.toBeVisible();
    await expect(page.getByText('Project created successfully.')).toBeVisible();
    await expect(page.locator('aside')).toContainText(projectName);
  });
});
