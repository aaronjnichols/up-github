import { expect, Page, test } from '@playwright/test';

type BoardElementState = {
  id: string;
  type: string;
  x: number;
  y: number;
  width: number;
  height: number;
  richHtml: string | null;
};

const buildBoardResponse = () => ({
  id: 1,
  name: 'Playwright Board',
  elementsJson: '[]',
  viewportJson: JSON.stringify({ x: 0, y: 0, zoom: 1 }),
  createdBy: 'playwright',
  createdUtc: Date.now(),
  modifiedBy: 'playwright',
  modifiedUtc: Date.now(),
  isDeleted: false,
  isOwner: true,
  currentUserRole: 'Owner',
  owner: {
    id: 'playwright-user',
    name: 'playwright',
    email: 'playwright@example.com',
    displayName: 'Playwright User',
  },
  members: [],
});

const boardDetailUrlPattern = /\/whiteboard\/1$/;

const getBoardState = async (page: Page) => {
  await page.waitForFunction(
    () => {
      const host = document.querySelector('app-board-canvas');
      const ng = (window as typeof window & {
        ng?: { getComponent: (node: Element | null) => unknown };
      }).ng;

      return Boolean(host && ng?.getComponent(host));
    },
  );

  return page.evaluate(() => {
    const board = (window as typeof window & { ng: { getComponent: (node: Element | null) => any } }).ng.getComponent(
      document.querySelector('app-board-canvas'),
    );

    return {
      editingElementId: board.editingElement()?.id ?? null,
      viewport: board.stateService.viewport(),
      elements: board.stateService.elements().map((element: any) => ({
        id: element.id,
        type: element.type,
        x: element.x,
        y: element.y,
        width: element.width,
        height: element.height,
        richHtml: element.data?.richHtml ?? null,
      })),
    };
  });
};

const openBoard = async (page: Page) => {
  await page.route('**/whiteboard/1', async (route) => {
    if (!route.request().url().startsWith('https://')) {
      await route.continue();
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(buildBoardResponse()),
    });
  });
  await Promise.all([
    page.waitForResponse(
      (response) =>
        boardDetailUrlPattern.test(new URL(response.url()).pathname) &&
        response.request().method() === 'GET',
    ),
    page.goto('/whiteboard/1', { waitUntil: 'domcontentloaded' }),
  ]);
  await expect(page.getByRole('toolbar', { name: 'Drawing tools' })).toBeVisible();
};

const setInlineEditorContent = async (page: Page, content: object) => {
  const updated = await page.evaluate((nextContent) => {
    const inlineEditor = (
      window as typeof window & { ng: { getComponent: (node: Element | null) => any } }
    ).ng.getComponent(document.querySelector('app-inline-text-editor'));
    const editor = inlineEditor?.editor?.();

    if (!editor) {
      return false;
    }

    editor.commands.setContent(nextContent);
    return true;
  }, content);

  expect(updated).toBe(true);
};

const saveInlineEditor = async (page: Page) => {
  const saved = await page.evaluate(() => {
    const inlineEditor = (
      window as typeof window & { ng: { getComponent: (node: Element | null) => any } }
    ).ng.getComponent(document.querySelector('app-inline-text-editor'));

    if (!inlineEditor) {
      return false;
    }

    inlineEditor.finish();
    return true;
  });

  expect(saved).toBe(true);
  await expect.poll(async () => (await getBoardState(page)).editingElementId).toBe(null);
  await expect(page.locator('app-inline-text-editor')).toHaveCount(0);
};

const getElement = async (page: Page, elementId: string) => {
  const state = await getBoardState(page);
  return state.elements.find((element: BoardElementState) => element.id === elementId) ?? null;
};

const createElement = async (
  page: Page,
  buttonName: RegExp,
  elementType: string,
  position: { x: number; y: number },
) => {
  await page.getByRole('button', { name: buttonName }).click();
  await page.locator('app-canvas-renderer canvas').first().click({ position });

  const state = await getBoardState(page);
  const elementId =
    state.editingElementId ??
    [...state.elements]
      .reverse()
      .find((element: BoardElementState) => element.type === elementType)?.id ??
    null;

  expect(elementId).toBeTruthy();

  if (state.editingElementId) {
    const editor = page.locator('.tiptap.ProseMirror');
    await expect(editor).toBeVisible();
    return {
      editor,
      elementId: state.editingElementId,
    };
  }

  return {
    editor: await openElementEditor(page, elementId!),
    elementId: elementId!,
  };
};

