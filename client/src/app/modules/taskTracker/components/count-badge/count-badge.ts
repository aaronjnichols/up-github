import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-count-badge',
  imports: [CommonModule],
  template: `
    <span
      class="badge border-none badge-xs text-[10px] font-bold opacity-70 transition-opacity"
      [class]="additionalClasses()"
      [class.group-hover:opacity-100]="hoverEffect()">
      {{ count() }}
    </span>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CountBadge {
  /** The count to display in the badge */
  readonly count = input.required<number>();

  /** Additional CSS classes to apply to the badge */
  readonly additionalClasses = input<string>('');

  /** Whether to show a hover effect */
  readonly hoverEffect = input<boolean>(true);
}
