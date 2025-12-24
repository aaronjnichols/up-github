import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-card',
  template: `
    <div
      class="relative flex flex-col rounded-lg border border-base-300/60 bg-base-300/60 shadow-lg transition-shadow"
      [class]="computedClasses()"
      [class.bg-transparent]="type() === 'ghost' || type() === 'outlined'"
      [class.border-transparent]="type() === 'ghost'">
      @if (title()) {
        <div class="flex border-b-2 border-base-300 px-6 py-2">
          <h3 class="text-lg font-semibold">{{ title() }}</h3>
        </div>
      }
      <div class="flex-1 px-6 py-2">
        <ng-content />
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Card {
  readonly title = input<string>();
  readonly type = input<'default' | 'ghost' | 'outlined'>('default');
  classes = input<string>('');

  computedClasses = computed(() => {
    const classes = new Set<string>(this.classes().split(' '));
    return Array.from(classes).join(' ');
  });
}
