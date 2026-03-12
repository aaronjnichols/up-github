import { expect, Page, test } from '@playwright/test';
import { setupTaskTrackerApi } from './helpers';

const hideCompletedToggle = (page: Page) =>
  page.locator('div:has(> span:text-is("Hide Completed")) input[type="checkbox"]').first();

const clickQuickStatusButton = async (page: Page, taskTitle: string, buttonName: 'Mark Complete' | 'Mark Incomplete') => {
  const title = page.getByText(taskTitle, { exact: true }).first();
  await title.scrollIntoViewIfNeeded();

  const titleBox = await title.boundingBox();
  if (!titleBox) {
    throw new Error(`Unable to resolve task row coordinates for "${taskTitle}"`);
  }

  const buttons = page.getByRole('button', { name: buttonName });
  const buttonCount = await buttons.count();
  let bestIndex = -1;
  let bestDistance = Number.POSITIVE_INFINITY;

  for (let index = 0; index < buttonCount; index += 1) {
    const buttonBox = await buttons.nth(index).boundingBox();
    if (!buttonBox) {
      continue;
    }

    const distance = Math.abs(buttonBox.y + buttonBox.height / 2 - (titleBox.y + titleBox.height / 2));
    if (distance < bestDistance) {
      bestDistance = distance;
      bestIndex = index;
    }
  }

  if (bestIndex === -1) {
    throw new Error(`Unable to resolve ${buttonName} button for "${taskTitle}"`);
  }

  await title.hover();
  await buttons.nth(bestIndex).click();
};

test.describe('Task Tracker My Tasks', () => {
  test('covers create, edit, complete, filter, and hide completed flows', async ({ page }) => {
    const state = await setupTaskTrackerApi(page);

    await page.goto('/task-tracker');

    await expect(page.getByRole('heading', { name: 'My Tasks' })).toBeVisible();
    await expect(page.getByText('Personal Parent Task')).toBeVisible();

    await page.getByRole('button', { name: 'Add Task' }).click();
    await page.getByPlaceholder('Task title').fill('Regression Personal Task');
    await page.getByRole('button', { name: 'Create Task' }).click();

    await expect.poll(() => state.createTaskPayloads.length).toBe(1);
    expect(state.createTaskPayloads[0]).toMatchObject({
      title: 'Regression Personal Task',
    });
    await expect(page.getByText('Regression Personal Task')).toBeVisible();

    await page.getByText('Regression Personal Task').click();
    await page.getByPlaceholder('Task title').fill('Regression Personal Task Updated');
    await page.getByRole('button', { name: 'Save Changes' }).click();

    await expect
      .poll(() => state.updateTaskPayloads.some((entry) => entry.payload.title === 'Regression Personal Task Updated'))
      .toBe(true);
    await expect(page.getByText('Regression Personal Task Updated')).toBeVisible();

    await page.getByPlaceholder('Filter Tasks... (/)').fill('Updated');
    await expect(page.getByText('Regression Personal Task Updated')).toBeVisible();
    await expect(page.getByText('Personal Parent Task')).not.toBeVisible();

    await page.getByPlaceholder('Filter Tasks... (/)').fill('');
    await expect(page.getByText('Personal Parent Task')).toBeVisible();

    await clickQuickStatusButton(page, 'Personal Parent Task', 'Mark Complete');

    await expect.poll(() => state.completeTaskIds).toContain(301);
    await expect(page.getByText('Personal Parent Task')).not.toBeVisible();

    await expect(hideCompletedToggle(page)).toBeChecked();
    await hideCompletedToggle(page).setChecked(false);
    await expect(hideCompletedToggle(page)).not.toBeChecked();
    await expect(page.getByText('Personal Parent Task')).toBeVisible();

    await clickQuickStatusButton(page, 'Personal Parent Task', 'Mark Incomplete');

    await expect.poll(() => state.uncompleteTaskIds).toContain(301);
    await expect(page.getByText('Personal Parent Task')).toBeVisible();
  });
});