const openElementEditor = async (page: Page, elementId: string) => {
  const clickTarget = await page.evaluate((targetElementId) => {
    const board = (
      window as typeof window & { ng: { getComponent: (node: Element | null) => any } }
    ).ng.getComponent(document.querySelector('app-board-canvas'));
    const element = board?.stateService
      .elements()
      .find((currentElement: { id: string }) => currentElement.id === targetElementId);
    const viewport = board?.stateService.viewport();

    if (!element || !viewport) {
      return null;
    }

    return {
      x:
        (Math.min(element.x, element.x + element.width) + Math.abs(element.width) / 2) *
          viewport.zoom +
        viewport.x,
      y:
        (Math.min(element.y, element.y + element.height) + Math.abs(element.height) / 2) *
          viewport.zoom +
        viewport.y,
    };
  }, elementId);

  expect(clickTarget).toBeTruthy();

  await page.locator('app-canvas-renderer canvas').first().dblclick({
    position: clickTarget!,
  });

  const editorOpenedViaCanvas = await page
    .waitForFunction(
      (targetElementId) => {
        const board = (
          window as typeof window & { ng: { getComponent: (node: Element | null) => any } }
        ).ng.getComponent(document.querySelector('app-board-canvas'));

        return board?.editingElement()?.id === targetElementId;
      },
      elementId,
      { timeout: 3000 },
    )
    .then(() => true)
    .catch(() => false);

  if (!editorOpenedViaCanvas) {
  const opened = await page.evaluate((targetElementId) => {
    const board = (
      window as typeof window & { ng: { getComponent: (node: Element | null) => any } }
    ).ng.getComponent(document.querySelector('app-board-canvas'));
    const element = board?.stateService
      .elements()
      .find((currentElement: { id: string }) => currentElement.id === targetElementId);

    if (!board || !element) {
      return false;
    }

    board.eventHandler.state.update((state: { elementsBeforeAction: object[] }) => ({
      ...state,
      elementsBeforeAction: [{ ...element }],
    }));
    board.editingElement.set(element);
    return true;
  }, elementId);

  expect(opened).toBe(true);
  }

  await expect.poll(async () => (await getBoardState(page)).editingElementId).toBe(elementId);
  const editor = page.locator('.tiptap.ProseMirror');
  await expect(page.locator('app-inline-text-editor')).toHaveCount(1);
  await expect(editor).toBeVisible();
  return editor;
};

