import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { Route, RouterLink } from '@angular/router';
import { DropDown } from 'app/components/dropdown/dropdown';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Projects } from '../../components/projects/projects';
import { projectReviewRoutes } from '../../project-review.routes';

type NavLink = {
  title: string;
  routerLink: string;
};

type ViewState = 'Active' | 'Inactive' | 'Budget Warning' | 'Missing Work Orders';

@Component({
  selector: 'app-projects-view',
  imports: [PageComponent, NavBar, DropDown, Projects, RouterLink],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar [pageTitle]="pageTitle()" [showFeedback]="false" [showHelp]="false">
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
        <div class="ml-2 flex">
          <button
            (click)="updateViewState('Active')"
            class="btn rounded-r-none"
            [class.btn-active]="viewState() === 'Active'"
            [class.btn-primary]="viewState() === 'Active'"
            type="button"
            title="View Active Projects">
            Active
          </button>
          <button
            (click)="updateViewState('Inactive')"
            class="btn rounded-l-none"
            [class.btn-active]="viewState() === 'Inactive'"
            [class.btn-primary]="viewState() === 'Inactive'"
            type="button"
            title="View Inactive Projects">
            Inactive
          </button>
          <button
            (click)="updateViewState('Budget Warning')"
            class="btn rounded-l-none"
            [class.btn-active]="viewState() === 'Budget Warning'"
            [class.btn-primary]="viewState() === 'Budget Warning'"
            type="button"
            title="View Project Budget Warnings">
            Budget Warning
          </button>
          <button
            (click)="updateViewState('Missing Work Orders')"
            class="btn rounded-l-none"
            [class.btn-active]="viewState() === 'Missing Work Orders'"
            [class.btn-primary]="viewState() === 'Missing Work Orders'"
            type="button"
            title="View Missing Work Orders">
            Missing Work Orders
          </button>
        </div>
      </app-nav-bar>
    </ng-template>
    <app-project-review-projects [viewState]="viewState()" />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectsView {
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);

  protected readonly viewState = signal<ViewState>('Active');

  pageTitle = computed(() => {
    switch (this.viewState()) {
      case 'Active':
        return 'Active Projects';
      case 'Inactive':
        return 'Inactive Projects';
      case 'Budget Warning':
        return 'Project Budget Warnings';
      case 'Missing Work Orders':
        return 'Missing Work Orders';
      default:
        return 'Active Projects';
    }
  });

  updateViewState(viewState: ViewState) {
    this.viewState.set(viewState);
  }

  private generateNavLinks(): NavLink[] {
    return projectReviewRoutes
      .filter((route: Route) => route.path !== 'projects')
      .map((route: Route) => ({
        title: route.path ? route.path.toUpperCase().split('-').join(' ') : 'PROJECT REVIEW',
        routerLink: route.path ? `/project-review/${route.path}` : '/project-review',
      }));
  }
}
