import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  OnInit,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';

export type TextEditResult = {
  elementId: string;
  newText: string;
  newHeight: number;
};

@Component({
  selector: 'app-inline-text-editor',
  imports: [],
  template: `
    <textarea
      #editor
      class="absolute z-50 border-none bg-transparent p-0 focus:outline-none"
      [style]="editorStyle()"
      [value]="text()"
      (input)="onInput($event)"
      (blur)="onBlur()"
      (keydown)="onKeyDown($event)"
      (keydown.escape)="onCancel()"></textarea>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InlineTextEditor implements OnInit {
  private readonly stateService = inject(WhiteboardStateService);

  readonly element = input<WhiteboardElement | null>(null);
  readonly initialText = input<string>('');

  readonly finished = output<TextEditResult>();
  readonly cancelled = output<void>();

  protected readonly text = signal<string>('');
  private readonly editor = viewChild<ElementRef<HTMLTextAreaElement>>('editor');

  protected readonly editorStyle = computed(() => {
    const el = this.element();
    const v = this.stateService.viewport();
    if (!el) return {};

    return {
      left: `${el.x * v.zoom + v.x}px`,
      top: `${el.y * v.zoom + v.y}px`,
      width: `${el.width * v.zoom}px`,
      height: `${el.height * v.zoom}px`,
      transform: `rotate(${el.rotation}deg)`,
      'transform-origin': '0 0',
      'font-size': `${(el.style.fontSize ?? 16) * v.zoom}px`,
      'line-height': `${(el.style.fontSize ?? 16) * v.zoom * 1.2}px`,
      'font-family': el.style.fontFamily ?? 'sans-serif',
      color: el.style.strokeColor?.startsWith('var') ? 'inherit' : el.style.strokeColor,
      'text-align': 'left',
      padding: '5px',
      display: 'block',
      overflow: 'hidden',
      resize: 'none',
      'white-space': 'pre-wrap',
      'word-break': 'break-word',
      background:
        el.type === 'sticky'
          ? el.style.fillColor?.startsWith('var')
            ? '#fef08a'
            : el.style.fillColor
          : 'transparent',
    };
  });

  ngOnInit(): void {
    this.text.set(this.initialText());
    setTimeout(() => this.editor()?.nativeElement.focus(), 0);
  }

  protected onInput(event: Event): void {
    const target = event.target as HTMLTextAreaElement;
    this.text.set(target.value);
    this.autoExpandHeight(target);
  }

  protected onKeyDown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.finish();
    }
  }

  protected onBlur(): void {
    this.finish();
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }

  private finish(): void {
    const el = this.element();
    if (!el) return;
    const currentInState = this.stateService.elements().find((e) => e.id === el.id);

    this.finished.emit({
      elementId: el.id,
      newText: this.text(),
      newHeight: currentInState?.height ?? el.height,
    });
  }

  private autoExpandHeight(target: HTMLTextAreaElement): void {
    const el = this.element();
    if (!el) return;
    const v = this.stateService.viewport();

    const prevHeight = target.style.height;
    target.style.height = 'auto';
    const scrollHeight = target.scrollHeight;
    target.style.height = prevHeight;

    const newHeight = scrollHeight / v.zoom;
    if (newHeight > el.height) {
      this.stateService.updateElement(el.id, { height: newHeight });
    }
  }
}
