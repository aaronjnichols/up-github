import { Component, signal } from '@angular/core';
import { DrawerItem } from '../drawer-item/drawer-item';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem],
  template: `
    @if (!drawerIsOpen()) {
      <button
        type="button"
        class="fixed top-4 left-4 bg-red-600 text-white rounded-full w-10 h-10 flex items-center justify-center focus:outline-none focus:ring-2 focus:ring-blue-400 opacity-60 hover:opacity-100"
        (click)="drawerIsOpen.set(true)"
        aria-label="Open drawer"
        [attr.aria-expanded]="drawerIsOpen()"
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
        (click)="drawerIsOpen.set(false)"
        aria-label="Drawer overlay"
      ></button>
      <div class="fixed left-0 top-0 h-full w-80 z-10 bg-gray-200" tabindex="0" aria-label="Drawer">
        <button
          type="button"
          class="absolute top-4 right-4 text-base-content hover:text-blue-600 focus:outline-none"
          (click)="drawerIsOpen.set(false)"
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
            <a href="/" class="text-xl text-black font-bold"> Atwell Unified Platform </a>
          </div>
          <ul class="menu p-0">
            <app-drawer-item
              href="https://employees.atwell-group.com"
              title="Employee Directory"
            ></app-drawer-item>
            <app-drawer-item
              href="https://projectmapper.atwell-group.com"
              title="Project Mapper"
            ></app-drawer-item>
            <app-drawer-item
              href="https://projectreview.atwell-group.com"
              title="Project Review"
            ></app-drawer-item>
            <app-drawer-item
              href="https://projectsummarysearch.atwell-group.com"
              title="Project Summary Search"
            ></app-drawer-item>
            <app-drawer-item href="https://PTO.atwell.com" title="PTO Dashboard"></app-drawer-item>
            <app-drawer-item
              href="https://purchases.atwell-group.com"
              title="Purchases"
            ></app-drawer-item>
            <app-drawer-item
              href="https://licensing.atwell-group.com"
              title="Vision Certification Map"
            ></app-drawer-item>
          </ul>
          <div
            class="mb-3 ms-3"
            style="position: fixed; left: 0; bottom: 0; width: 100%; text-align: start;"
          >
            <span class="text-xs text-gray-500"> Unified Platform </span>
          </div>
        </nav>
      </div>
    }
  `,
})
export class Drawer {
  drawerIsOpen = signal(false);
}
