import {
  Component,
  effect,
  ElementRef,
  input,
  model,
  OnInit,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from '../button/button';

@Component({
  selector: 'app-modal',
  host: {
    '[attr.title]': 'null',
  },
  imports: [Button],
  template: `
    <dialog #dialog class="modal">
      <div class="modal-box">
        @if (visible()) {
          <div class="flex justify-between">
            <h2 class="self-end">{{ title() }}</h2>
            <app-button
              type="button"
              aria-label="Close"
              text=""
              icon="close"
              title="Close"
              color="Default"
              classes="btn-ghost btn-circle self-start btn-sm"
              (click)="visible.set(false)"
            />
          </div>
          <div class="">
            <ng-content></ng-content>
          </div>
        } @else {
          <div class="flex justify-center items-center h-48">
            <span class="loading loading-ring loading-xl"></span>
          </div>
        }
      </div>
      <form method="dialog" class="modal-backdrop">
        <button>close</button>
      </form>
    </dialog>
  `,
})
export class Modal implements OnInit {
  dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  errorMessage = signal('');

  visible = model<boolean>(false);

  title = input<string>('');

  closed = output<void>();
  opened = output<void>();

  ngOnInit(): void {
    this.dialog().nativeElement.onclose = () => {
      this.visible.set(false);
      this.closed.emit();
    };
  }

  constructor() {
    effect(() => {
      if (this.visible()) {
        this.dialog().nativeElement.showModal();
        this.opened.emit();
      } else {
        this.dialog().nativeElement.close();
        this.closed.emit();
      }
    });
  }
}
