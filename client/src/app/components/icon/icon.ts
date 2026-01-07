import { NgComponentOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ADPIcon } from 'app/components/icon/icons/adp';
import { AdvisorIcon } from 'app/components/icon/icons/advisor';
import { BrandfolderIcon } from 'app/components/icon/icons/brandfolder';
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
  'pdq',
  'pinnacle_series',
  'power-bi',
  'vision',
] as const;
export type AppIcons = (typeof APP_ICONS)[number];

@Component({
  selector: 'app-icon',
  imports: [NgComponentOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex' },
  template: `@if (isAppIcon()) {
      <ng-container *ngComponentOutlet="getAppIcon()" />
    } @else {
      <span class="material-symbols-outlined" [class]="class()">{{ iconCode() }}</span>
    }`,
})
export class Icon {
  iconCode = input.required<IconCode>();
  class = input('');

  isAppIcon = computed(() => {
    return !!APP_ICONS.find((x) => x === this.iconCode());
  });

  getAppIcon() {
    switch (this.iconCode()) {
      case 'adp':
        return ADPIcon;
      case 'advisor':
        return AdvisorIcon;
      case 'brandfolder':
        return BrandfolderIcon;
      case 'pdq':
        return PDQIcon;
      case 'pinnacle_series':
        return PinnacleSeriesIcon;
      case 'power-bi':
        return PowerBIIcon;
      case 'vision':
        return VisionIcon;
    }
    return null;
  }
}
