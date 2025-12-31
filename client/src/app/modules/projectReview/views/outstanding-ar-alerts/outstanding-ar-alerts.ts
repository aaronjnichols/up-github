import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Route, RouterLink } from '@angular/router';
import { DropDown } from 'app/components/dropdown/dropdown';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { OutstandingArAlertsComponent } from 'app/modules/projectReview/components/outstanding-ar-alerts/outstanding-ar-alerts';
import { projectReviewRoutes } from 'app/modules/projectReview/project-review.routes';

type NavLink = {
  title: string;
  routerLink: string;
};

@Component({
  selector: 'app-outstanding-ar-alerts-view',
  imports: [DropDown, NavBar, PageComponent, RouterLink, OutstandingArAlertsComponent],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar pageTitle="Outstanding A/R Alerts" [showFeedback]="false" [showHelp]="false">
        <app-dropdown
          [items]="navLinks"
          label="Project Review Navigation"
          placeholder="Navigate to..."
          [filterFn]="filterNavLinks">
          <ng-template #item let-item>
            <a [routerLink]="item.routerLink" class="block w-full px-4 py-2">
              {{ item.title }}
            </a>
          </ng-template>
        </app-dropdown>
      </app-nav-bar>
    </ng-template>
    <app-outstanding-ar-alerts />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OutstandingARAlertsView {
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);

  private generateNavLinks(): NavLink[] {
    return projectReviewRoutes
      .filter((route: Route) => route.path !== 'outstanding-ar-alerts')
      .map((route: Route) => ({
        title: route.path ? route.path.toUpperCase().split('-').join(' ') : 'PROJECT REVIEW',
        routerLink: route.path ? `/project-review/${route.path}` : '/project-review',
      }));
  }
}
