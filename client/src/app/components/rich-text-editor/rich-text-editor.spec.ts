import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, Validators } from '@angular/forms';
import { By } from '@angular/platform-browser';
import { Editor, type JSONContent } from '@tiptap/core';
import { ElementIdService } from 'app/services/element-id-service';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RichTextEditor } from './rich-text-editor';

type RichTextEditorTestAccess = RichTextEditor & {
  editor: () => Editor | null;
  isTouched: () => boolean;
  showLinkPopover: () => boolean;
  linkUrl: () => string;
  linkPopoverPosition: () => { top: number; left: number };
  handleTouch(): void;
  focusEditor(): void;
  onKeyDownEnter(event: KeyboardEvent): void;
  onKeyDownSpace(event: KeyboardEvent): void;
  handleListEnter(editorInstance: Editor, event: KeyboardEvent): boolean;
  handleListTabNavigation(editorInstance: Editor, event: KeyboardEvent): boolean;
  getErrorMessage(): string;
  openLinkPopover(): void;
  onLinkApplied(url: string): void;
  onLinkRemoved(): void;
};

class MockFileReader {
  public onload: ((event: ProgressEvent<FileReader>) => void) | null = null;

  readAsDataURL(): void {
    this.onload?.({
      target: { result: 'data:image/png;base64,mock-image' },
    } as ProgressEvent<FileReader>);
  }
}

