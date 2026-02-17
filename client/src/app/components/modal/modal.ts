import { NgTemplateOutlet } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  computed,
  contentChild,
  effect,
  ElementRef,
  input,
  model,
  output,
  signal,
  TemplateRef,
  viewChild,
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
  },
  imports: [Button, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog class="modal">
      <div
        class="modal-box flex max-h-[90vh] flex-col border border-base-200 bg-base-100! shadow-2xl"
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
            class="min-h-0 flex-1 px-4 py-4"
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
      <form method="dialog" class="modal-backdrop">
        <button>close</button>
      </form>
    </dialog>
  `,
})
export class Modal implements AfterViewInit {
  footerTemplate = contentChild<TemplateRef<void>>('footer');
  dialog = viewChild<ElementRef<HTMLDialogElement>>('dialog');

  errorMessage = signal('');

  visible = model<boolean>(false);

  title = input<string>('');
  height = input<ModalHeight>('Auto');
  width = input<ModalWidth>('Auto');
  overflowVisible = input<boolean>(false);

  closed = output<void>();
  opened = output<void>();

  boxClasses = computed(() => {
    const classes = new Set<string>();

    switch (this.height()) {
      case 'ExtraSmall':
        classes.add('max-h-1/4');
        break;
      case 'Small':
        classes.add('max-h-1/3');
        break;
      case 'Medium':
        classes.add('max-h-1/2');
        break;
      case 'Large':
        classes.add('max-h-2/3');
        break;
      case 'ExtraLarge':
        classes.add('max-h-3/4');
        break;
      case 'Full':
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

  ngAfterViewInit(): void {
    const dialog = this.dialog();
    if (dialog) {
      dialog.nativeElement.onclose = () => {
        this.visible.set(false);
        this.closed.emit();
      };
    }
  }

  constructor() {
    effect(() => {
      const isVisible = this.visible();
      const dialog = this.dialog();

      if (!dialog) {
        return;
      }

      if (isVisible) {
        dialog.nativeElement.showModal();
        this.opened.emit();
      } else {
        // Only close if it's actually open to avoid errors if the dialog isn't open yet
        if (dialog.nativeElement.open) {
          dialog.nativeElement.close();
        }
        this.closed.emit();
      }
    });
  }
}
