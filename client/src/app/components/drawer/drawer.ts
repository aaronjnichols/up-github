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
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { filter, map } from 'rxjs';

@Component({
  selector: 'app-drawer',
  imports: [DrawerItem, Icon, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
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
        <div class="w-14 h-screen flex flex-col items-center border-r border-base-300 bg-base-100">
          <label
            id="drawer-toggle"
            title="Open Navigation Menu"
            for="my-drawer"
            class="btn btn-circle btn-ghost my-4"
          >
            <app-icon iconCode="menu" />
          </label>

          <div id="nav-items" class="flex-1 overflow-y-auto overflow-x-hidden">
            @for (item of currentNavItems(); track item.id) {
              <app-drawer-item
                class="opacity-50 hover:opacity-100 transition-opacity duration-150"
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
                (selected)="selected.emit($event)"
              />
            }
          </div>

          <div class="flex flex-col justify-center">
            <a
              id="feedback-link"
              routerLink="/feedback"
              title="Give Feedback"
              class="btn btn-circle btn-ghost py-4 opacity-50 hover:opacity-100"
            >
              <app-icon iconCode="chat" />
            </a>
            <button
              id="theme-toggle"
              type="button"
              title="Toggle Theme"
              class="btn btn-circle btn-ghost py-4 opacity-50 hover:opacity-100"
              (click)="updateTheme(currentThemeIsDark() ? 'light' : 'dark')"
            >
              <app-icon [iconCode]="currentThemeIsDark() ? 'light_mode' : 'dark_mode'" />
            </button>
          </div>
        </div>
      </div>

      <div class="drawer-side">
        <label for="my-drawer" aria-label="close sidebar" class="drawer-overlay"></label>
        <div class="menu text-base-content min-h-full w-64 p-0">
          <div class="h-dvh flex flex-col bg-base-100">
            <a href="/" title="View Dashboard" class="h-16 flex items-center justify-center px-4">
              <img [src]="logoUrl()" alt="Atwell Family of Companies Logo" />
            </a>

            <div class="overflow-auto flex-1 border-t border-atwell-gray">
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
                    (selected)="selected.emit($event); drawerOpen.set(false)"
                  />
                }
              </div>
            </div>

            <div class="p-3 border-t border-atwell-gray">
              <div class="flex flex-col gap-3">
                @if (isRoleUser()) {
                  <div class="dropdown dropdown-top dropdown-center w-full">
                    <button type="button" class="btn btn-sm w-full" aria-label="switch role">
                      Switch Role
                      <app-icon iconCode="expand_more" class="opacity-60" />
                    </button>
                    <ul class="dropdown-content bg-base-300 rounded-box w-48 p-2 shadow-2xl max-h-60 overflow-y-auto">
                      <li>
                        <button 
                          type="button" 
                          class="btn btn-sm btn-block btn-ghost justify-start text-error"
                          (click)="resetRole()"
                        >
                          <app-icon iconCode="restart_alt" />
                          Reset to Default
                        </button>
                      </li>
                      <div class="divider my-0"></div>
                      @for (role of roles(); track role.id) {
                        <li>
                          <button 
                            type="button" 
                            class="btn btn-sm btn-block btn-ghost justify-start"
                            (click)="switchRole(role)"
                          >
                            {{ role.name }}
                          </button>
                        </li>
                      }
                    </ul>
                  </div>
                }
                <button
                  type="button"
                  class="btn btn-sm w-full"
                  aria-label="give feedback"
                  routerLink="/feedback"
                  (click)="drawerOpen.set(false)"
                >
                  <app-icon iconCode="chat" />
                  Give Feedback
                </button>
                <div class="dropdown dropdown-top dropdown-center w-full">
                  <button type="button" class="btn btn-sm w-full" aria-label="select theme">
                    Site Theme
                    <app-icon iconCode="expand_more" class="opacity-60" />
                  </button>
                  <ul class="dropdown-content bg-base-300 rounded-box w-30 p-3 shadow-2xl">
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-sm btn-block btn-ghost justify-start"
                        aria-label="Light"
                        (change)="updateTheme('light')"
                      />
                    </li>
                    <li>
                      <input
                        type="radio"
                        name="theme-dropdown"
                        class="theme-controller btn btn-sm btn-block btn-ghost justify-start"
                        aria-label="Dark"
                        (change)="updateTheme('dark')"
                      />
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
  private readonly rolesService = inject(RolesService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly navItems = input<NavigationRouteViewModel[]>([]);
  readonly selected = output<string>();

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
            }
          });
        }
      }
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
