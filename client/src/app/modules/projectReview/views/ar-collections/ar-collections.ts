import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Route, RouterLink } from '@angular/router';
import { DropDown } from 'app/components/dropdown/dropdown';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { projectReviewRoutes } from 'app/modules/projectReview/project-review.routes';
import { ArCollections } from '../../components/ar-collections/ar-collections';

type NavLink = {
  title: string;
  routerLink: string;
};

@Component({
  selector: 'app-ar-collections-view',
  imports: [DropDown, NavBar, PageComponent, RouterLink, ArCollections],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar pageTitle="A/R Collections" [showFeedback]="false" [showHelp]="false">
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
    <app-ar-collections />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ARCollectionsView {
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);

  private generateNavLinks(): NavLink[] {
    return projectReviewRoutes
      .filter((route: Route) => route.path !== 'ar-collections')
      .map((route: Route) => ({
        title: route.path ? route.path.toUpperCase().split('-').join(' ') : 'PROJECT REVIEW',
        routerLink: route.path ? `/project-review/${route.path}` : '/project-review',
      }));
  }
}
