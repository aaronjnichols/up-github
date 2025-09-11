import { Component, computed, input, output, signal } from '@angular/core';
import { Icon, IconCode } from '../icon/icon';

type ButtonType = 'button' | 'submit' | 'toggle';
type ButtonSize = 'sm' | 'md' | 'lg';
type ButtonColor =
  | 'primary'
  | 'secondary'
  | 'success'
  | 'danger'
  | 'warning'
  | 'info'
  | 'light'
  | 'dark'
  | 'plain';

@Component({
  selector: 'app-button',
  imports: [Icon],
  template: `
    <button
      [attr.type]="buttonType()"
      [disabled]="isDisabled()"
      (click)="handleClick()"
      [attr.aria-pressed]="isToggle() ? isActive() : undefined"
      [attr.aria-disabled]="isDisabled() ? 'true' : undefined"
      [class]="computedClass()"
    >
      @if (buttonType() === 'toggle') {
        @if (toggleActive()) {
          @if (buttonIcon() !== 'empty') {
            <app-icon class="me-2 mt-2" [iconCode]="buttonIcon()" />
            <span class="button-label">{{ buttonLabel() }}</span>
          } @else if (buttonIcon() === 'empty') {
            <app-icon class="" [iconCode]="buttonIcon()" />
            <span class="button-label">{{ buttonLabel() }}</span>
          }
        } @else {
          @if (buttonIconOff() !== 'empty') {
            <app-icon class="me-2 mt-2" [iconCode]="buttonIconOff()" />
            <span class="button-label">{{ buttonLabelOff() }}</span>
          } @else if (buttonIconOff() === 'empty') {
            <span class="button-label">{{ buttonLabelOff() }}</span>
          }
        }
      } @else if (buttonType() === 'button' || buttonType() === 'submit') {
        @if (buttonIcon() === 'empty') {
          <span class="button-label">{{ buttonLabel() }}</span>
        } @else {
          <app-icon class="button-icon" [iconCode]="buttonIcon()" />
          <span class="button-label">{{ buttonLabel() }}</span>
        }
      }
    </button>
  `,
})
export class Button {
  buttonColor = input<ButtonColor>('primary');
  buttonSize = input<ButtonSize>('md');
  buttonType = input<ButtonType>('button');

  buttonIcon = input.required<IconCode>();
  buttonIconOff = input<IconCode>('empty');
  buttonLabel = input.required<string>();
  buttonLabelOff = input<string>();
  className = input<string | undefined>();

  isActive = input<boolean>(false);
  isDisabled = input<boolean>(false);
  isToggle = input<boolean>(false);

  clicked = output<void>();
  toggled = output<boolean>();

  private internalActive = signal(false);
  private baseClass = signal(
    'inline-flex items-center justify-center rounded-md font-medium shadow-sm transition focus:outline-none focus-visible:ring-2 focus-visible:ring-offset-1',
  );

  private colorClass = computed(() => {
    switch (this.buttonColor()) {
      case 'primary':
        return 'bg-blue-600 text-white hover:bg-blue-800';
      case 'secondary':
        return 'bg-gray-400 text-gray-900 hover:bg-gray-200';
      case 'success':
        return 'bg-green-600 text-white hover:bg-green-800';
      case 'danger':
        return 'bg-red-600 text-white hover:bg-red-800';
      case 'warning':
        return 'bg-yellow-300 text-black hover:bg-yellow-500';
      case 'info':
        return 'bg-cyan-500 text-white hover:bg-cyan-600';
      case 'light':
        return 'bg-gray-100 text-gray-900 border border-gray-500 hover:bg-gray-300';
      case 'dark':
        return 'bg-gray-900 text-white hover:bg-gray-600';
      case 'plain':
        return 'bg-transparent dark:text-gray-100 text-gray-900 hover:bg-gray-400';
    }
  });

  private sizeClass = computed(() => {
    switch (this.buttonSize()) {
      case 'sm':
        return 'px-3 py-1 text-sm';
      case 'lg':
        return 'px-6 py-3 text-lg';
      default:
        return 'px-4 py-2 text-base';
    }
  });

  toggleActive = computed(() =>
    this.isActive() !== undefined ? this.isActive()! : this.internalActive(),
  );

  isToggleMode = computed(() => this.isToggle() || this.buttonType() === 'toggle');

  computedClass = computed(() =>
    [
      this.baseClass(),
      this.colorClass(),
      this.sizeClass(),
      this.className() ?? '',
      this.isDisabled() ? 'opacity-60 pointer-events-none' : '',
      this.isToggle() && this.isActive() ? 'ring-1 ring-gray-500' : '',
    ]
      .filter(Boolean)
      .join(' '),
  );

  handleClick() {
    if (this.isDisabled()) {
      return;
    }

    if (this.isToggleMode()) {
      if (this.isActive() == undefined) {
        this.internalActive.set(!this.internalActive());
      }
      this.toggled.emit(this.toggleActive());
    }

    this.clicked.emit();
  }
}
