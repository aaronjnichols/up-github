import { Component, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import { UserNavItemViewModel } from '../../services/current-user/viewmodels/user-nav-items-viewmodel';
import { DrawerItem } from '../drawer-item/drawer-item';
import { Icon } from '../icon/icon';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem, Icon],
  template: `
    <div class="drawer">
      <input
        id="my-drawer"
        type="checkbox"
        class="drawer-toggle"
        [checked]="drawerOpen()"
        (change)="drawerOpen.set($event.target.checked)"
      />
      <div class="drawer-content">
        <div class="w-14 h-screen flex flex-col items-center border-r border-neutral bg-base-100">
          <label title="Open Navigation Menu" for="my-drawer" class="btn btn-circle btn-ghost my-4">
            <app-icon iconCode="menu" />
          </label>

          <div class="flex-1 overflow-y-auto overflow-x-hidden">
            @for (item of navItems(); track item.code) {
              <app-drawer-item
                class="opacity-50 hover:opacity-100 transition-opacity duration-150"
                [class.opacity-100]="currentRoute()?.code === item.code"
                [href]="item.code"
                [title]="item.name"
                [text]="''"
                [iconCode]="item.iconCode"
                [code]="item.code"
                (selected)="selected.emit($event)"
              />
            }
          </div>
        </div>
      </div>

      <div class="drawer-side">
        <label for="my-drawer" aria-label="close sidebar" class="drawer-overlay"></label>
        <div class="menu text-base-content min-h-full w-64 p-0">
          <div class="h-dvh flex flex-col bg-base-100">
            <a href="/" title="View Dashboard">
              <img src="/ATWELL-Logo-Color.svg" alt="Atwell Logo" class="w-60 h-12 mt-4 mb-2" />
            </a>

            <div class="overflow-auto flex-1 border-t border-base-300">
              <div class="">
                @for (item of navItems(); track item.code) {
                  <app-drawer-item
                    [href]="item.code"
                    [text]="item.name"
                    [iconCode]="item.iconCode"
                    [code]="item.code"
                    (selected)="selected.emit($event); drawerOpen.set(false)"
                  />
                }
              </div>
            </div>

            <div class="p-3 border-t border-base-300">
              <div class="flex flex-col gap-3">
                <div class="dropdown dropdown-top w-full">
                  <button
                    type="button"
                    class="btn btn-secondary btn-sm w-full"
                    aria-label="select theme"
                  >
                    Site Theme
                    <svg
                      width="12px"
                      height="12px"
                      class="inline-block h-2 w-2 fill-current opacity-60"
                      xmlns="http://www.w3.org/2000/svg"
                      viewBox="0 0 2048 2048"
                    >
                      <path d="M1799 349l242 241-1017 1017L7 590l242-241 775 775 775-775z"></path>
                    </svg>
                  </button>
                  <ul class="dropdown-content bg-base-300 rounded-box w-30 p-3 shadow-2xl">
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-sm btn-block btn-ghost justify-start"
                        aria-label="Light"
                        (change)="updateTheme('corporate')"
                      />
                    </li>
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-sm btn-block btn-ghost justify-start"
                        aria-label="Dark"
                        (change)="updateTheme('business')"
                      />
                    </li>
                  </ul>
                </div>

                <span class="text-xs text-center">Atwell Unified Platform</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class Drawer {
  private readonly router = inject(Router);

  readonly navItems = input<UserNavItemViewModel[]>([]);
  readonly selected = output<string>();

  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.url),
    ),
  );
  protected readonly currentRoute = computed<UserNavItemViewModel | null>(() => {
    return this.navItems().find((x) => this.currentUrl()?.includes(x.code)) ?? null;
  });

  updateTheme(themeName: string): void {
    document.documentElement.setAttribute('data-theme', themeName);
    localStorage.setItem('data-theme', themeName);
    (document.activeElement as HTMLElement)?.blur();
  }
}
