import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Editor, JSONContent } from '@tiptap/core';
import {
  RichTextEditor,
  RichTextToolbarConfig,
} from 'app/components/rich-text-editor/rich-text-editor';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { getStickyTextColor } from '../../utils/sticky-note-colors';
import {
  createRichTextDocument,
  getTextElementRichText,
  normalizeRichTextDocument,
} from '../../utils/text-content';
import { TextElementData } from '../../viewmodels/element-types';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';

export type TextEditResult = {
  elementId: string;
  newText: string;
  newWidth: number;
  newHeight: number;
  richText: JSONContent;
  richHtml: string;
};

const WHITEBOARD_TEXT_TOOLBAR_CONFIG: RichTextToolbarConfig = {
  bold: true,
  italic: true,
  underline: true,
  heading: false,
  bulletList: true,
  orderedList: true,
  link: true,
  code: false,
  blockquote: false,
  horizontalRule: false,
  textAlign: true,
  textAlignOptions: ['left', 'center', 'right'],
  textColor: true,
  fontSize: true,
  textOpacity: false,
  undo: true,
  redo: true,
};

const MIN_EDITOR_WIDTH_PX = 360;
const MIN_EDITOR_HEIGHT_PX = 320;
const MAX_EDITOR_WIDTH_VIEWPORT_RATIO = 0.72;
const MAX_EDITOR_HEIGHT_VIEWPORT_RATIO = 0.78;
const EDITOR_VIEWPORT_MARGIN_PX = 24;
const EDITOR_CHROME_HEIGHT_PX = 112;
const STICKY_CONTENT_PADDING_PX = 16;
const TEXT_CONTENT_PADDING_PX = 10;
const MIN_STICKY_WIDTH_PX = 140;
const MIN_STICKY_HEIGHT_PX = 140;

