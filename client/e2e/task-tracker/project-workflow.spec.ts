import { expect, Page, test } from '@playwright/test';
import { setupTaskTrackerApi } from './helpers';

const boardDropZone = (page: Page, status: string) =>
  page
    .locator('app-board-column')
    .filter({ has: page.getByText(status, { exact: true }) })
    .locator('[cdkdroplist]')
    .first();

const dragTaskCardToStatus = async (page: Page, taskTitle: string, status: string) => {
  const taskCard = page.locator('.task-card').filter({ hasText: taskTitle }).first();
  const dropZone = boardDropZone(page, status);

  await taskCard.scrollIntoViewIfNeeded();
  await dropZone.scrollIntoViewIfNeeded();

  const source = await taskCard.boundingBox();
  const target = await dropZone.boundingBox();

  if (!source || !target) {
    throw new Error(`Unable to resolve drag coordinates for "${taskTitle}" to "${status}"`);
  }

  await page.mouse.move(source.x + source.width / 2, source.y + source.height / 2);
  await page.mouse.down();
  await page.mouse.move(source.x + source.width / 2 + 24, source.y + source.height / 2 + 24, {
    steps: 8,
  });
  await page.mouse.move(target.x + target.width / 2, target.y + Math.min(target.height / 2, 120), {
    steps: 20,
  });
  await page.mouse.up();
};

test.describe('Task Tracker Project Workflow', () => {
  test('covers project task create, edit, board move, and drag payload capture', async ({ page }) => {
    const state = await setupTaskTrackerApi(page);

    await page.goto('/task-tracker');
    await page.getByRole('button', { name: /Existing Project/ }).click();

    await expect(page.getByRole('heading', { name: 'Existing Project' })).toBeVisible();

    await page.getByRole('button', { name: 'Add Task' }).click();
    await page.getByPlaceholder('Task title').fill('Regression Project Task');
    await page.getByRole('button', { name: 'Create Task' }).click();

    await expect.poll(() => state.createTaskPayloads.length).toBe(1);
    expect(state.createTaskPayloads[0]).toMatchObject({
      projectId: 101,
      title: 'Regression Project Task',
    });
    await expect(page.getByText('Regression Project Task')).toBeVisible();

    await page.getByText('Regression Project Task').click();
    await page.getByPlaceholder('Task title').fill('Regression Project Task Updated');
    await page.getByRole('button', { name: 'Save Changes' }).click();

    await expect
      .poll(() => state.updateTaskPayloads.some((entry) => entry.payload.title === 'Regression Project Task Updated'))
      .toBe(true);

    await page.getByRole('button', { exact: true, name: 'Board' }).click();
    await expect(page.locator('.task-card').filter({ hasText: 'Regression Project Task Updated' })).toBeVisible();

    await dragTaskCardToStatus(page, 'Regression Project Task Updated', 'In Progress');

    await expect
      .poll(() =>
        state.updateTaskPayloads.some(
          (entry) =>
            entry.payload.status === 'In Progress' &&
            state.tasks.some(
              (task) => task.id === entry.taskId && task.title === 'Regression Project Task Updated',
            ),
        ),
      )
      .toBe(true);
    await expect(
      page
        .locator('app-board-column')
        .filter({ has: page.getByText('In Progress', { exact: true }) })
        .locator('.task-card')
        .filter({ hasText: 'Regression Project Task Updated' }),
    ).toBeVisible();
  });

  test('returns to the project route when a task deep link is closed', async ({ page }) => {
    await setupTaskTrackerApi(page);

    await page.goto('/task-tracker/projects/101/tasks/201');

    await expect(page.getByPlaceholder('Task title')).toHaveValue('Project Task Alpha');
    await page.getByRole('button', { name: 'Cancel' }).click();

    await expect(page).toHaveURL(/\/task-tracker\/projects\/101$/);
  });
});
