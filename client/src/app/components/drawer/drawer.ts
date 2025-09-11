import { Component, inject, input, model, output } from '@angular/core';
import { ThemeService } from '../../services/theme-service';
import { Button } from '../button/button';
import { DrawerItem } from '../drawer-item/drawer-item';
import { IconCode } from '../icon/icon';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem, Button],
  template: `
    <div
      class="flex flex-col items-center w-16 h-full overflow-hidden max-h-screen overflow-y-auto scrollarea
      text-gray-900 bg-gray-200 dark:text-gray-200 dark:bg-gray-900 rounded-lg border-1 border-gray-500 transition-all duration-300
      "
      [class.overflow-y-hidden]="!isOpen()"
      [class.w-64]="isOpen()"
      [class.w-16]="!isOpen()"
      (mouseenter)="open()"
      (mouseleave)="close()"
    >
      <div>
        @if (isOpen()) {
          <a href="/">
            <img src="/ATWELL-Logo-Color.svg" alt="Atwell Logo" class="w-60 h-12 mt-4 mb-2 ms-4" />
          </a>
        } @else {
          <a href="/">
            <img src="/atwell-logo.png" alt="Atwell Logo" class="w-12 h-12 mt-4 mb-2 ms-1" />
          </a>
        }
        <div class="flex flex-col items-center mt-3 border-t border-gray-500">
          <ul class="menu p-0">
            @for (item of navItems(); track item.href) {
              <app-drawer-item
                [href]="item.href"
                [title]="isOpen() ? item.title : ''"
                [iconCode]="item.iconCode"
                [open]="isOpen()"
                (selected)="selectedIframe.emit($event)"
              />
            }
          </ul>
        </div>

        @if (isOpen()) {
          <div class="mt-5 w-full px-3 flex flex-col items-center">
            <div class="w-full flex items-center justify-center">
              <app-button
                buttonType="toggle"
                [buttonColor]="theme.isDark() ? 'dark' : 'light'"
                buttonSize="sm"
                [isToggle]="true"
                [isActive]="theme.isDark()"
                (clicked)="toggleTheme()"
                [className]=""
                buttonLabel="Dark Mode"
                buttonLabelOff="Light Mode"
                buttonIcon="dark_mode"
                buttonIconOff="light_mode"
              >
              </app-button>
            </div>

            <span class="text-xs flex items-center justify-center w-64 h-16">
              Atwell Unified Platform</span
            >
          </div>
        }
      </div>
    </div>
  `,
  styles: `
    :host {
      --sb-track: oklch(87.2% 0.01 258.338); /* bg-gray-300 */
      --sb-thumb: oklch(55.1% 0.027 264.364); /* bg-gray-500 */
      --sb-thumb-hover: oklch(37.3% 0.034 259.733); /* bg-gray-700 */
    }

    :host-context(.dark) {
      --sb-track: oklch(37.3% 0.034 259.733); /* bg-gray-700 */
      --sb-thumb: oklch(55.1% 0.027 264.364); /* bg-gray-500 */
      --sb-thumb-hover: oklch(92.8% 0.006 264.531); /* bg-gray-200 */
    }

    .scrollarea {
      scrollbar-gutter: stable both-edges;
    }

    .scrollarea::-webkit-scrollbar {
      width: 10px;
    }

    .scrollarea::-webkit-scrollbar-track {
      background-color: var(--sb-track);
      border-radius: 100px;
    }

    .scrollarea::-webkit-scrollbar-thumb {
      background-color: var(--sb-thumb);
      border-radius: 100px;
      border: 2px solid var(--sb-track);
    }

    .scrollarea:hover::-webkit-scrollbar-thumb {
      background-color: var(--sb-thumb-hover);
    }

    .scrollarea::-webkit-scrollbar-track-piece:start {
      background-color: var(--sb-track);
      border-radius: 100px;
    }

    .scrollarea::-webkit-scrollbar-track-piece:end {
      background-color: var(--sb-track);
      border-radius: 100px;
    }
  `,
})
export class Drawer {
  theme = inject(ThemeService);
  navItems = input<{ title: string; href: string; iconCode: IconCode }[]>([]);

  selectedIframe = output<string>();
  closed = output<void>();
  opened = output<void>();

  isOpen = model(false);

  constructor() {
    this.theme.setDark(
      localStorage['theme'] === 'dark'
        ? true
        : localStorage['theme'] === 'light'
          ? false
          : window.matchMedia?.('(prefers-color-scheme: dark)')?.matches,
    );
  }

  close() {
    this.isOpen.set(false);
    this.closed.emit();
  }

  open() {
    this.isOpen.set(true);
    this.opened.emit();
  }

  toggleTheme() {
    const current = this.theme.isDark?.() ?? false;
    this.theme.setDark?.(!current);
  }
}
