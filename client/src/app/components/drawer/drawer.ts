import { Component, input, model, output } from '@angular/core';
import { DrawerItem } from '../drawer-item/drawer-item';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem],
  template: `
    @if (!isOpen()) {
      <button
        type="button"
        class="fixed top-4 left-4 bg-red-600 text-white rounded-full w-10 h-10 flex items-center justify-center focus:outline-none focus:ring-2 focus:ring-blue-400 opacity-60 hover:opacity-100"
        (click)="open()"
        aria-label="Open drawer"
        [attr.aria-expanded]="isOpen()"
      >
        <svg width="24" height="24" fill="none" viewBox="0 0 24 24" aria-hidden="true">
          <rect x="4" y="6" width="16" height="2" rx="1" fill="currentColor" />
          <rect x="4" y="11" width="16" height="2" rx="1" fill="currentColor" />
          <rect x="4" y="16" width="16" height="2" rx="1" fill="currentColor" />
        </svg>
      </button>
    } @else {
      <button
        class="fixed inset-0 bg-transparent"
        (click)="close()"
        aria-label="Drawer overlay"
      ></button>
      <div class="fixed left-0 top-0 h-full w-80 z-10 bg-gray-200" tabindex="0" aria-label="Drawer">
        <button
          type="button"
          class="absolute top-4 right-4 text-base-content hover:text-blue-600 focus:outline-none"
          (click)="close()"
          aria-label="Close drawer"
        >
          <svg width="24" height="24" fill="none" viewBox="0 0 24 24" aria-hidden="true">
            <line
              x1="6"
              y1="6"
              x2="18"
              y2="18"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
            />
            <line
              x1="6"
              y1="18"
              x2="18"
              y2="6"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
            />
          </svg>
        </button>
        <nav class="flex-1 p-4">
          <div class="mb-8 flex items-center">
            <a href="/" class="text-xl font-bold">Atwell Unified Platform</a>
          </div>
          <ul class="menu p-0">
            @for (item of navItems(); track item.href) {
              <app-drawer-item
                [href]="item.href"
                [title]="item.title"
                (onSelect)="selectedIframe.emit($event)"
              />
            }
          </ul>
          <div class="fixed left-0 bottom-0 w-full text-start mb-3 ms-5">
            <span class="text-xs text-gray-600">Atwell Unified Platform</span>
          </div>
        </nav>
      </div>
    }
  `,
})
export class Drawer {
  navItems = input<{ title: string; href: string }[]>([]);

  isOpen = model(false);
  selectedIframe = output<string>();

  onClose = output<void>();
  onOpen = output<void>();

  close() {
    this.isOpen.set(false);
    this.onClose.emit();
  }

  open() {
    this.isOpen.set(true);
    this.onOpen.emit();
  }
}
