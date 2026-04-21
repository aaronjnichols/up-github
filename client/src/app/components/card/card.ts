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
      [class.border]="bordered() && type() !== 'ghost'"
      [class.border-base-300]="bordered() && type() !== 'ghost'"
      [class.card-side]="side()"
      [class.glass]="glass()"
      [class.image-full]="imageFull()"
      [class.card-sm]="compact() && !size()"
      [class.border-none]="type() === 'ghost'"
      [class.shadow-none]="type() === 'ghost'"
      [class.border-solid]="borderStyle() === 'solid'"
      [class.border-dashed]="borderStyle() === 'dashed' || dashed()"
      [class.border-dotted]="borderStyle() === 'dotted'"
      [class]="combinedClasses()"
      [style.background-color]="backgroundStyle()"
      [style.color]="textStyle()"
      [style.border-color]="borderColorStyle()">
      <ng-content select="figure" />

      <div class="card-body min-h-0" [class]="bodyClasses()">
        @if (title()) {
          <h2 class="card-title">{{ title() }}</h2>
        }
        <ng-content />
      </div>
    </div>
  `,
  host: {
    '[attr.title]': 'null',
  },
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

  /** Background color (Tailwind class or hex color). */
  readonly backgroundColor = input<string | undefined>();

  /** Text color (Tailwind class or hex color). */
  readonly textColor = input<string | undefined>();

  /** Border color (Tailwind class or hex color). */
  readonly borderColor = input<string | undefined>();

  /** Border style (solid, dashed, dotted). */
  readonly borderStyle = input<string | undefined>('solid');

  /** Additional CSS classes to apply to the card container. */
  readonly classes = input<string>('');

  /** Additional CSS classes to apply to the card body. */
  readonly bodyClasses = input<string>('');

  protected readonly backgroundStyle = computed(() => {
    const bg = this.backgroundColor();
    return bg && !bg.startsWith('bg-') ? bg : '';
  });

  protected readonly textStyle = computed(() => {
    const text = this.textColor();
    return text && !text.startsWith('text-') ? text : '';
  });

  protected readonly borderColorStyle = computed(() => {
    const border = this.borderColor();
    return border && !border.startsWith('border-') ? border : '';
  });

  protected readonly sizeClass = computed(() => {
    const s = this.size();
    return s ? `card-${s}` : '';
  });

  protected readonly combinedClasses = computed(() => {
    const cls = [this.sizeClass(), this.classes()];

    const bg = this.backgroundColor();
    if (bg?.startsWith('bg-')) {
      cls.push(bg);
    }

    const text = this.textColor();
    if (text?.startsWith('text-')) {
      cls.push(text);
    }

    const border = this.borderColor();
    if (border?.startsWith('border-')) {
      cls.push(border);
    }

    if (this.type() === 'default' && !this.classes().includes('bg-') && !bg?.startsWith('bg-')) {
      cls.push('bg-base-100');
    }
    if (this.type() === 'ghost' || this.type() === 'outlined') {
      cls.push('bg-transparent');
    }
    return cls.filter(Boolean).join(' ');
  });
}
