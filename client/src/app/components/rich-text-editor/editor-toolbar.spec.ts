import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Editor, JSONContent } from '@tiptap/core';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { Icon } from '../icon/icon';
import { EditorToolbar } from './editor-toolbar';
import { ToolbarButton } from './toolbar-button';

type EditorToolbarTestAccess = EditorToolbar & {
  hasDividerBefore(currentGroup: string[]): boolean;
  getAlignIcon(alignment: string): string;
  toggleBulletList(): void;
  toggleOrderedList(): void;
};

type MockEditor = Editor & {
  commands: Editor['commands'] & {
    setContent: ReturnType<typeof vi.fn>;
    setTextSelection: ReturnType<typeof vi.fn>;
  };
  view: Editor['view'] & {
    focus: ReturnType<typeof vi.fn>;
  };
};

const createListEditor = (
  listType: 'bulletList' | 'orderedList',
  content: JSONContent[] = [{ type: listType, content: [{ type: 'listItem', content: [] }] }],
): MockEditor => {
  const run = vi.fn();
  const toggleList = vi.fn().mockReturnValue({ run });
  const focus = vi
    .fn()
    .mockReturnValue(
      listType === 'bulletList'
        ? { toggleBulletList: toggleList }
        : { toggleOrderedList: toggleList },
    );
  const chain = vi.fn().mockReturnValue({ focus });

  return {
    can: vi.fn().mockReturnValue({
      redo: vi.fn(() => false),
      undo: vi.fn(() => false),
    }),
    chain,
    commands: {
      setContent: vi.fn(),
      setTextSelection: vi.fn(),
    },
    getAttributes: vi.fn().mockReturnValue({ color: '', fontSize: '', opacity: '' }),
    getJSON: vi.fn().mockReturnValue({
      type: 'doc',
      content,
    }),
    isActive: vi.fn(() => false),
    state: {
      selection: {
        anchor: 5,
        head: 5,
        to: 5,
      },
      doc: {
        content: {
          size: 10,
        },
        resolve: vi.fn(() => ({
          depth: 2,
          node: vi.fn((depth: number) => ({
            type: {
              name: depth === 1 ? 'listItem' : depth === 2 ? 'paragraph' : 'doc',
            },
          })),
          end: vi.fn(() => 8),
        })),
      },
    },
    view: {
      focus: vi.fn(),
    },
  } as unknown as MockEditor;
};

describe('EditorToolbar', () => {
  let component: EditorToolbar;
  let access: EditorToolbarTestAccess;
  let fixture: ComponentFixture<EditorToolbar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditorToolbar, ToolbarButton, Icon],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(EditorToolbar);
    component = fixture.componentInstance;
    access = component as EditorToolbarTestAccess;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('creates the toolbar', () => {
    expect(component).toBeTruthy();
  });

  it('renders the configured button groups and emits link requests', () => {
    fixture.componentRef.setInput('config', {
      bold: true,
      italic: false,
      heading: true,
      headingLevels: [1, 2],
      link: true,
    });
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.css('button[aria-label="Bold"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('button[aria-label="Italic"]'))).toBeNull();
    expect(fixture.debugElement.queryAll(By.css('button[aria-label^="Heading"]')).length).toBe(2);

    const emitSpy = vi.spyOn(component.linkRequested, 'emit');
    fixture.debugElement.query(By.css('button[aria-label="Link"]')).nativeElement.click();

    expect(emitSpy).toHaveBeenCalled();
  });

  it('computes divider visibility based on earlier enabled groups', () => {
    fixture.componentRef.setInput('config', {
      undo: false,
      redo: false,
      bold: true,
      italic: false,
      underline: false,
      heading: true,
      bulletList: false,
      orderedList: false,
      blockquote: false,
      code: false,
      horizontalRule: false,
      textAlign: false,
      textColor: false,
      fontSize: false,
      textOpacity: false,
      link: false,
    });
    fixture.detectChanges();

    expect(access.hasDividerBefore(['bold', 'italic', 'underline'])).toBe(false);
    expect(access.hasDividerBefore(['heading'])).toBe(true);
    expect(access.hasDividerBefore(['bulletList', 'orderedList'])).toBe(false);
  });

  it('maps alignment names to the expected icons', () => {
    expect(access.getAlignIcon('left')).toBe('format_align_left');
    expect(access.getAlignIcon('center')).toBe('format_align_center');
    expect(access.getAlignIcon('right')).toBe('format_align_right');
    expect(access.getAlignIcon('justify')).toBe('format_align_justify');
    expect(access.getAlignIcon('unexpected')).toBe('format_align_left');
  });

  it('cleans up empty paragraphs and restores the caret after toggling bullet lists', () => {
    const editor = createListEditor('bulletList', [
      { type: 'paragraph', content: [] },
      { type: 'bulletList', content: [{ type: 'listItem', content: [] }] },
      { type: 'paragraph', content: [] },
    ]);
    const rafSpy = vi.spyOn(window, 'requestAnimationFrame').mockImplementation((callback) => {
      callback(0);
      return 1;
    });

    fixture.componentRef.setInput('editor', editor);
    fixture.detectChanges();

    access.toggleBulletList();

    expect(editor.chain).toHaveBeenCalled();
    expect(editor.commands.setContent).toHaveBeenCalledWith({
      type: 'doc',
      content: [{ type: 'bulletList', content: [{ type: 'listItem', content: [] }] }],
    });
    expect(editor.view.focus).toHaveBeenCalled();
    expect(editor.commands.setTextSelection).toHaveBeenCalledWith(7);
    expect(rafSpy).toHaveBeenCalled();
  });

  it('cleans up empty paragraphs and restores the caret after toggling ordered lists', () => {
    const editor = createListEditor('orderedList', [
      { type: 'paragraph', content: [] },
      { type: 'orderedList', content: [{ type: 'listItem', content: [] }] },
      { type: 'paragraph', content: [] },
    ]);
    vi.spyOn(window, 'requestAnimationFrame').mockImplementation((callback) => {
      callback(0);
      return 1;
    });

    fixture.componentRef.setInput('editor', editor);
    fixture.detectChanges();

    access.toggleOrderedList();

    expect(editor.chain).toHaveBeenCalled();
    expect(editor.commands.setContent).toHaveBeenCalledWith({
      type: 'doc',
      content: [{ type: 'orderedList', content: [{ type: 'listItem', content: [] }] }],
    });
    expect(editor.view.focus).toHaveBeenCalled();
    expect(editor.commands.setTextSelection).toHaveBeenCalledWith(7);
  });

  it('does not toggle list commands when the toolbar is disabled or missing an editor', () => {
    const editor = createListEditor('bulletList');

    fixture.componentRef.setInput('editor', editor);
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();

    access.toggleBulletList();
    access.toggleOrderedList();

    expect(editor.chain).not.toHaveBeenCalled();

    fixture.componentRef.setInput('editor', null);
    fixture.componentRef.setInput('isDisabled', false);
    fixture.detectChanges();

    expect(() => access.toggleBulletList()).not.toThrow();
    expect(() => access.toggleOrderedList()).not.toThrow();
  });
});