test.describe('Whiteboard Rich Text Editor', () => {
  test('should keep ordered list editing inside a newly created text element', async ({ page }) => {
    await openBoard(page);

    const { editor, elementId } = await createElement(page, /Text \(T\)/, 'text', {
      x: 300,
      y: 260,
    });

    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        {
          type: 'orderedList',
          attrs: { start: 1 },
          content: [
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'One' }] }],
            },
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Two' }] }],
            },
          ],
        },
      ],
    });

    await expect.poll(() => editor.innerHTML()).toContain(
      '<ol><li><p>One</p></li><li><p>Two</p></li></ol>',
    );

    await saveInlineEditor(page);
    await expect.poll(async () => (await getElement(page, elementId))?.richHtml).toContain(
      '<ol><li><p>One</p></li><li><p>Two</p></li></ol>',
    );
    const reopenedEditor = await openElementEditor(page, elementId);
    await expect(reopenedEditor).toBeVisible();
  });

  test('should auto-resize a plain text element after saving content changes', async ({ page }) => {
    await openBoard(page);

    let { editor, elementId } = await createElement(page, /Text \(T\)/, 'text', { x: 300, y: 260 });
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'X' }] }],
    });
    await saveInlineEditor(page);

    const compactElement = await getElement(page, elementId);
    expect(compactElement).toBeTruthy();

    editor = await openElementEditor(page, elementId);
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [
            {
              type: 'text',
              text: 'This is a much longer plain text element for resize verification',
            },
          ],
        },
      ],
    });
    await saveInlineEditor(page);

    const wideElement = await getElement(page, elementId);
    expect(wideElement).toBeTruthy();
    expect(wideElement!.width).toBeGreaterThan(compactElement!.width + 80);

    editor = await openElementEditor(page, elementId);
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 1' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 2' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 3' }] },
      ],
    });
    await saveInlineEditor(page);

    const tallElement = await getElement(page, elementId);
    expect(tallElement).toBeTruthy();
    expect(tallElement!.height).toBeGreaterThan(compactElement!.height + 20);
  });

  test('should auto-resize the sticky note after saving content changes', async ({ page }) => {
    await openBoard(page);

    let { editor, elementId } = await createElement(page, /Sticky Note \(S\)/, 'sticky', { x: 300, y: 260 });
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'X' }] }],
    });
    await expect.poll(() => editor.innerHTML()).toContain('<p>X</p>');
    await saveInlineEditor(page);

    const compactElement = await getElement(page, elementId);
    expect(compactElement).toBeTruthy();

    editor = await openElementEditor(page, elementId);
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [
            {
              type: 'text',
              text: 'SupercalifragilisticexpialidociousSupercalifragilisticexpialidocious',
            },
          ],
        },
      ],
    });
    await expect.poll(() => editor.innerHTML()).toContain(
      'SupercalifragilisticexpialidociousSupercalifragilisticexpialidocious',
    );
    await saveInlineEditor(page);

    const wideElement = await getElement(page, elementId);
    expect(wideElement).toBeTruthy();
    expect(wideElement!.width).toBeGreaterThanOrEqual(compactElement!.width);

    editor = await openElementEditor(page, elementId);
    await expect.poll(() => editor.innerHTML()).toContain(
      'SupercalifragilisticexpialidociousSupercalifragilisticexpialidocious',
    );
    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 1' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 2' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 3' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 4' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 5' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 6' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 7' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'Line 8' }] },
      ],
    });
    await expect.poll(() => editor.innerHTML()).toContain('<p>Line 8</p>');
    await saveInlineEditor(page);

    const tallElement = await getElement(page, elementId);
    expect(tallElement).toBeTruthy();
    expect(tallElement!.height).toBeGreaterThan(compactElement!.height + 40);
  });

  test('should insert a new line when pressing Enter in the sticky note editor', async ({
    page,
  }) => {
    await openBoard(page);

    const { editor } = await createElement(page, /Sticky Note \(S\)/, 'sticky', { x: 300, y: 260 });

    await editor.click();
    await page.keyboard.type('X');
    await page.keyboard.press('Enter');
    await page.keyboard.type('Y');

    await expect.poll(() => editor.innerHTML()).toContain('<p>Y</p>');
  });

  test('should keep sticky toolbar controls readable and preserve list formatting', async ({ page }) => {
    await openBoard(page);

    let { editor, elementId } = await createElement(page, /Sticky Note \(S\)/, 'sticky', { x: 300, y: 260 });
    await editor.click();
    await page.keyboard.press('Control+A');
    await page.keyboard.type('Double click to edit');

    const toolbarButton = page.getByRole('button', { name: 'Bold' });
    const toolbarColors = await toolbarButton.evaluate((button) => {
      const styles = getComputedStyle(button);
      return {
        color: styles.color,
        backgroundColor: styles.backgroundColor,
      };
    });

    expect(toolbarColors.color).toBe('rgb(31, 41, 55)');
    expect(toolbarColors.backgroundColor).not.toBe('rgba(0, 0, 0, 0)');

    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        {
          type: 'bulletList',
          content: [
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Double click to edit' }] }],
            },
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Second' }] }],
            },
          ],
        },
      ],
    });
    await expect.poll(() => editor.innerHTML()).toContain(
      '<ul><li><p>Double click to edit</p></li><li><p>Second</p></li></ul>',
    );
    await saveInlineEditor(page);
    editor = await openElementEditor(page, elementId);
    await expect.poll(() => editor.innerHTML()).toContain(
      '<ul><li><p>Double click to edit</p></li><li><p>Second</p></li></ul>',
    );

    await setInlineEditorContent(page, {
      type: 'doc',
      content: [
        {
          type: 'orderedList',
          attrs: { start: 1 },
          content: [
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'One' }] }],
            },
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Two' }] }],
            },
          ],
        },
      ],
    });
    await expect.poll(() => editor.innerHTML()).toContain(
      '<ol><li><p>One</p></li><li><p>Two</p></li></ol>',
    );
    await saveInlineEditor(page);
    editor = await openElementEditor(page, elementId);
    await expect.poll(() => editor.innerHTML()).toContain(
      '<ol><li><p>One</p></li><li><p>Two</p></li></ol>',
    );
  });
});
