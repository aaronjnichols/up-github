import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Route, Router, RouterLink, RouterOutlet } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { ProjectManagerSelectorComponent } from 'app/modules/projectReview/components/project-manager-selector/project-manager-selector';
import { projectReviewRoutes } from 'app/modules/projectReview/project-review.routes';
import { Store } from 'app/modules/projectReview/services/store';
import { Employee } from 'app/modules/projectReview/viewmodels/employee';
import { filter, map } from 'rxjs/operators';

type NavLink = {
  title: string;
  routerLink: string;
};

@Component({
  selector: 'app-project-review-index',
  imports: [
    Button,
    FormsModule,
    Icon,
    NavBar,
    PageComponent,
    ProjectManagerSelectorComponent,
    RouterLink,
    RouterOutlet,
  ],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar
        [pageTitle]="'Project Review - ' + pageTitle()"
        [showFeedback]="true"
        [showHelp]="true" />
    </ng-template>
    <div class="flex h-full min-h-0">
      <nav
        class="flex flex-col border-r border-base-300 bg-base-100 transition-all duration-300"
        [class.w-60]="menuExpanded()"
        [class.w-12]="!menuExpanded()">
        <div class="flex shrink-0 items-center justify-between p-2">
          <h5 class="text-base font-semibold" [class.hidden]="!menuExpanded()">
            Project Review Controls
          </h5>
          <button
            type="button"
            (click)="menuExpanded.set(!menuExpanded())"
            class="btn btn-circle btn-ghost btn-sm"
            [title]="menuExpanded() ? 'Collapse menu' : 'Expand menu'">
            <app-icon [iconCode]="menuExpanded() ? 'chevron_left' : 'chevron_right'" />
          </button>
        </div>
        <div [class.hidden]="!menuExpanded()">
          <div class="flex shrink-0 flex-col items-center gap-2 border-b border-base-300 p-3">
            <app-project-manager-selector
              (projectManagerSelected)="updateProjectManager($event)"
              class="mb-4 w-56" />
            <input
              [ngModel]="currentEmployee()"
              (ngModelChange)="currentEmployee.set($event)"
              placeholder="Employee Number"
              class="w-56 rounded border p-2" />
            <app-button
              (click)="updateEmployeeNumber()"
              text="Set Employee Number"
              classes="w-56 mb-4" />
            <input
              [ngModel]="pmNumber()"
              (ngModelChange)="pmNumber.set($event)"
              placeholder="PM Number"
              class="w-56 rounded border p-2" />
            <app-button
              (click)="updateProjectManagerNumber()"
              text="Set PM Number"
              classes="w-56 mb-4" />
          </div>
          <div class="flex shrink-0 items-center p-2">
            <h5 class="text-base font-semibold underline">Project Review Navigation</h5>
          </div>
          <ul class="flex-1 space-y-1 overflow-y-auto p-2">
            @for (link of navLinks; track link.routerLink) {
              <li>
                <div class="flex items-center">
                  <app-icon
                    [iconCode]="
                      link.title === 'AR AGING' ||
                      link.title === 'AR COLLECTIONS' ||
                      link.title === 'OUTSTANDING AR'
                        ? 'history'
                        : link.title === 'CHARGEABILITY'
                          ? 'universal_currency_alt'
                          : 'foundation'
                    "></app-icon>
                  <a
                    [routerLink]="link.routerLink"
                    routerLinkActive="bg-base-200"
                    [class.disabled]="!menuExpanded()"
                    class="flex items-center gap-2 rounded px-3 py-2 text-base text-info hover:bg-base-200"
                    [title]="link.title">
                    <span>{{ link.title }}</span>
                  </a>
                </div>
              </li>
            }
          </ul>
        </div>
      </nav>
      <div class="w-full">
        <router-outlet />
      </div>
    </div>
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectReviewIndex {
  private readonly router = inject(Router);
  private readonly store = inject(Store);
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);
  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  protected readonly pageTitle = computed(() => {
    const url = this.currentUrl();
    const currentLink = this.navLinks.find((link) => url.includes(link.routerLink));
    return currentLink ? currentLink.title : 'Project Review';
  });

  menuExpanded = signal(true);
  pmNumber = signal('');
  currentEmployee = signal('');

  protected updateProjectManager(pm: Employee): void {
    this.store.setPmNumber(pm.employeeNumber);
    this.pmNumber.set(pm.employeeNumber);
  }

  protected updateProjectManagerNumber(): void {
    this.store.setPmNumber(this.pmNumber());
  }

  protected updateEmployeeNumber(): void {
    this.store.setEmployeeNumber(this.currentEmployee());
  }

  private generateNavLinks(): NavLink[] {
    const childRoutes = projectReviewRoutes[0]?.children || [];
    return childRoutes
      .filter((route: Route) => route.path && route.path !== '')
      .map((route: Route) => ({
        title: route.path!.toUpperCase().split('-').join(' '),
        routerLink: `/project-review/${route.path}`,
      }));
  }
}
