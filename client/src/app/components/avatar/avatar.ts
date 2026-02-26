import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';

@Component({
  selector: 'app-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class:
      'relative inline-flex flex-shrink-0 items-center justify-center overflow-hidden rounded-full bg-base-300 transition-all',
    '[style.vertical-align]': "'middle'",
    '[style.width.px]': 'size()',
    '[style.height.px]': 'size()',
    '[style.min-width.px]': 'size()',
    '[style.min-height.px]': 'size()',
    '[class.bg-neutral]': '!displayPhoto()',
    '[class.text-neutral-content]': '!displayPhoto()',
  },
  template: `
    @if (displayPhoto()) {
      <img
        [src]="photoUrl()"
        [alt]="displayName()"
        (error)="onImageError()"
        class="absolute inset-0 block h-full w-full object-cover" />
    } @else {
      <span [style.font-size.px]="fontSize()" class="relative z-10 font-bold uppercase">
        {{ initials() }}
      </span>
    }
  `,
})
export class Avatar {
  /** URL of the user's photo */
  readonly photoUrl = input<string | null | undefined>(null);
  /** User's display name for initials and alt text */
  readonly displayName = input.required<string>();
  /** Size of the avatar in pixels */
  readonly size = input<number>(24);

  protected readonly imageFailed = signal(false);
  protected readonly displayPhoto = computed(() => !!this.photoUrl() && !this.imageFailed());
  protected readonly fontSize = computed(() => Math.max(8, this.size() * 0.4));
  protected readonly initials = computed(() => {
    const name = this.displayName();
    if (!name) return '';
    return name
      .split(' ')
      .filter((n) => n.length > 0)
      .map((n) => n[0])
      .slice(0, 2)
      .join('')
      .toUpperCase();
  });

  constructor() {
    effect(() => {
      this.photoUrl();
      this.imageFailed.set(false);
    });
  }

  protected onImageError(): void {
    this.imageFailed.set(true);
  }
}