describe('RichTextEditor', () => {
  let component: RichTextEditor;
  let access: RichTextEditorTestAccess;
  let fixture: ComponentFixture<RichTextEditor>;
  let originalFileReader: typeof FileReader;

  const waitForEditor = async () => {
    await new Promise((resolve) => setTimeout(resolve, 150));
    fixture.detectChanges();
  };

  const getToolbarButton = (label: string): HTMLButtonElement => {
    const button = fixture.debugElement.query(By.css(`button[aria-label="${label}"]`))
      ?.nativeElement as HTMLButtonElement | undefined;

    expect(button, `Expected toolbar button "${label}" to exist`).toBeTruthy();
    return button!;
  };

  const clickToolbarButton = async (label: string) => {
    getToolbarButton(label).click();
    fixture.detectChanges();
    await waitForEditor();
  };

  const selectAllEditorContent = () => {
    access.editor()!.commands.selectAll();
    fixture.detectChanges();
  };

  const setTextContent = async (text: string) => {
    access.editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text }] }],
    });
    await waitForEditor();
    selectAllEditorContent();
  };

  const getPickerButtonByText = (selector: string, text: string): HTMLButtonElement => {
    const buttons = Array.from(
      fixture.nativeElement.querySelectorAll(`${selector} button`),
    ) as HTMLButtonElement[];
    const button = buttons.find((candidate) => candidate.textContent?.trim() === text);

    expect(button, `Expected ${selector} button "${text}" to exist`).toBeTruthy();
    return button!;
  };

  beforeEach(async () => {
    originalFileReader = globalThis.FileReader;

    await TestBed.configureTestingModule({
      imports: [RichTextEditor],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: ElementIdService,
          useValue: { generateId: () => 'test-id' },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RichTextEditor);
    component = fixture.componentInstance;
    access = component as RichTextEditorTestAccess;
    fixture.componentRef.setInput('label', 'Test Editor');
    fixture.detectChanges();
    await waitForEditor();
  });

  afterEach(() => {
    globalThis.FileReader = originalFileReader;
    fixture.destroy();
    document.body.innerHTML = '';
  });

  it('creates the editor and emits readiness metadata', async () => {
    const readySpy = vi.fn();
    const idSpy = vi.fn();

    fixture.destroy();
    fixture = TestBed.createComponent(RichTextEditor);
    component = fixture.componentInstance;
    access = component as RichTextEditorTestAccess;
    component.editorReady.subscribe(readySpy);
    component.generatedId.subscribe(idSpy);
    fixture.componentRef.setInput('label', 'Test Editor');
    fixture.detectChanges();
    await waitForEditor();

    expect(component).toBeTruthy();
    expect(access.editor()).toBeInstanceOf(Editor);
    expect(readySpy).toHaveBeenCalledWith(access.editor());
    expect(idSpy).toHaveBeenCalledWith('test-id');
    expect(fixture.nativeElement.querySelector('label')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('textarea').name).toBe('test-id');
  });

  it('syncs the value input into the editor and exposes html output', async () => {
    const content: JSONContent = {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Bound content' }] }],
    };

    fixture.componentRef.setInput('value', content);
    fixture.detectChanges();
    await waitForEditor();

    expect(access.editor()?.getText()).toBe('Bound content');
    expect(component.getHTML()).toContain('Bound content');
  });

  it('applies bound value changes even while the editor is focused', async () => {
    access.editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Original' }] }],
    });
    vi.spyOn(access.editor()!, 'isFocused', 'get').mockReturnValue(true);
    await waitForEditor();

    fixture.componentRef.setInput('value', {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Updated while focused' }] }],
    });
    fixture.detectChanges();
    await waitForEditor();

    expect(access.editor()?.getText()).toBe('Updated while focused');
  });

  it('writes values through the control value accessor api', () => {
    component.writeValue({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Written value' }] }],
    });

    expect(access.editor()?.getText()).toBe('Written value');

    component.writeValue(null);

    expect(access.editor()?.getText()).toBe('');
  });

  it('emits content updates through output and registered change callback', async () => {
    const emitSpy = vi.spyOn(component.valueChange, 'emit');
    const changeSpy = vi.fn();

    component.registerOnChange(changeSpy);
    access.editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Hello World' }] }],
    });
    await waitForEditor();

    expect(emitSpy).toHaveBeenCalled();
    expect(changeSpy).toHaveBeenCalled();
    expect(access.editor()?.getText()).toBe('Hello World');
  });

  it('tracks touch state and validation errors for required controls', () => {
    const control = new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    });

    fixture.componentRef.setInput('control', control);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('This field is required');

    const touchedSpy = vi.fn();
    component.registerOnTouched(touchedSpy);
    access.handleTouch();
    fixture.detectChanges();

    expect(access.isTouched()).toBe(true);
    expect(touchedSpy).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('This field is required');
    expect(fixture.nativeElement.textContent).toContain('*');
  });

  it('returns a generic error message for non-required validation errors', () => {
    const control = new FormControl('', {
      nonNullable: true,
      validators: [() => ({ custom: true })],
    });

    fixture.componentRef.setInput('control', control);
    fixture.detectChanges();
    access.handleTouch();

    expect(access.getErrorMessage()).toBe('Invalid field');
  });

  it('prevents editing in readonly mode and can optionally keep the toolbar visible', async () => {
    fixture.componentRef.setInput('readOnly', true);
    fixture.detectChanges();
    await waitForEditor();

    expect(access.editor()!.isEditable).toBe(false);
    expect(fixture.debugElement.query(By.css('[role="toolbar"]'))).toBeNull();

    fixture.componentRef.setInput('showToolbarInReadonly', true);
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.css('[role="toolbar"]'))).toBeTruthy();
  });

  it('renders the full default toolbar surface', () => {
    const buttonLabels = [
      'Undo',
      'Redo',
      'Bold',
      'Italic',
      'Underline',
      'Heading 1',
      'Heading 2',
      'Heading 3',
      'Bullet List',
      'Ordered List',
      'Blockquote',
      'Code',
      'Horizontal Rule',
      'Align left',
      'Align center',
      'Align right',
      'Align justify',
      'Text Color',
      'Font Size',
      'Text Opacity',
      'Link',
    ];

    buttonLabels.forEach((label) => {
      expect(fixture.debugElement.query(By.css(`button[aria-label="${label}"]`))).toBeTruthy();
    });
  });

  it('disables the editor and applies host styling flags', () => {
    component.setDisabledState(true);
    fixture.componentRef.setInput('noPadding', true);
    fixture.componentRef.setInput('disableContrastHighlight', true);
    fixture.detectChanges();

    expect(access.editor()!.isEditable).toBe(false);
    expect(fixture.nativeElement.classList.contains('no-padding')).toBe(true);
    expect(fixture.nativeElement.classList.contains('disable-contrast-highlight')).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Words:');
  });

  it('shows footer counts and hides them when configured off', async () => {
    access.editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Hello world' }] }],
    });
    await waitForEditor();

    expect(fixture.nativeElement.textContent).toContain('Words: 2');
    expect(fixture.nativeElement.textContent).toContain('Characters: 11');

    fixture.componentRef.setInput('showFooter', false);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Words: 2');
    expect(fixture.nativeElement.textContent).not.toContain('Characters: 11');
  });

  it('toggles inline formatting commands from the toolbar', async () => {
    const toolbarFormats = [
      { label: 'Bold', activeHtml: '<strong>Format me</strong>' },
      { label: 'Italic', activeHtml: '<em>Format me</em>' },
      { label: 'Underline', activeHtml: '<u>Format me</u>' },
      { label: 'Code', activeHtml: '<code>Format me</code>' },
    ];

    for (const format of toolbarFormats) {
      await setTextContent('Format me');

      await clickToolbarButton(format.label);

      expect(component.getHTML()).toContain(format.activeHtml);
      expect(getToolbarButton(format.label).getAttribute('aria-pressed')).toBe('true');

      await clickToolbarButton(format.label);

      expect(component.getHTML()).not.toContain(format.activeHtml);
      expect(getToolbarButton(format.label).getAttribute('aria-pressed')).toBe('false');
    }
  });

  it('applies heading buttons from the toolbar', async () => {
    const headingLevels = [
      { label: 'Heading 1', tag: '<h1>Heading content</h1>' },
      { label: 'Heading 2', tag: '<h2>Heading content</h2>' },
      { label: 'Heading 3', tag: '<h3>Heading content</h3>' },
    ];

    for (const heading of headingLevels) {
      await setTextContent('Heading content');

      await clickToolbarButton(heading.label);

      expect(component.getHTML()).toContain(heading.tag);
    }
  });

  it('applies list, blockquote, and horizontal rule commands from the toolbar', async () => {
    await setTextContent('List item');
    await clickToolbarButton('Bullet List');
    expect(component.getHTML()).toContain('<ul>');
    expect(component.getHTML()).toContain('<li><p>List item</p></li>');

    await setTextContent('Numbered item');
    await clickToolbarButton('Ordered List');
    expect(component.getHTML()).toContain('<ol>');
    expect(component.getHTML()).toContain('<li><p>Numbered item</p></li>');

    await setTextContent('Quoted text');
    await clickToolbarButton('Blockquote');
    expect(component.getHTML()).toContain('<blockquote>');
    expect(component.getHTML()).toContain('<p>Quoted text</p>');

    await setTextContent('Rule before');
    access.editor()!.commands.focus('end');
    await clickToolbarButton('Horizontal Rule');
    expect(component.getHTML()).toContain('<hr>');
  });

  it('applies text alignment buttons from the toolbar', async () => {
    const alignments = [
      { label: 'Align left', style: 'text-align: left' },
      { label: 'Align center', style: 'text-align: center' },
      { label: 'Align right', style: 'text-align: right' },
      { label: 'Align justify', style: 'text-align: justify' },
    ];

    for (const alignment of alignments) {
      await setTextContent('Aligned content');

      await clickToolbarButton(alignment.label);

      expect(component.getHTML()).toContain(alignment.style);
      expect(getToolbarButton(alignment.label).getAttribute('aria-pressed')).toBe('true');
    }
  });

  it('supports undo and redo from the toolbar', async () => {
    await setTextContent('History');
    await clickToolbarButton('Bold');

    expect(component.getHTML()).toContain('<strong>History</strong>');
    expect(getToolbarButton('Undo').disabled).toBe(false);

    await clickToolbarButton('Undo');

    expect(component.getHTML()).not.toContain('<strong>History</strong>');
    expect(getToolbarButton('Redo').disabled).toBe(false);

    await clickToolbarButton('Redo');

    expect(component.getHTML()).toContain('<strong>History</strong>');
  });

  it('applies text color, font size, and text opacity from the toolbar pickers', async () => {
    await setTextContent('Styled text');

    getToolbarButton('Text Color').click();
    fixture.detectChanges();
    getToolbarButton('Atwell Red').click();
    await waitForEditor();
    expect(component.getHTML()).toContain('color: var(--color-atwell-red)');

    getToolbarButton('Font Size').click();
    fixture.detectChanges();
    getPickerButtonByText('app-font-size-picker', '24px').click();
    await waitForEditor();
    expect(component.getHTML()).toContain('font-size: 24px');

    getToolbarButton('Text Opacity').click();
    fixture.detectChanges();
    getPickerButtonByText('app-opacity-picker', '50%').click();
    await waitForEditor();
    expect(component.getHTML()).toContain('opacity: 0.5');
  });

  it('focuses the editor only when interaction is allowed', () => {
    const focusSpy = vi.fn(() => true);
    const mockEditor = {
      commands: { focus: focusSpy },
      destroy: vi.fn(),
      setEditable: vi.fn(),
    } as unknown as Editor;

    const editorSpy = vi.spyOn(access, 'editor').mockReturnValue(mockEditor);

    access.focusEditor();
    expect(focusSpy).toHaveBeenCalledTimes(1);

    component.setDisabledState(true);
    access.focusEditor();
    expect(focusSpy).toHaveBeenCalledTimes(1);

    component.setDisabledState(false);
    fixture.componentRef.setInput('readOnly', true);
    fixture.detectChanges();
    access.focusEditor();

    expect(focusSpy).toHaveBeenCalledTimes(1);
    editorSpy.mockRestore();
  });

  it('handles keyboard activation from the container only', () => {
    const focusSpy = vi.spyOn(access, 'focusEditor');
    const container = fixture.debugElement.query(By.css('[role="textbox"]')).nativeElement;
    const otherTarget = document.createElement('div');

    access.onKeyDownEnter({
      preventDefault: vi.fn(),
      currentTarget: container,
      target: container,
    } as unknown as KeyboardEvent);
    access.onKeyDownSpace({
      preventDefault: vi.fn(),
      currentTarget: container,
      target: container,
    } as unknown as KeyboardEvent);
    access.onKeyDownEnter({
      preventDefault: vi.fn(),
      currentTarget: container,
      target: otherTarget,
    } as unknown as KeyboardEvent);

    expect(focusSpy).toHaveBeenCalledTimes(2);
  });

  it('uses list indent and outdent commands for tab inside list items', async () => {
    await waitForEditor();

    const sinkListItem = vi.fn(() => true);
    const liftListItem = vi.fn(() => true);
    const editor = {
      isActive: vi.fn(() => true),
      commands: {
        sinkListItem,
        liftListItem,
      },
    } as unknown as Editor;

    const tabEvent = {
      key: 'Tab',
      shiftKey: false,
      preventDefault: vi.fn(),
    } as unknown as KeyboardEvent;
    const shiftTabEvent = {
      key: 'Tab',
      shiftKey: true,
      preventDefault: vi.fn(),
    } as unknown as KeyboardEvent;

    const handledTab = access.handleListTabNavigation(editor, tabEvent);
    const handledShiftTab = access.handleListTabNavigation(editor, shiftTabEvent);

    expect(handledTab).toBe(true);
    expect(handledShiftTab).toBe(true);
    expect(tabEvent.preventDefault).toHaveBeenCalledTimes(1);
    expect(shiftTabEvent.preventDefault).toHaveBeenCalledTimes(1);
    expect(sinkListItem).toHaveBeenCalledWith('listItem');
    expect(liftListItem).toHaveBeenCalledWith('listItem');
  });

  it('does not swallow Tab when list indentation cannot run', async () => {
    await waitForEditor();

    const editor = {
      isActive: vi.fn(() => true),
      commands: {
        sinkListItem: vi.fn(() => false),
        liftListItem: vi.fn(() => false),
      },
    } as unknown as Editor;
    const tabEvent = {
      key: 'Tab',
      shiftKey: false,
      preventDefault: vi.fn(),
    } as unknown as KeyboardEvent;

    const handled = access.handleListTabNavigation(editor, tabEvent);

    expect(handled).toBe(false);
    expect(tabEvent.preventDefault).not.toHaveBeenCalled();
  });

  it('uses splitListItem for enter inside list items', async () => {
    await waitForEditor();

    const splitListItem = vi.fn(() => true);
    const setTextSelection = vi.fn();
    const editor = {
      isActive: vi.fn(() => true),
      state: {
        selection: {
          anchor: 6,
          head: 6,
          to: 6,
          from: 6,
        },
        doc: {
          content: {
            size: 12,
          },
          resolve: vi.fn((pos: number) => ({
            parent: {
              isTextblock: pos === 10,
            },
            depth: pos === 10 ? 3 : 0,
            node: vi.fn((depth: number) => ({
              type: {
                name: pos === 10 && depth === 2 ? 'listItem' : depth === 3 ? 'paragraph' : 'doc',
              },
            })),
          })),
        },
      },
      commands: {
        splitListItem,
        setTextSelection,
      },
      view: {
        focus: vi.fn(),
      },
    } as unknown as Editor;

    const enterEvent = {
      key: 'Enter',
      shiftKey: false,
      altKey: false,
      ctrlKey: false,
      metaKey: false,
      preventDefault: vi.fn(),
    } as unknown as KeyboardEvent;

    const handled = access.handleListEnter(editor, enterEvent);

    expect(handled).toBe(true);
    expect(enterEvent.preventDefault).toHaveBeenCalledTimes(1);
    expect(splitListItem).toHaveBeenCalledWith('listItem');
  });

  it('opens the link popover using the current link state and selected position', async () => {
    access.editor()!.commands.setContent('Link me');
    access.editor()!.commands.selectAll();
    access.editor()!.chain().focus().setLink({ href: 'https://atwell.com' }).run();
    await waitForEditor();

    const coordsSpy = vi
      .spyOn(access.editor()!.view, 'coordsAtPos')
      .mockReturnValue({ bottom: 42, left: 30 } as DOMRect);
    const rectSpy = vi.spyOn(
      fixture.debugElement.query(By.css('[role="textbox"]')).nativeElement,
      'getBoundingClientRect',
    );

    rectSpy.mockReturnValue({
      top: 10,
      left: 5,
      width: 400,
    } as DOMRect);

    access.openLinkPopover();
    fixture.detectChanges();

    expect(coordsSpy).toHaveBeenCalled();
    expect(access.showLinkPopover()).toBe(true);
    expect(access.linkUrl()).toBe('https://atwell.com');
    expect(access.linkPopoverPosition()).toEqual({ top: 40, left: 25 });
  });

  it('opens and applies links through the toolbar button and popover ui', async () => {
    await setTextContent('Linked text');

    getToolbarButton('Link').click();
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('app-link-popover input') as HTMLInputElement;
    expect(input).toBeTruthy();

    input.value = 'atwell.com';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await waitForEditor();

    expect(component.getHTML()).toContain('href="https://atwell.com"');
    expect(component.getHTML()).toContain('>Linked text<');
    expect(access.showLinkPopover()).toBe(false);
  });

  it('applies links to selections and inserts linked text for collapsed selections', async () => {
    access.editor()!.commands.setContent('Atwell');
    access.editor()!.commands.selectAll();
    access.onLinkApplied('atwell.com');
    await waitForEditor();

    expect(component.getHTML()).toContain('href="https://atwell.com"');
    expect(access.showLinkPopover()).toBe(false);

    access.editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [] }],
    });
    access.editor()!.commands.focus('end');
    access.onLinkApplied('support@atwell.com');
    await waitForEditor();

    expect(component.getHTML()).toContain('href="https://support@atwell.com"');
    expect(component.getHTML()).toContain('support@atwell.com');
  });

  it('removes links when the submitted url is empty or placeholder only', async () => {
    access.editor()!.commands.setContent('Atwell');
    access.editor()!.commands.selectAll();
    access.editor()!.chain().focus().setLink({ href: 'https://atwell.com' }).run();
    await waitForEditor();

    access.onLinkApplied('https://');
    await waitForEditor();

    expect(component.getHTML()).not.toContain('href=');

    access.editor()!.commands.selectAll();
    access.editor()!.chain().focus().setLink({ href: 'https://atwell.com' }).run();
    await waitForEditor();

    access.onLinkRemoved();
    await waitForEditor();

    expect(component.getHTML()).not.toContain('href=');
    expect(access.showLinkPopover()).toBe(false);
  });

  it('handles pasted images as base64 content', async () => {
    globalThis.FileReader = MockFileReader as unknown as typeof FileReader;

    const preventDefault = vi.fn();
    const handled = access.editor()!.view.props.handlePaste?.(
      access.editor()!.view,
      {
        clipboardData: {
          items: [
            {
              type: 'image/png',
              getAsFile: () => new File(['a'], 'image.png', { type: 'image/png' }),
            },
          ],
        },
        preventDefault,
      } as unknown as ClipboardEvent,
      {} as never,
    );
    await waitForEditor();

    expect(handled).toBe(true);
    expect(preventDefault).toHaveBeenCalled();
    expect(component.getHTML()).toContain('img');
    expect(component.getHTML()).toContain('data:image/png;base64,mock-image');
  });

  it('ignores pasted content when no images are present', () => {
    const preventDefault = vi.fn();
    const handled = access.editor()!.view.props.handlePaste?.(
      access.editor()!.view,
      {
        clipboardData: {
          items: [{ type: 'text/plain', getAsFile: () => null }],
        },
        preventDefault,
      } as unknown as ClipboardEvent,
      {} as never,
    );

    expect(handled).toBe(false);
    expect(preventDefault).not.toHaveBeenCalled();
  });

  it('handles dropped images as base64 content', async () => {
    globalThis.FileReader = MockFileReader as unknown as typeof FileReader;
    access.editor()!.commands.setContent('x');

    vi.spyOn(access.editor()!.view, 'posAtCoords').mockReturnValue({
      pos: access.editor()!.state.selection.from,
      inside: 0,
    });

    const handled = access.editor()!.view.props.handleDrop?.(
      access.editor()!.view,
      {
        clientX: 10,
        clientY: 12,
        dataTransfer: {
          files: [new File(['a'], 'image.png', { type: 'image/png' })],
        },
      } as unknown as DragEvent,
      {} as never,
      false,
    );
    await waitForEditor();

    expect(handled).toBe(true);
    expect(component.getHTML()).toContain('img');
    expect(component.getHTML()).toContain('data:image/png;base64,mock-image');
  });

  it('destroys the editor instance on component teardown', () => {
    const destroySpy = vi.spyOn(access.editor()!, 'destroy');

    component.ngOnDestroy();

    expect(destroySpy).toHaveBeenCalled();
    expect(access.editor()).toBeNull();
  });
});
