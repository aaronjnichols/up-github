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
import { GreenhouseIcon } from './icons/greenhouse';
import { SharefileIcon } from './icons/sharefile';

export type IconCode = MaterialIconCodes | AppIcons;

const APP_ICONS = [
  'adp',
  'advisor',
  'brandfolder',
  'concur',
  'greenhouse',
  'pdq',
  'pinnacle_series',
  'power-bi',
  'sharefile',
  'vision',
] as const;
export type AppIcons = (typeof APP_ICONS)[number];

@Component({
  selector: 'app-icon',
  standalone: true,
  imports: [
    ADPIcon,
    AdvisorIcon,
    BrandfolderIcon,
    ConcurIcon,
    PDQIcon,
    PinnacleSeriesIcon,
    PowerBIIcon,
    VisionIcon,
    SharefileIcon,
    GreenhouseIcon,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[style.width.px]': 'size()',
    '[style.height.px]': 'size()',
    '[style.min-width.px]': 'size()',
    '[style.min-height.px]': 'size()',
    '[style.max-width.px]': 'size()',
    '[style.max-height.px]': 'size()',
    '[style.flex-shrink]': '0',
    '[style.overflow]': "'hidden'",
    '[style.display]': "'inline-block'",
    '[style.vertical-align]': "'middle'",
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      vertical-align: middle;
    }
    :host svg {
      display: block;
      width: 100%;
      height: 100%;
    }
    :host span {
      font-family: 'Material Symbols Outlined';
      line-height: 1;
      display: block;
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
        @case ('greenhouse') {
          <app-icon-greenhouse />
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
        @case ('sharefile') {
          <app-icon-sharefile />
        }
        @case ('vision') {
          <app-icon-vision />
        }
      }
    } @else {
      <span class="material-symbols-outlined" [style.font-size.px]="size()">{{ iconCode() }}</span>
    }`,
})
export class Icon {
  /** The code for the icon to display. */
  readonly iconCode = input<IconCode | null>(null);
  /** Additional CSS classes to apply to the icon. */
  readonly class = input('');
  /** The size of the icon in pixels. */
  readonly size = input(24);

  protected readonly isAppIcon = computed(() => {
    const code = this.iconCode();
    return code !== null && (APP_ICONS as readonly string[]).includes(code);
  });
}
