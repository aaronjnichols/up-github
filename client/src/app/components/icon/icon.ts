import { NgComponentOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MaterialIconCodes } from './icons/material-icons';
import { VisionIcon } from './icons/vision';

export type IconCode = MaterialIconCodes | AppIcons;

const APP_ICONS = ['vision', 'empty'] as const;

export type AppIcons = (typeof APP_ICONS)[number];

@Component({
  selector: 'app-icon',
  imports: [NgComponentOutlet],
  template: `@if (isAppIcon()) {
      <ng-container *ngComponentOutlet="getAppIcon()" />
    } @else {
      <span class="material-symbols-outlined">{{ iconCode() }}</span>
    }`,
})
export class Icon {
  iconCode = input.required<IconCode>();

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
