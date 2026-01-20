import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ADPIcon } from 'app/components/icon/icons/adp';
import { AdvisorIcon } from 'app/components/icon/icons/advisor';
import { BrandfolderIcon } from 'app/components/icon/icons/brandfolder';
import { ConcurIcon } from 'app/components/icon/icons/concur';
import { MaterialIconCodes } from 'app/components/icon/icons/material-icons';
import { PDQIcon } from 'app/components/icon/icons/pdq';
import { PinnacleSeriesIcon } from 'app/components/icon/icons/pinnacle-series';
import { PowerBIIcon } from 'app/components/icon/icons/power-bi';
import { VisionIcon } from 'app/components/icon/icons/vision';

export type IconCode = MaterialIconCodes | AppIcons;

const APP_ICONS = [
  'adp',
  'advisor',
  'brandfolder',
  'concur',
  'pdq',
  'pinnacle_series',
  'power-bi',
  'vision',
] as const;
export type AppIcons = (typeof APP_ICONS)[number];

@Component({
  selector: 'app-icon',
  imports: [
    ADPIcon,
    AdvisorIcon,
    BrandfolderIcon,
    ConcurIcon,
    PDQIcon,
    PinnacleSeriesIcon,
    PowerBIIcon,
    VisionIcon,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex items-center justify-center',
    '[style.min-width.px]': '24',
    '[style.min-height.px]': '24',
    '[style.max-width.px]': '24',
    '[style.max-height.px]': '24',
  },
  styles: `
    :host {
      flex-shrink: 0;
      overflow: hidden;
    }
    :host svg {
      display: block;
      width: 100%;
      height: 100%;
    }
    :host span {
      font-size: 24px;
      line-height: 1;
    }
  `,
  template: `@if (isAppIcon()) {
      @switch (iconCode()) {
        @case ('adp') {
          <app-icon-adp />
        }
        @case ('advisor') {
          <app-icon-advisor />
        }
        @case ('brandfolder') {
          <app-icon-brandfolder />
        }
        @case ('concur') {
          <app-icon-concur />
        }
        @case ('pdq') {
          <app-icon-pdq />
        }
        @case ('pinnacle_series') {
          <app-icon-pinnacle-series />
        }
        @case ('power-bi') {
          <app-icon-power-bi />
        }
        @case ('vision') {
          <app-icon-vision />
        }
      }
    } @else {
      <span class="material-symbols-outlined" [class]="class()">{{ iconCode() }}</span>
    }`,
})
export class Icon {
  /** The code for the icon to display. */
  readonly iconCode = input.required<IconCode>();
  /** Additional CSS classes to apply to the icon. */
  readonly class = input('');

  protected readonly isAppIcon = computed(() =>
    (APP_ICONS as readonly string[]).includes(this.iconCode()),
  );
}