@Component({
  selector: 'app-inline-text-editor',
  imports: [RichTextEditor],
  host: {
    class: 'pointer-events-none absolute inset-0 z-50 block',
    '(keydown)': 'onKeyDown($event)',
  },
  template: `
    <div class="pointer-events-auto" [style]="containerStyle()">
      <div
        #surface
        class="flex flex-col overflow-hidden rounded-xl"
        [class.sticky-editor-surface]="isSticky()"
        [style]="surfaceStyle()">
        <div class="flex min-h-0 flex-1 flex-col">
          <app-rich-text-editor
            class="min-h-0 flex-1 overflow-hidden"
            [style]="editorThemeStyle()"
            [value]="content()"
            [toolbarConfig]="toolbarConfig"
            [minHeight]="minimumHeight()"
            [maxHeight]="editorMaxHeight()"
            [showFooter]="false"
            [disableContrastHighlight]="true"
            (valueChange)="onValueChange($event)"
            (editorReady)="onEditorReady($event)">
          </app-rich-text-editor>
        </div>

        <div
          class="-mt-px flex shrink-0 items-center justify-end gap-2 border border-base-300 bg-base-100 px-3 py-2"
          [style]="actionBarStyle()">
          <button
            type="button"
            class="btn btn-ghost btn-xs"
            [class.sticky-editor-button]="isSticky()"
            [style]="cancelButtonStyle()"
            (click)="onCancel()">
            Cancel
          </button>
          <button
            type="button"
            class="btn btn-xs btn-primary"
            [class.sticky-editor-button]="isSticky()"
            [class.sticky-editor-button-primary]="isSticky()"
            [style]="saveButtonStyle()"
            (click)="finish()">
            Save
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [
    `
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor {
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor > div > div {
        background: var(--inline-editor-bg);
        border-color: var(--inline-editor-border);
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor [role='toolbar'] {
        background: color-mix(in srgb, var(--inline-editor-bg) 90%, white 10%);
        border-color: var(--inline-editor-border);
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor [role='toolbar'] .bg-base-300 {
        background: color-mix(in srgb, var(--inline-editor-color) 18%, transparent);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor app-editor-toolbar,
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor app-editor-toolbar * {
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor app-toolbar-button button,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-color-picker-button
        > div
        > button,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-font-size-picker
        > div
        > button,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-opacity-picker
        > div
        > button {
        border-color: color-mix(in srgb, var(--inline-editor-color) 16%, transparent);
        background: color-mix(in srgb, var(--inline-editor-bg) 84%, white 16%);
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor app-toolbar-button button:hover,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-toolbar-button
        button:focus-visible,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-color-picker-button
        > div
        > button:hover,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-color-picker-button
        > div
        > button:focus-visible,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-font-size-picker
        > div
        > button:hover,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-font-size-picker
        > div
        > button:focus-visible,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-opacity-picker
        > div
        > button:hover,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-opacity-picker
        > div
        > button:focus-visible {
        background: color-mix(in srgb, var(--inline-editor-bg) 72%, white 28%);
      }
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-toolbar-button
        button.btn-active,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-color-picker-button
        > div
        > button.bg-base-200,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-font-size-picker
        > div
        > button.bg-base-200,
      :host
        ::ng-deep
        .sticky-editor-surface
        app-rich-text-editor
        app-opacity-picker
        > div
        > button.bg-base-200 {
        border-color: color-mix(in srgb, var(--inline-editor-color) 28%, transparent);
        background: color-mix(in srgb, var(--inline-editor-color) 18%, var(--inline-editor-bg));
        color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor .tiptap {
        background: transparent;
        color: var(--inline-editor-color);
        caret-color: var(--inline-editor-color);
      }
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor .tiptap::selection,
      :host ::ng-deep .sticky-editor-surface app-rich-text-editor .tiptap *::selection {
        background: color-mix(in srgb, var(--inline-editor-color) 20%, transparent);
      }
      :host .sticky-editor-button {
        border-color: color-mix(in srgb, var(--inline-editor-color) 20%, transparent);
        background: color-mix(in srgb, var(--inline-editor-bg) 82%, white 18%);
        color: var(--inline-editor-color);
      }
      :host .sticky-editor-button:hover,
      :host .sticky-editor-button:focus-visible {
        border-color: color-mix(in srgb, var(--inline-editor-color) 28%, transparent);
        background: color-mix(in srgb, var(--inline-editor-bg) 72%, white 28%);
      }
      :host .sticky-editor-button-primary {
        border-color: color-mix(in srgb, var(--inline-editor-color) 24%, transparent);
        background: color-mix(in srgb, var(--inline-editor-color) 14%, var(--inline-editor-bg));
        color: var(--inline-editor-color);
      }
      :host .sticky-editor-button-primary:hover,
      :host .sticky-editor-button-primary:focus-visible {
        border-color: color-mix(in srgb, var(--inline-editor-color) 36%, transparent);
        background: color-mix(in srgb, var(--inline-editor-color) 22%, var(--inline-editor-bg));
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InlineTextEditor {
  private readonly stateService = inject(WhiteboardStateService);

  readonly element = input<WhiteboardElement | null>(null);

  readonly finished = output<TextEditResult>();
  readonly cancelled = output<void>();

  protected readonly isSticky = computed(() => this.element()?.type === 'sticky');
  protected readonly toolbarConfig = WHITEBOARD_TEXT_TOOLBAR_CONFIG;
  protected readonly content = signal<JSONContent>(createRichTextDocument(''));
  protected readonly minimumHeight = computed(() => {
    const zoom = this.stateService.viewport().zoom;
    return Math.max(
      Math.abs(this.element()?.height ?? 30) * zoom,
      MIN_EDITOR_HEIGHT_PX - EDITOR_CHROME_HEIGHT_PX,
    );
  });
  protected readonly editorMaxHeight = computed(() => {
    const { heightPx } = this.panelMetrics();
    return Math.max(heightPx - EDITOR_CHROME_HEIGHT_PX, 160);
  });
  protected readonly editorThemeStyle = computed(() => {
    const element = this.element();
    const fillColor =
      element?.type === 'sticky' ? (element.style.fillColor ?? '#fef08a') : 'var(--color-base-100)';
    const textColor =
      element?.type === 'sticky'
        ? getStickyTextColor(element.style.fillColor, element.style.strokeColor)
        : element?.style.strokeColor?.startsWith('var')
          ? 'inherit'
          : (element?.style.strokeColor ?? 'inherit');

    return {
      '--inline-editor-bg': fillColor,
      '--inline-editor-border':
        element?.type === 'sticky' ? 'transparent' : 'var(--color-base-300)',
      '--inline-editor-color': textColor,
    };
  });
  protected readonly actionBarStyle = computed(() => {
    const element = this.element();
    if (element?.type !== 'sticky') {
      return {};
    }

    const textColor = getStickyTextColor(element.style.fillColor, element.style.strokeColor);
    return {
      background: element.style.fillColor ?? '#fef08a',
      color: textColor,
      'border-color': 'transparent',
    };
  });
  protected readonly cancelButtonStyle = computed(() => {
    if (!this.isSticky()) {
      return {};
    }

    return this.editorThemeStyle();
  });
  protected readonly saveButtonStyle = computed(() => {
    if (!this.isSticky()) {
      return {};
    }

    return this.editorThemeStyle();
  });

  private readonly editor = signal<Editor | null>(null);
  private readonly surface = viewChild.required<ElementRef<HTMLDivElement>>('surface');
  private readonly panelMetrics = computed(() => {
    const element = this.element();
    const viewport = this.stateService.viewport();
    const viewportWidth = Math.max(
      globalThis.innerWidth || MIN_EDITOR_WIDTH_PX + EDITOR_VIEWPORT_MARGIN_PX * 2,
      MIN_EDITOR_WIDTH_PX + EDITOR_VIEWPORT_MARGIN_PX * 2,
    );
    const viewportHeight = Math.max(
      globalThis.innerHeight || MIN_EDITOR_HEIGHT_PX + EDITOR_VIEWPORT_MARGIN_PX * 2,
      MIN_EDITOR_HEIGHT_PX + EDITOR_VIEWPORT_MARGIN_PX * 2,
    );
    const widthPx = Math.min(
      Math.max(Math.abs(element?.width ?? 100) * viewport.zoom, MIN_EDITOR_WIDTH_PX),
      viewportWidth * MAX_EDITOR_WIDTH_VIEWPORT_RATIO,
    );
    const heightPx = Math.min(
      Math.max(
        Math.abs(element?.height ?? 30) * viewport.zoom + EDITOR_CHROME_HEIGHT_PX,
        MIN_EDITOR_HEIGHT_PX,
      ),
      viewportHeight * MAX_EDITOR_HEIGHT_VIEWPORT_RATIO,
    );
    const anchorLeft =
      Math.min(element?.x ?? 0, (element?.x ?? 0) + (element?.width ?? 0)) * viewport.zoom +
      viewport.x;
    const anchorTop =
      Math.min(element?.y ?? 0, (element?.y ?? 0) + (element?.height ?? 0)) * viewport.zoom +
      viewport.y;
    const left = Math.min(
      Math.max(anchorLeft, EDITOR_VIEWPORT_MARGIN_PX),
      viewportWidth - widthPx - EDITOR_VIEWPORT_MARGIN_PX,
    );
    const top = Math.min(
      Math.max(anchorTop, EDITOR_VIEWPORT_MARGIN_PX),
      viewportHeight - heightPx - EDITOR_VIEWPORT_MARGIN_PX,
    );

    return { widthPx, heightPx, left, top };
  });

  protected readonly containerStyle = computed(() => {
    const el = this.element();
    if (!el) return {};
    const viewport = this.stateService.viewport();
    const { left, top } = this.panelMetrics();

    return {
      position: 'absolute',
      left: `${left}px`,
      top: `${top}px`,
      transform: `rotate(${el.rotation}deg)`,
      'transform-origin': '0 0',
      'font-size': `${(el.style.fontSize ?? 16) * viewport.zoom}px`,
      'line-height': `${(el.style.fontSize ?? 16) * viewport.zoom * 1.35}px`,
      'font-family': el.style.fontFamily ?? 'sans-serif',
      color:
        el.type === 'sticky'
          ? getStickyTextColor(el.style.fillColor, el.style.strokeColor)
          : el.style.strokeColor?.startsWith('var')
            ? 'inherit'
            : el.style.strokeColor,
    };
  });
  protected readonly surfaceStyle = computed(() => {
    const { widthPx, heightPx } = this.panelMetrics();

    return {
      width: `${widthPx}px`,
      height: `${heightPx}px`,
      'min-width': `${MIN_EDITOR_WIDTH_PX}px`,
      'min-height': `${MIN_EDITOR_HEIGHT_PX}px`,
      overflow: 'hidden',
      resize: 'both',
    };
  });

  constructor() {
    effect(() => {
      const element = this.element();
      this.content.set(
        element
          ? getTextElementRichText(element.data as TextElementData)
          : createRichTextDocument(''),
      );
    });
  }

  protected onValueChange(value: JSONContent | null): void {
    this.content.set(value ?? createRichTextDocument(''));
  }

  protected onEditorReady(editor: Editor): void {
    this.editor.set(editor);
    queueMicrotask(() => {
      editor.commands.focus('end');
    });
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }

  protected onKeyDown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      event.stopPropagation();
      this.onCancel();
      return;
    }

    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault();
      event.stopPropagation();
      this.finish();
    }
  }

  protected finish(): void {
    const el = this.element();
    const editor = this.editor();
    if (!el || !editor) return;
    const normalizedRichText = normalizeRichTextDocument(editor.getJSON());

    if (JSON.stringify(normalizedRichText) !== JSON.stringify(editor.getJSON())) {
      editor.commands.setContent(normalizedRichText, { emitUpdate: false });
    }

    this.finished.emit({
      elementId: el.id,
      newText: editor.getText(),
      newWidth: this.getAutoWidth(),
      newHeight: this.getAutoHeight(),
      richText: normalizedRichText,
      richHtml: editor.getHTML(),
    });
  }

  private getAutoWidth(): number {
    return this.getMeasuredContentSize().width;
  }

  private getAutoHeight(): number {
    return this.getMeasuredContentSize().height;
  }

  private getMeasuredContentSize(): { width: number; height: number } {
    const element = this.element();
    const editor = this.editor();
    if (!element || !editor) {
      return {
        width: Math.abs(element?.width ?? 100),
        height: Math.abs(element?.height ?? 30),
      };
    }

    const zoom = this.stateService.viewport().zoom;
    const editorDom = editor.view.dom as HTMLElement;
    const surface = this.surface()?.nativeElement;
    const measurementRoot = document.createElement('div');
    const measurementNode = editorDom.cloneNode(true) as HTMLElement;
    const contentPadding =
      element.type === 'sticky' ? STICKY_CONTENT_PADDING_PX : TEXT_CONTENT_PADDING_PX;
    const fontSizePx = (element.style.fontSize ?? 16) * zoom;
    const lineHeightPx = fontSizePx * 1.35;
    const maxWidthPx =
      element.type === 'sticky'
        ? (surface?.getBoundingClientRect().width ?? this.panelMetrics().widthPx)
        : window.innerWidth * MAX_EDITOR_WIDTH_VIEWPORT_RATIO;

    measurementRoot.style.position = 'fixed';
    measurementRoot.style.left = '-10000px';
    measurementRoot.style.top = '0';
    measurementRoot.style.visibility = 'hidden';
    measurementRoot.style.pointerEvents = 'none';
    measurementRoot.style.width = 'max-content';
    measurementRoot.style.maxWidth = `${maxWidthPx - contentPadding}px`;
    measurementRoot.style.fontSize = `${fontSizePx}px`;
    measurementRoot.style.lineHeight = `${lineHeightPx}px`;
    measurementRoot.style.fontFamily = element.style.fontFamily ?? 'sans-serif';

    measurementNode.style.width = 'max-content';
    measurementNode.style.maxWidth = `${maxWidthPx - contentPadding}px`;
    measurementNode.style.height = 'auto';
    measurementNode.style.minHeight = '0';
    measurementNode.style.overflow = 'visible';
    measurementNode.style.fontSize = `${fontSizePx}px`;
    measurementNode.style.lineHeight = `${lineHeightPx}px`;
    measurementNode.style.fontFamily = element.style.fontFamily ?? 'sans-serif';

    measurementRoot.appendChild(measurementNode);
    document.body.appendChild(measurementRoot);

    const measuredWidthPx = measurementNode.scrollWidth + contentPadding;
    const measuredHeightPx = measurementNode.scrollHeight + contentPadding;
    measurementRoot.remove();

    const minimumWidth = element.type === 'sticky' ? MIN_STICKY_WIDTH_PX : 50;
    const minimumHeight = element.type === 'sticky' ? MIN_STICKY_HEIGHT_PX : 20;

    return {
      width: Math.max(Math.ceil(measuredWidthPx / zoom), minimumWidth),
      height: Math.max(Math.ceil(measuredHeightPx / zoom), minimumHeight),
    };
  }
}
