import {
  Component,
  CUSTOM_ELEMENTS_SCHEMA,
  provideZonelessChangeDetection,
  signal,
} from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Editor, JSONContent } from '@tiptap/core';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';
import { InlineTextEditor } from './inline-text-editor';

type InlineTextEditorTestApi = {
  finish(): void;
  getMeasuredContentSize(): { width: number; height: number };
  onEditorReady(editor: Editor): void;
};

@Component({
  template: `
    @if (show) {
      <app-inline-text-editor
        [element]="element"
        (finished)="onFinished($event)"
        (cancelled)="onCancelled()" />
    }
  `,
  imports: [InlineTextEditor],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
})
class TestHost {
  element: WhiteboardElement = {
    id: '1',
    type: 'text',
    x: 100,
    y: 100,
    width: 100,
    height: 30,
    rotation: 0,
    zIndex: 0,
    style: { fontSize: 16, fontFamily: 'sans-serif', strokeColor: 'black' },
    data: { text: 'test' },
  } as WhiteboardElement;
  show = true;

  onFinished = vi.fn();
  onCancelled = vi.fn();
}

describe('InlineTextEditor', () => {
  let fixture: ComponentFixture<TestHost>;
  let host: TestHost;
  let stateServiceSpy: {
    viewport: ReturnType<typeof signal>;
    elements: ReturnType<typeof signal>;
    updateElement: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    stateServiceSpy = {
      viewport: signal({ x: 0, y: 0, zoom: 1 }),
      elements: signal([]),
      updateElement: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [TestHost],
      providers: [
        provideZonelessChangeDetection(),
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHost);
    host = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(fixture.nativeElement.querySelector('app-inline-text-editor')).toBeTruthy();
  });

  it('should render the rich text editor', () => {
    expect(fixture.nativeElement.querySelector('app-rich-text-editor')).toBeTruthy();
    expect(fixture.nativeElement.textContent).toContain('Save');
    expect(fixture.nativeElement.textContent).toContain('Cancel');
  });

  it('should render a larger floating editor surface', () => {
    const surface = fixture.nativeElement.querySelector(
      '[style*="min-width: 360px"]',
    ) as HTMLDivElement | null;

    expect(surface).toBeTruthy();
    expect(surface?.style.minHeight).toBe('320px');
  });

  it('should cancel editing when escape is pressed', () => {
    const editorDebugEl = fixture.debugElement.query(By.directive(InlineTextEditor));

    editorDebugEl.triggerEventHandler(
      'keydown',
      new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }),
    );

    expect(host.onCancelled).toHaveBeenCalledTimes(1);
  });

  it('should use sticky editor styling when editing sticky notes', () => {
    fixture.destroy();
    fixture = TestBed.createComponent(TestHost);
    host = fixture.componentInstance;
    host.element = {
      ...host.element,
      type: 'sticky',
      style: {
        ...host.element.style,
        fillColor: '#fef08a',
      },
      data: { text: 'Double click to edit' },
    } as WhiteboardElement;
    fixture.detectChanges();

    const editor = fixture.nativeElement.querySelector(
      'app-rich-text-editor',
    ) as HTMLElement | null;
    const buttons = fixture.nativeElement.querySelectorAll(
      '.sticky-editor-button',
    ) as NodeListOf<HTMLButtonElement>;

    expect(editor).toBeTruthy();
    expect(editor?.style.getPropertyValue('--inline-editor-bg')).toBe('#fef08a');
    expect(editor?.style.getPropertyValue('--inline-editor-color')).toBeTruthy();
    expect(buttons).toHaveLength(2);
    expect(buttons[0]?.classList.contains('sticky-editor-button')).toBe(true);
    expect(buttons[0]?.style.getPropertyValue('--inline-editor-bg')).toBe('#fef08a');
    expect(buttons[1]?.classList.contains('sticky-editor-button-primary')).toBe(true);
  });

  it('should emit auto-sized dimensions when saving', () => {
    const editorDebugEl = fixture.debugElement.query(By.directive(InlineTextEditor));
    const component = editorDebugEl.componentInstance as InlineTextEditor;
    const testApi = component as unknown as InlineTextEditorTestApi;
    const richText: JSONContent = {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Updated text' }] }],
    };
    const editor = {
      getJSON: vi.fn(() => richText),
      getHTML: vi.fn(() => '<p>Updated text</p>'),
      getText: vi.fn(() => 'Updated text'),
      commands: {
        focus: vi.fn(),
        setContent: vi.fn(),
      },
    } as unknown as Editor;

    vi.spyOn(testApi, 'getMeasuredContentSize').mockReturnValue({
      width: 180,
      height: 72,
    });

    testApi.onEditorReady(editor);
    testApi.finish();

    expect(host.onFinished).toHaveBeenCalledWith(
      expect.objectContaining({
        elementId: '1',
        newText: 'Updated text',
        newWidth: 180,
        newHeight: 72,
        richText,
        richHtml: '<p>Updated text</p>',
      }),
    );
  });

  it('should keep sticky notes at a reasonable minimum size when auto-sizing', () => {
    const editorDebugEl = fixture.debugElement.query(By.directive(InlineTextEditor));
    const component = editorDebugEl.componentInstance as InlineTextEditor;
    const testApi = component as unknown as InlineTextEditorTestApi;
    host.element = {
      ...host.element,
      type: 'sticky',
      width: 150,
      height: 150,
      style: {
        ...host.element.style,
        fillColor: '#fef08a',
      },
      data: { text: 'Short note' },
    } as WhiteboardElement;
    fixture.detectChanges();
    const richText: JSONContent = {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Short note' }] }],
    };
    const editor = {
      getJSON: vi.fn(() => richText),
      getHTML: vi.fn(() => '<p>Short note</p>'),
      getText: vi.fn(() => 'Short note'),
      commands: {
        focus: vi.fn(),
        setContent: vi.fn(),
      },
    } as unknown as Editor;

    vi.spyOn(testApi, 'getMeasuredContentSize').mockReturnValue({
      width: 140,
      height: 140,
    });

    testApi.onEditorReady(editor);
    testApi.finish();

    expect(host.onFinished).toHaveBeenCalledWith(
      expect.objectContaining({
        newWidth: 140,
        newHeight: 140,
      }),
    );
  });
});
