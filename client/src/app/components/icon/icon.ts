import { NgComponentOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MaterialIconCodes } from './icons/material-icons';
import { VisionIcon } from './icons/vision';

export type IconCode = MaterialIconCodes | AppIcons;

const APP_ICONS = ['vision'] as const;

export type AppIcons = (typeof APP_ICONS)[number];

@Component({
  selector: 'app-icon',
  imports: [NgComponentOutlet],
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
      case 'vision':
        return VisionIcon;
    }
    return null;
  }
}
