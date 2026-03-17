import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Editor, JSONContent } from '@tiptap/core';
import { Icon, type IconCode } from '../icon/icon';
import { ColorPickerButton } from './color-picker-button';
import { FontSizePicker } from './font-size-picker';
import { OpacityPicker } from './opacity-picker';
import { RichTextToolbarConfig, ToolbarFeature } from './rich-text-editor.types';
import { ToolbarButton } from './toolbar-button';

@Component({
  selector: 'app-editor-toolbar',
  imports: [ColorPickerButton, FontSizePicker, Icon, OpacityPicker, ToolbarButton],
  template: `
    <div
      class="flex flex-wrap items-center gap-0.5 rounded-t-lg border-b border-base-300 bg-base-100 p-1"
      role="toolbar"
      aria-label="Text formatting">
      <!-- Undo/Redo Group -->
      @if (config().undo !== false || config().redo !== false) {
        <div class="flex items-center gap-1">
          @if (config().undo !== false) {
            <app-toolbar-button
              [isActive]="false"
              [isDisabled]="isDisabled() || !editor()?.can()?.undo()"
              [ariaLabel]="'Undo'"
              [title]="'Undo (Ctrl+Z)'"
              [iconCode]="'undo'"
              (buttonClick)="editor()?.chain()?.focus()?.undo()?.run()" />
          }
          @if (config().redo !== false) {
            <app-toolbar-button
              [isActive]="false"
              [isDisabled]="isDisabled() || !editor()?.can()?.redo()"
              [ariaLabel]="'Redo'"
              [title]="'Redo (Ctrl+Y)'"
              [iconCode]="'redo'"
              (buttonClick)="editor()?.chain()?.focus()?.redo()?.run()" />
          }
        </div>
      }

      <!-- Bold/Italic/Underline Group -->
      @if (hasDividerBefore(['bold', 'italic', 'underline'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().bold !== false || config().italic !== false || config().underline !== false) {
        <div class="flex items-center gap-1">
          @if (config().bold !== false) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('bold')"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Bold'"
              [title]="'Bold (Ctrl+B)'"
              [iconCode]="'format_bold'"
              (buttonClick)="editor()?.chain()?.focus()?.toggleBold()?.run()" />
          }
          @if (config().italic !== false) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('italic')"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Italic'"
              [title]="'Italic (Ctrl+I)'"
              [iconCode]="'format_italic'"
              (buttonClick)="editor()?.chain()?.focus()?.toggleItalic()?.run()" />
          }
          @if (config().underline !== false) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('underline')"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Underline'"
              [title]="'Underline (Ctrl+U)'"
              [iconCode]="'format_underlined'"
              (buttonClick)="editor()?.chain()?.focus()?.toggleUnderline()?.run()" />
          }
        </div>
      }

      <!-- Heading Group -->
      @if (hasDividerBefore(['heading'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().heading !== false) {
        <div class="flex items-center gap-1">
          @for (level of config().headingLevels ?? [1, 2, 3]; track level) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('heading', { level })"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Heading ' + level"
              [title]="'Heading ' + level + ' (Ctrl+Alt+' + level + ')'"
              (buttonClick)="editor()?.chain()?.focus()?.toggleHeading({ level })?.run()">
              <div class="flex items-center gap-0.5">
                <app-icon [iconCode]="'title'" [size]="14" />
                <span class="text-[10px] leading-none">{{ level }}</span>
              </div>
            </app-toolbar-button>
          }
        </div>
      }

      <!-- Lists Group -->
      @if (hasDividerBefore(['bulletList', 'orderedList'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().bulletList !== false || config().orderedList !== false) {
        <div class="flex items-center gap-1">
          @if (config().bulletList !== false) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('bulletList')"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Bullet List'"
              [title]="'Bullet List (Ctrl+Shift+8)'"
              [iconCode]="'format_list_bulleted'"
              (buttonClick)="toggleBulletList()" />
          }
          @if (config().orderedList !== false) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive('orderedList')"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Ordered List'"
              [title]="'Ordered List (Ctrl+Shift+7)'"
              [iconCode]="'format_list_numbered'"
              (buttonClick)="toggleOrderedList()" />
          }
        </div>
      }

      <!-- Quote/Code/HR Group -->
      @if (hasDividerBefore(['blockquote', 'code', 'horizontalRule'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      <div class="flex items-center gap-1">
        @if (config().blockquote !== false) {
          <app-toolbar-button
            [isActive]="!!editor()?.isActive('blockquote')"
            [isDisabled]="isDisabled()"
            [ariaLabel]="'Blockquote'"
            [title]="'Blockquote (Ctrl+Shift+B)'"
            [iconCode]="'format_quote'"
            (buttonClick)="editor()?.chain()?.focus()?.toggleBlockquote()?.run()" />
        }
        @if (config().code !== false) {
          <app-toolbar-button
            [isActive]="!!editor()?.isActive('code')"
            [isDisabled]="isDisabled()"
            [ariaLabel]="'Code'"
            [title]="'Code (Ctrl+E)'"
            [iconCode]="'code'"
            (buttonClick)="editor()?.chain()?.focus()?.toggleCode()?.run()" />
        }
        @if (config().horizontalRule !== false) {
          <app-toolbar-button
            [isActive]="false"
            [isDisabled]="isDisabled()"
            [ariaLabel]="'Horizontal Rule'"
            [title]="'Horizontal Rule'"
            [iconCode]="'horizontal_rule'"
            (buttonClick)="editor()?.chain()?.focus()?.setHorizontalRule()?.run()" />
        }
      </div>

      <!-- Alignment Group -->
      @if (hasDividerBefore(['textAlign'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().textAlign !== false) {
        <div class="flex items-center gap-1">
          @for (
            alignment of config().textAlignOptions ?? ['left', 'center', 'right', 'justify'];
            track alignment
          ) {
            <app-toolbar-button
              [isActive]="!!editor()?.isActive({ textAlign: alignment })"
              [isDisabled]="isDisabled()"
              [ariaLabel]="'Align ' + alignment"
              [title]="'Align ' + alignment"
              [iconCode]="getAlignIcon(alignment)"
              (buttonClick)="editor()?.chain()?.focus()?.setTextAlign(alignment)?.run()" />
          }
        </div>
      }

      <!-- Text Color Group -->
      @if (hasDividerBefore(['textColor'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().textColor !== false) {
        <app-color-picker-button
          [editor]="editor()"
          [colors]="config().textColorOptions ?? []"
          [isDisabled]="isDisabled()"
          [stateToken]="stateToken()" />
      }

      <!-- Font Size Group -->
      @if (hasDividerBefore(['fontSize'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().fontSize !== false) {
        <app-font-size-picker
          [editor]="editor()"
          [fontSizes]="config().fontSizeOptions ?? []"
          [isDisabled]="isDisabled()"
          [stateToken]="stateToken()" />
      }

      <!-- Text Opacity Group -->
      @if (hasDividerBefore(['textOpacity'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().textOpacity !== false) {
        <app-opacity-picker
          [editor]="editor()"
          [opacityOptions]="config().textOpacityOptions ?? []"
          [isDisabled]="isDisabled()"
          [stateToken]="stateToken()" />
      }

      <!-- Link Group -->
      @if (hasDividerBefore(['link'])) {
        <div class="mx-1 h-6 w-px bg-base-300"></div>
      }
      @if (config().link !== false) {
        <app-toolbar-button
          [isActive]="!!editor()?.isActive('link')"
          [isDisabled]="isDisabled()"
          [ariaLabel]="'Link'"
          [title]="'Link (Ctrl+K)'"
          [iconCode]="'link'"
          (buttonClick)="linkRequested.emit()" />
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditorToolbar {
  /** The Tiptap editor instance. */
  readonly editor = input<Editor | null>(null);
  /** The toolbar configuration. */
  readonly config = input<RichTextToolbarConfig>({});
  /** Whether the toolbar is disabled. */
  readonly isDisabled = input<boolean>(false);
  /** A token that changes whenever the editor state changes. */
  readonly stateToken = input<number>(0);

  /** Emitted when the link popover should be opened. */
  readonly linkRequested = output<void>();

  protected hasDividerBefore(currentGroup: ToolbarFeature[]): boolean {
    const config = this.config();
    const isEnabled = (f: ToolbarFeature) => config[f] !== false;

    const groups: ToolbarFeature[][] = [
      ['undo', 'redo'],
      ['bold', 'italic', 'underline'],
      ['heading'],
      ['bulletList', 'orderedList'],
      ['blockquote', 'code', 'horizontalRule'],
      ['textAlign'],
      ['textColor'],
      ['fontSize'],
      ['textOpacity'],
      ['link'],
    ];

    const currentIdx = groups.findIndex((g) => JSON.stringify(g) === JSON.stringify(currentGroup));
    if (currentIdx <= 0) return false;

    if (!currentGroup.some(isEnabled)) return false;

    for (let i = 0; i < currentIdx; i++) {
      if (groups[i].some(isEnabled)) return true;
    }

    return false;
  }

  protected getAlignIcon(alignment: string): IconCode {
    switch (alignment) {
      case 'center':
        return 'format_align_center';
      case 'right':
        return 'format_align_right';
      case 'justify':
        return 'format_align_justify';
      default:
        return 'format_align_left';
    }
  }

  protected toggleBulletList(): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) {
      return;
    }

    const selectionTarget = Math.max(
      editor.state.selection.anchor,
      editor.state.selection.head,
      editor.state.selection.to,
      1,
    );
    editor.chain().focus().toggleBulletList().run();
    this.cleanupListBoundaryParagraphs(editor);
    this.placeCaretInCurrentListItem(editor, selectionTarget);
  }

  protected toggleOrderedList(): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) {
      return;
    }

    const selectionTarget = Math.max(
      editor.state.selection.anchor,
      editor.state.selection.head,
      editor.state.selection.to,
      1,
    );
    editor.chain().focus().toggleOrderedList().run();
    this.cleanupListBoundaryParagraphs(editor);
    this.placeCaretInCurrentListItem(editor, selectionTarget);
  }

  private cleanupListBoundaryParagraphs(editor: Editor): void {
    const content = editor.getJSON();
    if (content.type !== 'doc' || !Array.isArray(content.content)) {
      return;
    }

    const normalizedContent = [...content.content];
    const hasList = normalizedContent.some(
      (node) => node.type === 'bulletList' || node.type === 'orderedList',
    );

    if (!hasList) {
      return;
    }

    while (this.isEmptyParagraphNode(normalizedContent[0])) {
      normalizedContent.shift();
    }

    while (this.isEmptyParagraphNode(normalizedContent[normalizedContent.length - 1])) {
      normalizedContent.pop();
    }

    if (JSON.stringify(normalizedContent) === JSON.stringify(content.content)) {
      return;
    }

    editor.commands.setContent({
      ...content,
      content:
        normalizedContent.length > 0 ? normalizedContent : [{ type: 'paragraph', content: [] }],
    } satisfies JSONContent);
  }

  private placeCaretInCurrentListItem(editor: Editor, selectionTarget: number): void {
    requestAnimationFrame(() => {
      const candidatePositions = [
        Math.min(selectionTarget, editor.state.doc.content.size),
        Math.max(Math.min(selectionTarget - 1, editor.state.doc.content.size), 1),
      ];

      for (const candidate of candidatePositions) {
        const resolved = editor.state.doc.resolve(candidate);

        for (let depth = resolved.depth; depth >= 0; depth--) {
          if (resolved.node(depth).type.name === 'listItem') {
            editor.view.focus();
            editor.commands.setTextSelection(Math.max(resolved.end(depth) - 1, 1));
            return;
          }
        }
      }
    });
  }

  private isEmptyParagraphNode(node: JSONContent | undefined): boolean {
    if (!node || node.type !== 'paragraph') {
      return false;
    }

    return !Array.isArray(node.content) || node.content.length === 0;
  }
}
