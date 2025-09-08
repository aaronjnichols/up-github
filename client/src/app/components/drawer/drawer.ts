import { Component, input, model, output } from '@angular/core';
import { DrawerItem } from '../drawer-item/drawer-item';
import { IconCode } from '../icon/icon';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem],
  template: `
    <div
      class="flex flex-col items-center w-16 h-full max-h-screen overflow-hidden overflow-y-auto rounded-lg text-gray-400 bg-slate-900"
      [class.w-64]="isOpen()"
      [class.w-16]="!isOpen()"
      (mouseenter)="open()"
      (mouseleave)="close()"
    >
      @if (isOpen()) {
        <a href="/">
          <img src="/ATWELL-Logo-Color.svg" alt="Atwell Logo" class="w-60 h-12 mt-4 mb-2" />
        </a>
      } @else {
        <a href="/">
          <img src="/atwell-logo.png" alt="Atwell Logo" class="w-12 h-12 mt-4 mb-2" />
        </a>
      }
      <div class="flex flex-col items-center mt-3 border-t border-gray-700">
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
        <span class="text-xs flex items-center justify-center w-64 h-16 mt-auto text-gray-400">
          Atwell Unified Platform
        </span>
      }
    </div>
  `,
})
export class Drawer {
  navItems = input<{ title: string; href: string; iconCode: IconCode }[]>([]);
  selectedIframe = output<string>();

  isOpen = model(false);
  closed = output<void>();
  opened = output<void>();

  close() {
    this.isOpen.set(false);
    this.closed.emit();
  }

  open() {
    this.isOpen.set(true);
    this.opened.emit();
  }
}
