import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  contentChild,
  effect,
  input,
  model,
  output,
  signal,
  TemplateRef,
} from '@angular/core';
import { Button } from 'app/components/button/button';

export type ModalHeight =
  | 'ExtraSmall'
  | 'Small'
  | 'Medium'
  | 'Large'
  | 'ExtraLarge'
  | 'Auto'
  | 'Full';
export type ModalWidth =
  | 'ExtraSmall'
  | 'Small'
  | 'Medium'
  | 'Large'
  | 'ExtraLarge'
  | 'Auto'
  | 'Full';
@Component({
  selector: 'app-modal',
  host: {
    '[attr.title]': 'null',
    '(document:keydown.escape)': 'onEscape()',
  },
  imports: [Button, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="modal" [class.modal-open]="visible()">
      <div
        class="modal-box flex max-h-[90vh] flex-col border border-base-200 bg-base-100! shadow-2xl transition-[max-width] duration-300 ease-out"
        [class]="boxClasses()"
        [class.overflow-visible]="overflowVisible()"
        [class.overflow-hidden]="!overflowVisible()">
        @if (visible()) {
          <div class="flex justify-between">
            <h2 class="px-4">{{ title() }}</h2>
            <app-button
              type="button"
              aria-label="Close"
              text=""
              icon="close"
              title="Close"
              color="Default"
              class="-mt-4 -mr-4"
              classes="btn-ghost btn-circle btn-sm"
              (click)="visible.set(false)" />
          </div>
          <div
            class="flex min-h-0 flex-1 flex-col px-4 py-4"
            [class.overflow-auto]="!overflowVisible()"
            [class.overflow-visible]="overflowVisible()">
            <ng-content />
          </div>
          @if (footerTemplate()) {
            <div class="mt-4">
              <ng-container [ngTemplateOutlet]="footerTemplate()" />
            </div>
          }
        } @else {
          <div class="flex h-48 items-center justify-center">
            <span class="loading loading-xl loading-ring"></span>
          </div>
        }
      </div>
      <div
        class="bg-base-900/40 modal-backdrop backdrop-blur-xs"
        role="button"
        tabindex="-1"
        (click)="visible.set(false)"
        (keydown.escape)="visible.set(false)">
        <button class="cursor-default">close</button>
      </div>
    </div>
  `,
})
export class Modal {
  footerTemplate = contentChild<TemplateRef<void>>('footer');

  errorMessage = signal('');

  visible = model<boolean>(false);

  title = input<string>('');
  height = input<ModalHeight>('Auto');
  width = input<ModalWidth>('Auto');
  overflowVisible = input<boolean>(false);

  closed = output<void>();
  opened = output<void>();
  private wasVisible: boolean | null = null;

  boxClasses = computed(() => {
    const classes = new Set<string>();

    switch (this.height()) {
      case 'ExtraSmall':
        classes.add('h-1/4');
        classes.add('max-h-1/4');
        break;
      case 'Small':
        classes.add('h-1/3');
        classes.add('max-h-1/3');
        break;
      case 'Medium':
        classes.add('h-1/2');
        classes.add('max-h-1/2');
        break;
      case 'Large':
        classes.add('h-2/3');
        classes.add('max-h-2/3');
        break;
      case 'ExtraLarge':
        classes.add('h-3/4');
        classes.add('max-h-3/4');
        break;
      case 'Full':
        classes.add('h-full');
        classes.add('max-h-full');
        break;
    }

    switch (this.width()) {
      case 'ExtraSmall':
        classes.add('max-w-1/4');
        break;
      case 'Small':
        classes.add('max-w-1/3');
        break;
      case 'Medium':
        classes.add('max-w-1/2');
        break;
      case 'Large':
        classes.add('max-w-2/3');
        break;
      case 'ExtraLarge':
        classes.add('max-w-3/4');
        break;
      case 'Full':
        classes.add('max-w-full');
        break;
    }

    return Array.from(classes).join(' ');
  });

  constructor() {
    effect(() => {
      const isVisible = this.visible();
      if (this.wasVisible === null) {
        this.wasVisible = isVisible;
        return;
      }
      if (isVisible === this.wasVisible) {
        return;
      }
      if (isVisible) {
        this.opened.emit();
      } else {
        this.closed.emit();
      }
      this.wasVisible = isVisible;
    });
  }

  protected onEscape(): void {
    if (!this.visible()) {
      return;
    }

    this.visible.set(false);
  }
}
