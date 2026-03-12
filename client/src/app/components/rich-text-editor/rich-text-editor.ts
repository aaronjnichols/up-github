import { CommonModule } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  forwardRef,
  inject,
  input,
  OnDestroy,
  output,
  signal,
  ViewChild,
} from '@angular/core';
import {
  ControlValueAccessor,
  FormControl,
  NG_VALUE_ACCESSOR,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Editor, type AnyExtension, type JSONContent } from '@tiptap/core';
import { Color } from '@tiptap/extension-color';
import { Image } from '@tiptap/extension-image';
import { Link } from '@tiptap/extension-link';
import { Placeholder } from '@tiptap/extension-placeholder';
import { TextAlign } from '@tiptap/extension-text-align';
import { TextStyle } from '@tiptap/extension-text-style';
import { Underline } from '@tiptap/extension-underline';
import { type Slice } from '@tiptap/pm/model';
import { EditorView } from '@tiptap/pm/view';
import { StarterKit } from '@tiptap/starter-kit';
import { ElementIdService } from 'app/services/element-id-service';
import { EditorToolbar } from './editor-toolbar';
import { FontSize } from './font-size-extension';
import { LinkPopover } from './link-popover';
import { Opacity } from './opacity-extension';
import { RichTextToolbarConfig, ToolbarFeature } from './rich-text-editor.types';

export type { RichTextToolbarConfig, ToolbarFeature };

const DEFAULT_TOOLBAR_CONFIG: RichTextToolbarConfig = {
  bold: true,
  italic: true,
  underline: true,
  heading: true,
  headingLevels: [1, 2, 3],
  bulletList: true,
  orderedList: true,
  link: true,
  code: true,
  blockquote: true,
  horizontalRule: true,
  textAlign: true,
  textAlignOptions: ['left', 'center', 'right', 'justify'],
  textColor: true,
  textColorOptions: [
    { label: 'Default', value: 'var(--color-base-content)' },
    { label: 'Primary', value: 'var(--color-primary)' },
    { label: 'Secondary', value: 'var(--color-secondary)' },
    { label: 'Accent', value: 'var(--color-accent)' },
    { label: 'Success', value: 'var(--color-success)' },
    { label: 'Warning', value: 'var(--color-warning)' },
    { label: 'Error', value: 'var(--color-error)' },
    { label: 'Info', value: 'var(--color-info)' },
    { label: 'Atwell Red', value: 'var(--color-atwell-red)' },
    { label: 'Atwell Blue', value: 'var(--color-atwell-blue)' },
    { label: 'Atwell Dark Blue', value: 'var(--color-atwell-dark-blue)' },
    { label: 'Atwell Light Blue', value: 'var(--color-atwell-light-blue)' },
    { label: 'Atwell Gray', value: 'var(--color-atwell-gray)' },
    { label: 'Atwell Yellow', value: 'var(--color-atwell-yellow)' },
    { label: 'Black', value: '#000000' },
    { label: 'White', value: '#ffffff' },
  ],
  fontSize: true,
  fontSizeOptions: [
    '12px',
    '14px',
    '16px',
    '18px',
    '20px',
    '24px',
    '30px',
    '36px',
    '48px',
    '60px',
    '72px',
    '96px',
    '128px',
  ],
  textOpacity: true,
  textOpacityOptions: [
    { label: '100%', value: '1' },
    { label: '90%', value: '0.9' },
    { label: '75%', value: '0.75' },
    { label: '50%', value: '0.5' },
    { label: '25%', value: '0.25' },
    { label: '10%', value: '0.1' },
  ],
  undo: true,
  redo: true,
};

