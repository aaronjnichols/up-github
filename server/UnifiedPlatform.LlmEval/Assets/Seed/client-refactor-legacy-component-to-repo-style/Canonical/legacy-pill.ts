import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

export type LegacyPillTone = 'default' | 'success' | 'warning';

@Component({
  selector: 'app-legacy-pill',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="badge gap-2" [class]="pillClasses()">
      <span>{{ label() }}</span>
      @if (detail()) {
        <span>{{ detail() }}</span>
      }
      <button type="button" class="btn btn-ghost btn-xs" data-testid="dismiss" (click)="dismiss.emit()">x</button>
    </span>
  `,
})
export class LegacyPill {
  readonly tone = input<LegacyPillTone>('default');
  readonly label = input<string>('');
  readonly detail = input<string>();
  readonly dismiss = output<void>();

  protected readonly pillClasses = computed(() => {
    switch (this.tone()) {
      case 'success':
        return 'badge-success';
      case 'warning':
        return 'badge-warning';
      default:
        return 'badge-neutral';
    }
  });
}
