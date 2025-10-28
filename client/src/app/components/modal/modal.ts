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

@Component({
  selector: 'app-modal',
  imports: [],
  template: `
    <dialog #dialog class="modal">
      <div class="modal-box">
        <span class="text-xl mb-3"
          ><u>{{ title() }}</u></span
        >
        <div class="">
          <ng-content></ng-content>
        </div>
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
