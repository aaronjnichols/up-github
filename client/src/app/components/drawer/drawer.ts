import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { DrawerItem } from 'app/components/drawer-item/drawer-item';
import { Icon } from 'app/components/icon/icon';
import { RolesService } from 'app/modules/roles/services';
import { RoleViewModel } from 'app/modules/roles/viewmodels';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { filter, map } from 'rxjs';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem, Icon, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
      .drawer-scroll {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.35) transparent;
      }
      .drawer-scroll::-webkit-scrollbar {
        width: 6px;
      }
      .drawer-scroll::-webkit-scrollbar-track {
        background: transparent;
      }
      .drawer-scroll::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.35);
        border-radius: 9999px;
      }
      .drawer-scroll::-webkit-scrollbar-thumb:hover {
        background-color: oklch(var(--bc) / 0.5);
      }
    `,
  ],
  template: `
    <div class="drawer">
      <input
        id="my-drawer"
        type="checkbox"
        class="drawer-toggle"
        [checked]="drawerOpen()"
        (change)="drawerOpen.set($event.target.checked)" />
      <div class="drawer-content">
        <div class="flex h-screen w-14 flex-col items-center border-r border-base-300 bg-base-100">
          <label
            id="drawer-toggle"
            title="Open Navigation Menu"
            for="my-drawer"
            class="btn my-4 btn-circle btn-ghost">
            <app-icon iconCode="menu" />
          </label>

          <div id="nav-items" class="drawer-scroll flex-1 overflow-x-hidden overflow-y-auto">
            @for (item of currentNavItems(); track item.id) {
              <app-drawer-item
                class="opacity-50 transition-opacity duration-150 hover:opacity-100"
                [class.opacity-100]="currentRoute()?.routeCode === item.routeCode"
                [showText]="false"
                [href]="item.externalURI === null ? item.routeCode : item.externalURI"
                [title]="item.name"
                [text]="''"
                [description]="item.description"
                [iconCode]="item.iconCode"
                [routeCode]="item.routeCode"
                [openInNewTab]="item.openInNewTab"
                [isBeta]="item.isBeta"
                (selected)="selected.emit($event)" />
            }
          </div>

          <div class="flex flex-col justify-center">
            <a
              id="notifications-link"
              routerLink="/notifications"
              title="View Notifications"
              class="btn btn-circle py-4 opacity-50 btn-ghost hover:opacity-100">
              <div class="indicator">
                @if (unreadCount() > 0) {
                  <span class="indicator-item badge badge-xs badge-primary">
                    {{ unreadCount() }}
                  </span>
                }
                <app-icon iconCode="notifications" />
              </div>
            </a>
            <a
              id="feedback-link"
              routerLink="/feedback"
              title="Give Feedback"
              class="btn btn-circle py-4 opacity-50 btn-ghost hover:opacity-100">
              <app-icon iconCode="chat" />
            </a>
            <button
              id="theme-toggle"
              type="button"
              title="Toggle Theme"
              class="btn mb-2 btn-circle py-4 opacity-50 btn-ghost hover:opacity-100"
              (click)="updateTheme(currentThemeIsDark() ? 'light' : 'dark')">
              <app-icon [iconCode]="currentThemeIsDark() ? 'light_mode' : 'dark_mode'" />
            </button>
          </div>
        </div>
      </div>

      <div class="drawer-side">
        <label for="my-drawer" aria-label="close sidebar" class="drawer-overlay"></label>
        <div class="menu min-h-full w-64 p-0 text-base-content">
          <div class="flex h-dvh flex-col bg-base-100">
            <a href="/" title="View Dashboard" class="flex h-16 items-center justify-center px-4">
              <img [src]="logoUrl()" alt="Atwell Family of Companies Logo" />
            </a>

            <div class="drawer-scroll flex-1 overflow-auto border-t border-atwell-gray">
              <div class="">
                @for (item of currentNavItems(); track item.id) {
                  <app-drawer-item
                    [showText]="true"
                    [href]="item.externalURI === null ? item.routeCode : item.externalURI"
                    [text]="item.name"
                    [description]="item.description"
                    [iconCode]="item.iconCode"
                    [routeCode]="item.routeCode"
                    [openInNewTab]="item.openInNewTab"
                    [isBeta]="item.isBeta"
                    (selected)="selected.emit($event); drawerOpen.set(false)" />
                }
              </div>
            </div>

            <div class="border-t border-atwell-gray p-3">
              <div class="flex flex-col gap-3">
                @if (isRoleUser()) {
                  <div class="dropdown dropdown-center dropdown-top w-full">
                    <button type="button" class="btn w-full btn-sm" aria-label="switch role">
                      Switch Role
                      <app-icon iconCode="expand_more" class="opacity-60" />
                    </button>
                    <ul
                      class="dropdown-content max-h-60 w-48 overflow-y-auto rounded-box border border-base-200 bg-base-100 p-2 shadow-2xl">
                      <li>
                        <button
                          type="button"
                          class="btn btn-block justify-start text-error btn-ghost btn-sm"
                          (click)="resetRole()">
                          <app-icon iconCode="restart_alt" />
                          Reset to Default
                        </button>
                      </li>
                      <div class="divider my-0"></div>
                      @for (role of roles(); track role.id) {
                        <li>
                          <button
                            type="button"
                            class="btn btn-block justify-start btn-ghost btn-sm"
                            (click)="switchRole(role)">
                            {{ role.name }}
                          </button>
                        </li>
                      }
                    </ul>
                  </div>
                }
                <button
                  type="button"
                  class="btn w-full btn-sm"
                  aria-label="view notifications"
                  routerLink="/notifications"
                  (click)="drawerOpen.set(false)">
                  <div class="indicator">
                    @if (unreadCount() > 0) {
                      <span class="indicator-item badge badge-sm badge-primary">
                        {{ unreadCount() }}
                      </span>
                    }
                    <app-icon iconCode="notifications" />
                  </div>
                  View Notifications
                </button>
                <button
                  type="button"
                  class="btn w-full btn-sm"
                  aria-label="give feedback"
                  routerLink="/feedback"
                  (click)="drawerOpen.set(false)">
                  <app-icon iconCode="chat" />
                  Give Feedback
                </button>
                <div class="dropdown dropdown-center dropdown-top w-full">
                  <button type="button" class="btn w-full btn-sm" aria-label="select theme">
                    Site Theme
                    <app-icon iconCode="expand_more" class="opacity-60" />
                  </button>
                  <ul
                    class="dropdown-content w-30 rounded-box border border-base-200 bg-base-100 p-3 shadow-2xl">
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-block justify-start btn-ghost btn-sm"
                        aria-label="Light"
                        (change)="updateTheme('light')" />
                    </li>
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-block justify-start btn-ghost btn-sm"
                        aria-label="Dark"
                        (change)="updateTheme('dark')" />
                    </li>
                  </ul>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class Drawer implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly notificationService = inject(InAppNotificationService);
  private readonly rolesService = inject(RolesService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly navItems = input<NavigationRouteViewModel[]>([]);
  readonly selected = output<string>();

  protected readonly unreadCount = this.notificationService.unreadCount;
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.url),
    ),
  );
  protected readonly activeNavItems = signal<NavigationRouteViewModel[] | null>(null);
  protected readonly currentNavItems = computed(() => {
    return this.activeNavItems() ?? this.navItems();
  });
  protected readonly currentRoute = computed<NavigationRouteViewModel | null>(() => {
    return this.navItems().find((x) => this.currentUrl()?.includes(x.routeCode)) ?? null;
  });
  protected readonly currentThemeIsDark = computed(() => {
    return this.themeSwitcher.selectedTheme() === 'dark';
  });
  protected readonly logoUrl = computed(() => {
    return this.themeSwitcher.selectedTheme() === 'dark'
      ? '/family-of-companies-icons-white-mini.png'
      : '/family-of-companies-icons-black-mini.png';
  });
  protected readonly isRoleUser = signal<boolean>(false);
  protected readonly roles = signal<RoleViewModel[]>([]);

  ngOnInit() {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        if (user.claims.includes('ROLE_USER')) {
          this.isRoleUser.set(true);
          this.rolesService.getRoles().subscribe({
            next: (roles) => {
              this.roles.set(roles);
            },
          });
        }
      },
    });
  }

  updateTheme(themeName: 'light' | 'dark'): void {
    this.themeSwitcher.setTheme(themeName);
    (document.activeElement as HTMLElement)?.blur();
  }

  switchRole(role: RoleViewModel) {
    this.activeNavItems.set(role.navigationRoutes);
    this.drawerOpen.set(false);
  }

  resetRole() {
    this.activeNavItems.set(null);
    this.drawerOpen.set(false);
  }
}
