import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type CardSize = 'xs' | 'sm' | 'md' | 'lg' | 'xl';
export type CardType = 'default' | 'ghost' | 'outlined';

@Component({
  selector: 'app-card',
  template: `
    <div
      class="card transition-all duration-300"
      [class.shadow-sm]="shadowed()"
      [class.hover:shadow-md]="hoverable()"
      [class.card-border]="bordered()"
      [class.card-dash]="dashed()"
      [class.card-side]="side()"
      [class.glass]="glass()"
      [class.image-full]="imageFull()"
      [class.card-sm]="compact() && !size()"
      [class.border-none]="type() === 'ghost'"
      [class.shadow-none]="type() === 'ghost'"
      [class]="combinedClasses()">
      <ng-content select="figure" />

      <div class="card-body" [class]="bodyClasses()">
        @if (title()) {
          <h2 class="card-title">{{ title() }}</h2>
        }
        <ng-content />
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Card {
  /** The title of the card. */
  readonly title = input<string | undefined>();

  /** Whether the card has a border. */
  readonly bordered = input<boolean>(true);

  /** Whether the card has a dashed border. */
  readonly dashed = input<boolean>(false);

  /** Whether the card content is arranged horizontally. */
  readonly side = input<boolean>(false);

  /** Whether the card has a glass effect. */
  readonly glass = input<boolean>(false);

  /** Whether the image covers the full card background. */
  readonly imageFull = input<boolean>(false);

  /** The size of the card. */
  readonly size = input<CardSize | undefined>();

  /** Whether the card is compact (legacy support, maps to card-sm). */
  readonly compact = input<boolean>(false);

  /** The visual variant of the card. */
  readonly type = input<CardType>('default');

  /** Whether the card should have a shadow. Defaults to true. */
  readonly shadowed = input<boolean>(true);

  /** Whether the card should have a hover effect. Defaults to true. */
  readonly hoverable = input<boolean>(true);

  /** Additional CSS classes to apply to the card container. */
  readonly classes = input<string>('');

  /** Additional CSS classes to apply to the card body. */
  readonly bodyClasses = input<string>('');

  protected readonly sizeClass = computed(() => {
    const s = this.size();
    return s ? `card-${s}` : '';
  });

  protected readonly combinedClasses = computed(() => {
    const cls = [this.sizeClass(), this.classes()];
    if (this.type() === 'default' && !this.classes().includes('bg-')) {
      cls.push('bg-base-100');
    }
    if (this.type() === 'ghost' || this.type() === 'outlined') {
      cls.push('bg-transparent');
    }
    return cls.filter(Boolean).join(' ');
  });
}
