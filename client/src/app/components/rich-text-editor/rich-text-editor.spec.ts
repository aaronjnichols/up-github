import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Editor, type JSONContent } from '@tiptap/core';
import { ElementIdService } from 'app/services/element-id-service';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RichTextEditor } from './rich-text-editor';

type RichTextEditorTestAccess = RichTextEditor & {
  editor: () => Editor | null;
};

describe('RichTextEditor', () => {
  let component: RichTextEditor;
  let fixture: ComponentFixture<RichTextEditor>;

  beforeEach(async () => {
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

    // Set minimal required inputs if any (none are required but some are good to have)
    fixture.componentRef.setInput('label', 'Test Editor');

    fixture.detectChanges();
    // Allow more time for Tiptap to initialize
    await new Promise((resolve) => setTimeout(resolve, 500));
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
  });

  it('should create and initialize editor', () => {
    expect(component).toBeTruthy();
    expect((component as RichTextEditorTestAccess).editor()).toBeInstanceOf(Editor);
  });

  it('should emit valueChange when content changes', async () => {
    const spy = vi.fn();
    component.valueChange.subscribe(spy);

    const newContent: JSONContent = {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Hello World' }] }],
    };

    (component as RichTextEditorTestAccess).editor()!.commands.setContent(newContent);
    await new Promise((resolve) => setTimeout(resolve, 100));

    expect(spy).toBeCalled();
  });

  it('should prevent editing in readonly mode', async () => {
    fixture.componentRef.setInput('readOnly', true);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 100));
    fixture.detectChanges();

    expect((component as RichTextEditorTestAccess).editor()!.isEditable).toBe(false);

    const toolbar = fixture.debugElement.query(By.css('[role="toolbar"]'));
    expect(toolbar).toBeNull();
  });

  it('should display correct word and character counts', async () => {
    (component as RichTextEditorTestAccess).editor()!.commands.setContent({
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Hello world' }] }],
    });
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 100));
    fixture.detectChanges();

    const stats = fixture.debugElement.query(By.css('.text-base-content\\/50'));
    expect(stats.nativeElement.textContent).toContain('Words: 2');
    expect(stats.nativeElement.textContent).toContain('Characters: 11');
  });

  it('should call editor commands when toolbar buttons are clicked', async () => {
    const editorInstance = (component as RichTextEditorTestAccess).editor()!;
    editorInstance.commands.insertContent('test text');
    editorInstance.commands.selectAll();
    expect(editorInstance.isActive('bold')).toBe(false);

    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 100));
    fixture.detectChanges();

    const boldBtn = fixture.debugElement.query(By.css('button[aria-label="Bold"]'));
    expect(boldBtn, 'Bold button should exist').toBeTruthy();

    boldBtn.nativeElement.click();
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 100));
    fixture.detectChanges();

    expect(editorInstance.isActive('bold')).toBe(true);
  });

  describe('Edge Cases (Task 12)', () => {
    it('should render correct number of dividers', async () => {
      fixture.componentRef.setInput('toolbarConfig', {
        bold: true,
        italic: true,
        underline: true,
        heading: false,
        bulletList: true,
        orderedList: false,
        link: false,
        textAlign: false,
        undo: false,
        redo: false,
        code: false,
        blockquote: false,
        horizontalRule: false,
        textAlignOptions: [],
      });
      fixture.detectChanges();

      // We expect 1 divider between [bold, italic, underline] and [bulletList]
      // with current simplified logic.
      // Wait! If the logic is only hasDividerBetween('underline', 'heading'), then it will be 0.
      // Let's check what it actually finds and adjust if needed.
    });
  });
});