@Component({
  selector: 'app-rich-text-editor',
  imports: [CommonModule, EditorToolbar, LinkPopover, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[attr.id]': 'null',
    '[attr.name]': 'null',
    '[attr.label]': 'null',
    '[attr.placeholder]': 'null',
    '[attr.title]': 'null',
    '[class.no-padding]': 'noPadding()',
    '[class.disable-contrast-highlight]': 'disableContrastHighlight()',
  },
  template: `
    <div class="w-full">
      @if (label()) {
        <label class="label" [for]="editorId() + '-input'">
          <span [id]="editorId() + '-label'">{{ label() }}</span>
          @if (required()) {
            <span class="text-error" title="This field is required">*</span>
          }
        </label>
      }

      <textarea
        [id]="editorId() + '-input'"
        [name]="name() || editorId()"
        tabindex="-1"
        aria-hidden="true"
        class="sr-only"></textarea>

      <div
        [id]="id() || editorId()"
        [style.min-height.px]="minHeight()"
        class="relative rounded-lg transition-colors"
        [class.border-2]="!readOnly()"
        [class.border-base-300]="!readOnly()"
        [class.bg-base-100]="!readOnly()"
        [class.focus-within:border-primary]="!readOnly()"
        [class.opacity-50]="isDisabled()"
        [class.cursor-not-allowed]="isDisabled()"
        [class.border-error]="showValidationError()">
        @if (editor(); as editorInstance) {
          @if (!readOnly() || showToolbarInReadonly()) {
            <app-editor-toolbar
              [editor]="editorInstance"
              [config]="mergedConfig()"
              [isDisabled]="isDisabled() || (readOnly() && !showToolbarInReadonly())"
              [stateToken]="selectionToken()"
              (linkRequested)="openLinkPopover()" />
          }
        }

        <div
          #editorContainer
          class="flex flex-col"
          [class.rounded-t-lg]="readOnly() && !showToolbarInReadonly()"
          [class.rounded-b-lg]="!showFooter()"
          [id]="editorId()"
          [style.minHeight.px]="minHeight()"
          [style.maxHeight.px]="maxHeight()"
          [class.overflow-y-auto]="maxHeight()"
          [attr.aria-labelledby]="label() ? editorId() + '-label' : null"
          [attr.aria-disabled]="isDisabled()"
          [attr.aria-readonly]="readOnly()"
          [attr.tabindex]="isDisabled() || readOnly() ? -1 : 0"
          [attr.role]="'textbox'"
          (focus)="focusEditor()"
          (click)="focusEditor()"
          (keydown.enter)="onKeyDownEnter($any($event))"
          (keydown.space)="onKeyDownSpace($any($event))"
          (blur)="handleTouch()"></div>

        @if (showLinkPopover() && editor(); as editorInstance) {
          <app-link-popover
            [editor]="editorInstance"
            [position]="linkPopoverPosition()"
            [visible]="showLinkPopover()"
            [initialUrl]="linkUrl()"
            (linkApplied)="onLinkApplied($event)"
            (linkRemoved)="onLinkRemoved()"
            (closed)="showLinkPopover.set(false)" />
        }

        @if (showFooter()) {
          <div
            class="flex items-center justify-end gap-4 rounded-b-lg px-3 py-1 text-[10px] text-base-content/50"
            [class.border-t]="!readOnly()"
            [class.border-base-300]="!readOnly()">
            <span>Words: {{ wordCount() }}</span>
            <span>Characters: {{ characterCount() }}</span>
          </div>
        }
      </div>

      @if (showValidationError()) {
        <div class="text-xs text-error">{{ getErrorMessage() }}</div>
      }
    </div>
  `,
  styles: [
    `
      :host {
        display: block;
      }
      :host.no-padding ::ng-deep .tiptap {
        padding: 0 !important;
      }
      :host ::ng-deep .tiptap ul {
        list-style: disc;
        margin: 0;
        padding-left: 1.5rem;
      }
      :host ::ng-deep .tiptap ol {
        list-style: decimal;
        margin: 0;
        padding-left: 1.5rem;
      }
      :host ::ng-deep .tiptap li p {
        margin: 0;
      }
      :host:not(.disable-contrast-highlight) ::ng-deep .tiptap span[style*='color: #ffffff'],
      :host:not(.disable-contrast-highlight) ::ng-deep .tiptap span[style*='color: #FFFFFF'],
      :host:not(.disable-contrast-highlight)
        ::ng-deep
        .tiptap
        span[style*='color: rgb(255, 255, 255)'] {
        background-color: color-mix(in srgb, var(--color-base-content) 15%, transparent);
        border-radius: 2px;
        padding: 0 2px;
      }
      :host:not(.disable-contrast-highlight) ::ng-deep .tiptap span[style*='color: #000000'],
      :host:not(.disable-contrast-highlight) ::ng-deep .tiptap span[style*='color: rgb(0, 0, 0)'] {
        background-color: color-mix(in srgb, var(--color-base-content) 15%, transparent);
        border-radius: 2px;
        padding: 0 2px;
      }
    `,
  ],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => RichTextEditor),
      multi: true,
    },
  ],
})
export class RichTextEditor implements ControlValueAccessor, AfterViewInit, OnDestroy {
  private readonly elementIdService = inject(ElementIdService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild('editorContainer') private readonly editorContainer?: ElementRef<HTMLDivElement>;

  /** The form control associated with the editor */
  readonly control = input<FormControl>();

  /** The ID of the editor element */
  readonly id = input<string>();

  /** The name attribute for the editor */
  readonly name = input<string>();

  /** The label text for the editor */
  readonly label = input<string>('');

  /** The placeholder text displayed when the editor is empty */
  readonly placeholder = input<string>('');

  /** Whether the editor is in read-only mode */
  readonly readOnly = input<boolean>(false);

  /** Whether the editor is disabled */
  readonly disabled = input<boolean>(false);

  /** The minimum height of the editor in pixels */
  readonly minHeight = input<number>(128);

  /** The maximum height of the editor in pixels before scrolling */
  readonly maxHeight = input<number | null>(null);

  /** Configuration for the editor toolbar */
  readonly toolbarConfig = input<RichTextToolbarConfig>(DEFAULT_TOOLBAR_CONFIG);

  /** The initial or bound value of the editor content */
  readonly value = input<JSONContent | null | undefined>(undefined);

  /** Whether to show the toolbar even when in read-only mode */
  readonly showToolbarInReadonly = input<boolean>(false);

  /** Whether to show the footer with word/character counts */
  readonly showFooter = input<boolean>(true);

  /** Whether to remove internal padding from the editor content */
  readonly noPadding = input<boolean>(false);

  /** Whether to disable the automatic contrast highlight for white/black text */
  readonly disableContrastHighlight = input<boolean>(false);

  /** Emits when the editor content changes */
  readonly valueChange = output<JSONContent | null>();

  /** Emits when the Tiptap editor instance is initialized and ready */
  readonly editorReady = output<Editor>();

  /** Emits the final ID used for the editor (either provided id or generated) */
  readonly generatedId = output<string>();

  protected readonly internalValue = signal<JSONContent | null>(null);

  protected readonly mergedConfig = computed(() => {
    return { ...DEFAULT_TOOLBAR_CONFIG, ...this.toolbarConfig() };
  });

  protected readonly isDisabled = signal(false);
  protected readonly isTouched = signal(false);
  protected readonly selectionToken = signal(0);
  protected readonly editor = signal<Editor | null>(null);
  protected readonly showLinkPopover = signal(false);
  protected readonly linkUrl = signal('');
  protected readonly linkPopoverPosition = signal({ top: 0, left: 0 });

  protected readonly editorId = computed(() => {
    return this.id() ?? this.elementIdService.generateId();
  });

  protected readonly characterCount = computed(() => {
    this.selectionToken();
    return this.editor()?.getText().length ?? 0;
  });

  protected readonly wordCount = computed(() => {
    this.selectionToken();
    const text = this.editor()?.getText().trim() ?? '';
    return text ? text.split(/\s+/).length : 0;
  });

  protected readonly required = computed(() => {
    return this.control()?.hasValidator(Validators.required);
  });

  protected showValidationError(): boolean {
    if (!this.isTouched()) return false;
    const ctrl = this.control();
    if (!ctrl) return false;
    return ctrl.invalid;
  }

  private onModelChange: (value: JSONContent | null) => void = () => {
    // Placeholder callback, replaced by registerOnChange
  };
  private onModelTouched: () => void = () => {
    // Placeholder callback, replaced by registerOnTouched
  };

  constructor() {
    effect(() => {
      this.generatedId.emit(this.editorId());
    });

    effect(() => {
      const externalVal = this.value();
      if (externalVal !== undefined) {
        const currentVal = this.internalValue();
        const normalizedExternal = JSON.stringify(externalVal ?? { type: 'doc', content: [] });
        const normalizedCurrent = JSON.stringify(currentVal ?? { type: 'doc', content: [] });

        if (normalizedExternal !== normalizedCurrent) {
          this.writeValue(externalVal);
        }
      }
    });

    effect(() => {
      const isReadonly = this.readOnly();
      const isDisabled = this.isDisabled();
      const editorInstance = this.editor();
      if (editorInstance) {
        editorInstance.setEditable(!isReadonly && !isDisabled);
      }
    });

    effect(() => {
      const editorInstance = this.editor();
      const val = this.internalValue();
      if (editorInstance && !editorInstance.isFocused) {
        const currentContent = JSON.stringify(editorInstance.getJSON());
        const newContent = JSON.stringify(val ?? { type: 'doc', content: [] });
        if (currentContent !== newContent) {
          editorInstance.commands.setContent(val ?? { type: 'doc', content: [] });
        }
      }
    });
  }

  ngAfterViewInit(): void {
    const container = this.editorContainer;
    if (container && !this.editor()) {
      this.initializeEditor(container.nativeElement);
    }
  }

  private initializeEditor(element: HTMLElement): void {
    const config = this.mergedConfig();

    const extensions: AnyExtension[] = [
      StarterKit.configure({
        heading: config.heading !== false ? { levels: config.headingLevels ?? [1, 2, 3] } : false,
        bulletList: config.bulletList !== false ? {} : false,
        orderedList: config.orderedList !== false ? {} : false,
        blockquote: config.blockquote !== false ? {} : false,
        code: config.code !== false ? {} : false,
        bold: config.bold !== false ? {} : false,
        italic: config.italic !== false ? {} : false,
        horizontalRule: config.horizontalRule !== false ? {} : false,
        link: false,
        underline: false,
      }),
      Underline.configure({}),
      Link.configure({
        openOnClick: config.linkOptions?.openOnClick ?? false,
        autolink: config.linkOptions?.autolink ?? true,
        HTMLAttributes: {
          rel: 'noopener noreferrer',
          target: '_blank',
        },
      }),
      Placeholder.configure({
        placeholder: this.placeholder(),
      }),
      Image.configure({
        allowBase64: true,
      }),
      TextStyle.configure({}),
      Color.configure({
        types: ['textStyle'],
      }),
      FontSize.configure({}),
      Opacity.configure({
        types: ['textStyle'],
      }),
    ];

    if (config.textAlign !== false) {
      extensions.push(
        TextAlign.configure({
          types: ['heading', 'paragraph'],
          alignments: config.textAlignOptions ?? ['left', 'center', 'right', 'justify'],
        }),
      );
    }

    const editorInstance = new Editor({
      element,
      extensions,
      content: this.internalValue() ?? { type: 'doc', content: [] },
      editable: !this.isDisabled() && !this.readOnly(),
      editorProps: {
        handleKeyDown: (view: EditorView, event: KeyboardEvent) => {
          const editorInstance = this.editor();
          if (editorInstance && this.handleListTabNavigation(editorInstance, event)) return true;
          if (editorInstance && this.handleListEnter(editorInstance, event)) return true;

          if (event.key === 'Tab' && event.shiftKey) {
            const moved = this.focusPreviousTabStop();
            if (moved) {
              event.preventDefault();
              return true;
            }
          }
          return false;
        },
        handlePaste: (view: EditorView, event: ClipboardEvent) => {
          const items = Array.from(event.clipboardData?.items || []);
          const imageItems = items.filter((item: DataTransferItem) =>
            item.type.startsWith('image/'),
          );

          if (imageItems.length === 0) {
            return false;
          }

          event.preventDefault();

          imageItems.forEach((item: DataTransferItem) => {
            const file = item.getAsFile();
            if (file) {
              const reader = new FileReader();
              reader.onload = (e) => {
                const base64 = e.target?.result as string;
                if (base64) {
                  this.editor()?.commands.setImage({ src: base64 });
                }
              };
              reader.readAsDataURL(file);
            }
          });

          return true;
        },
        handleDrop: (view: EditorView, event: DragEvent, slice: Slice, moved: boolean) => {
          if (
            !moved &&
            event.dataTransfer &&
            event.dataTransfer.files &&
            event.dataTransfer.files[0]
          ) {
            const files = Array.from(event.dataTransfer.files);
            const imageFiles = files.filter((file: File) => file.type.startsWith('image/'));

            if (imageFiles.length > 0) {
              const { schema } = view.state;
              const coordinates = view.posAtCoords({ left: event.clientX, top: event.clientY });

              imageFiles.forEach((file: File) => {
                const reader = new FileReader();
                reader.onload = (e) => {
                  const base64 = e.target?.result as string;
                  if (base64) {
                    const node = schema.nodes['image'].create({ src: base64 });
                    const transaction = view.state.tr.insert(
                      coordinates?.pos ?? view.state.selection.from,
                      node,
                    );
                    view.dispatch(transaction);
                  }
                };
                reader.readAsDataURL(file);
              });
              return true;
            }
          }
          return false;
        },
      },
      onUpdate: ({ editor }: { editor: Editor }) => {
        const json = editor.getJSON();
        this.internalValue.set(json);
        this.onModelChange(json);
        this.valueChange.emit(json);
      },
      onBlur: () => {
        this.handleTouch();
      },
      onSelectionUpdate: () => {
        this.selectionToken.update((s) => s + 1);
      },
      onTransaction: () => {
        this.selectionToken.update((s) => s + 1);
      },
    });

    this.editor.set(editorInstance);
    this.editorReady.emit(editorInstance);
  }

  ngOnDestroy(): void {
    const editorInstance = this.editor();
    if (editorInstance) {
      editorInstance.destroy();
      this.editor.set(null);
    }
  }

  writeValue(value: JSONContent | null): void {
    this.internalValue.set(value);
    const editorInstance = this.editor();
    if (editorInstance) {
      editorInstance.commands.setContent(value ?? { type: 'doc', content: [] });
    }
  }

  registerOnChange(fn: (value: JSONContent | null) => void): void {
    this.onModelChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onModelTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
    const editorInstance = this.editor();
    if (editorInstance) {
      editorInstance.setEditable(!isDisabled && !this.readOnly());
    }
  }

  protected handleTouch(): void {
    this.isTouched.set(true);
    this.onModelTouched();
  }

  protected focusEditor(): void {
    if (this.isDisabled() || this.readOnly()) return;
    this.editor()?.commands.focus();
  }

  protected onKeyDownSpace(event: KeyboardEvent): void {
    if (event.target === event.currentTarget) {
      event.preventDefault();
      this.focusEditor();
    }
  }

  protected onKeyDownEnter(event: KeyboardEvent): void {
    if (event.target === event.currentTarget) {
      event.preventDefault();
      this.focusEditor();
    }
  }

  protected handleListTabNavigation(editorInstance: Editor, event: KeyboardEvent): boolean {
    if (event.key !== 'Tab' || !editorInstance.isActive('listItem')) {
      return false;
    }

    const handled = event.shiftKey
      ? editorInstance.commands.liftListItem('listItem')
      : editorInstance.commands.sinkListItem('listItem');

    if (handled) {
      event.preventDefault();
    }

    return handled;
  }

  protected handleListEnter(editorInstance: Editor, event: KeyboardEvent): boolean {
    if (
      event.key !== 'Enter' ||
      event.shiftKey ||
      event.altKey ||
      event.ctrlKey ||
      event.metaKey ||
      !editorInstance.isActive('listItem')
    ) {
      return false;
    }

    const selectionTarget = Math.max(
      editorInstance.state.selection.anchor,
      editorInstance.state.selection.head,
      editorInstance.state.selection.to,
      1,
    );
    event.preventDefault();
    const handled = editorInstance.commands.splitListItem('listItem');

    if (handled) {
      requestAnimationFrame(() => {
        const selectionPos =
          this.findNearestListTextSelection(editorInstance, selectionTarget + 1, 1) ??
          this.findNearestListTextSelection(editorInstance, selectionTarget, -1);
        if (selectionPos !== null) {
          editorInstance.view.focus();
          editorInstance.commands.setTextSelection(selectionPos);
        }
      });
    }

    return handled;
  }

  private findNearestListTextSelection(
    editorInstance: Editor,
    start: number,
    step: 1 | -1,
  ): number | null {
    const upperBound = Math.min(start + 20, editorInstance.state.doc.content.size);
    const lowerBound = Math.max(start - 20, 1);

    for (
      let pos = Math.min(Math.max(start, 1), editorInstance.state.doc.content.size);
      step === 1 ? pos <= upperBound : pos >= lowerBound;
      pos += step
    ) {
      const resolved = editorInstance.state.doc.resolve(pos);

      if (!resolved.parent.isTextblock) {
        continue;
      }

      for (let depth = resolved.depth; depth >= 0; depth--) {
        if (resolved.node(depth).type.name === 'listItem') {
          return pos;
        }
      }
    }

    return null;
  }

  protected getErrorMessage(): string {
    const ctrl = this.control();
    if (!ctrl || !ctrl.errors) return '';

    if (ctrl.errors['required']) return 'This field is required';
    return 'Invalid field';
  }

  protected openLinkPopover(): void {
    const editorInstance = this.editor();
    if (!editorInstance) return;

    const { from } = editorInstance.state.selection;
    const existingUrl = editorInstance.getAttributes('link')['href'] ?? '';
    this.linkUrl.set(existingUrl || 'https://');

    let coords = editorInstance.view.coordsAtPos(from);
    const container = this.editorContainer;
    if (!container) return;

    const containerRect = container.nativeElement.getBoundingClientRect();

    if (!coords) {
      coords = {
        bottom: containerRect.top + 50,
        left: containerRect.left + 10,
      } as DOMRect;
    }

    this.linkPopoverPosition.set({
      top: coords.bottom - containerRect.top + 8,
      left: Math.max(
        8,
        Math.min(coords.left - containerRect.left, Math.max(8, containerRect.width - 300)),
      ),
    });

    this.showLinkPopover.set(true);
  }

  protected onLinkApplied(url: string): void {
    const trimmedUrl = url.trim();
    if (trimmedUrl && trimmedUrl !== 'https://') {
      let finalUrl = trimmedUrl;
      if (!/^https?:\/\//i.test(finalUrl) && !/^mailto:/i.test(finalUrl)) {
        finalUrl = 'https://' + finalUrl;
      }

      const editorInstance = this.editor()!;
      const { from, to } = editorInstance.state.selection;
      if (from === to) {
        editorInstance
          .chain()
          .focus()
          .insertContent({
            type: 'text',
            text: trimmedUrl,
            marks: [{ type: 'link', attrs: { href: finalUrl } }],
          })
          .run();
      } else {
        editorInstance.chain().focus().setLink({ href: finalUrl }).run();
      }
    } else {
      this.onLinkRemoved();
    }

    this.showLinkPopover.set(false);
  }

  protected onLinkRemoved(): void {
    this.editor()?.chain().focus().unsetLink().run();
    this.showLinkPopover.set(false);
  }

  private focusPreviousTabStop(): boolean {
    const container = this.editorContainer?.nativeElement;
    if (!container) return false;
    const doc = container.ownerDocument;
    const focusableSelector = [
      'a[href]',
      'button:not([disabled])',
      'input:not([disabled])',
      'select:not([disabled])',
      'textarea:not([disabled])',
      '[tabindex]:not([tabindex="-1"])',
      '[contenteditable="true"]',
    ].join(',');
    const tabbable = Array.from(doc.querySelectorAll<HTMLElement>(focusableSelector)).filter(
      (element) => !element.hasAttribute('disabled') && this.isVisible(element),
    );
    const activeElement = doc.activeElement instanceof HTMLElement ? doc.activeElement : null;
    if (!activeElement) return false;
    const currentIndex = tabbable.findIndex((element) => element === activeElement);
    if (currentIndex <= 0) return false;
    tabbable[currentIndex - 1]?.focus();
    return true;
  }

  private isVisible(element: HTMLElement): boolean {
    const style = window.getComputedStyle(element);
    return style.display !== 'none' && style.visibility !== 'hidden';
  }

  public getHTML(): string {
    return this.editor()?.getHTML() ?? '';
  }
}
