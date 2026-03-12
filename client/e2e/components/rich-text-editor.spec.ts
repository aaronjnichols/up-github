import { expect, Locator, Page, test } from '@playwright/test';

const getRichTextCard = (page: Page) =>
  page.locator('app-card').filter({ has: page.locator('.card-title:text-is("Rich Text Editor Component")') });

const getReadOnlyCard = (page: Page) =>
  page.locator('app-card').filter({ hasText: 'Editor with read-only mode enabled' });

const getEditableEditor = (page: Page) =>
  getRichTextCard(page).locator('[contenteditable="true"]').first();

const getReadOnlyEditor = (page: Page) =>
  getReadOnlyCard(page).locator('[contenteditable="false"]').first();

const getToolbar = (page: Page) => getRichTextCard(page).getByRole('toolbar');

const clearAndType = async (editor: Locator, text: string) => {
  await editor.click();
  await editor.press('ControlOrMeta+A');
  await editor.press('Backspace');
  await editor.type(text);
};

test.describe('Rich Text Editor Component', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/demo');
    await page.waitForLoadState('load');
  });

  test('should sync typed content into the JSON output and read-only preview', async ({ page }) => {
    const richTextCard = getRichTextCard(page);
    const editableEditor = getEditableEditor(page);
    const readOnlyEditor = getReadOnlyEditor(page);

    await expect(editableEditor).toBeVisible();
    await expect(getToolbar(page)).toBeVisible();

    await clearAndType(editableEditor, 'Playwright rich text content');

    await richTextCard.getByText('JSON Output').click();

    await expect(richTextCard.locator('details').first().locator('pre code')).toContainText(
      'Playwright rich text content',
    );
    await expect(readOnlyEditor).toContainText('Playwright rich text content');
  });

  test('should apply formatting from the toolbar and mirror it in the read-only editor', async ({ page }) => {
    const editableEditor = getEditableEditor(page);
    const readOnlyEditor = getReadOnlyEditor(page);
    const toolbar = getToolbar(page);

    await clearAndType(editableEditor, 'First item');
    await editableEditor.press('ControlOrMeta+A');
    await toolbar.getByRole('button', { name: 'Bold' }).click();

    await expect.poll(() => editableEditor.innerHTML()).toContain(
      '<p><strong>First item</strong></p>',
    );
    await expect.poll(() => readOnlyEditor.innerHTML()).toContain(
      '<p><strong>First item</strong></p>',
    );

    await clearAndType(editableEditor, 'First item');
    await page.keyboard.press('Enter');
    await page.keyboard.type('Second item');
    await editableEditor.press('ControlOrMeta+A');
    await toolbar.getByRole('button', { name: 'Bullet List' }).click();

    await expect.poll(() => editableEditor.innerHTML()).toContain(
      '<ul><li><p>First item</p></li><li><p>Second item</p></li></ul>',
    );
    await expect.poll(() => readOnlyEditor.innerHTML()).toContain(
      '<ul><li><p>First item</p></li><li><p>Second item</p></li></ul>',
    );
  });

  test('should insert links through the popover and keep the read-only editor non-editable', async ({
    page,
  }) => {
    const richTextCard = getRichTextCard(page);
    const editableEditor = getEditableEditor(page);
    const readOnlyCard = getReadOnlyCard(page);
    const readOnlyEditor = getReadOnlyEditor(page);
    const toolbar = getToolbar(page);

    await clearAndType(editableEditor, 'Atwell');
    await editableEditor.press('ControlOrMeta+A');
    await toolbar.getByRole('button', { name: 'Link' }).click();

    const urlInput = page.locator('input[type="url"]:visible');
    await expect(urlInput).toBeVisible();

    await urlInput.fill('atwell.com');
    await urlInput.press('Enter');

    await expect(urlInput).toBeHidden();
    await expect.poll(() => editableEditor.innerHTML()).toContain('href="https://atwell.com"');
    await expect(readOnlyEditor.locator('a[href="https://atwell.com"]')).toHaveText('Atwell');
    await expect(readOnlyCard.getByRole('toolbar')).toHaveCount(0);
    await expect(readOnlyEditor).toHaveAttribute('contenteditable', 'false');
  });
});
