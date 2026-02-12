import { ChangeDetectionStrategy, Component, model } from '@angular/core';
import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-theme-toggle',
  imports: [Icon],
  template: `
    <button
      type="button"
      (click)="toggle()"
      class="btn gap-2 btn-ghost btn-sm"
      [title]="isDark() ? 'Switch to light mode' : 'Switch to dark mode'">
      @if (isDark()) {
        <app-icon iconCode="light_mode" />
        <span class="text-xs">Light Mode</span>
      } @else {
        <app-icon iconCode="dark_mode" />
        <span class="text-xs">Dark Mode</span>
      }
    </button>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ThemeToggleComponent {
  readonly isDark = model.required<boolean>();

  protected toggle(): void {
    this.isDark.update((v) => !v);
  }
}
