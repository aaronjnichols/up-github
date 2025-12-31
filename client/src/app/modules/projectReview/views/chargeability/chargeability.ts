import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { Route, RouterLink } from '@angular/router';
import { DropDown } from 'app/components/dropdown/dropdown';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { projectReviewRoutes } from 'app/modules/projectReview/project-review.routes';
import { Chargeability } from '../../components/chargeability/chargeability';
import { ChargeabilityDailySummaryResult } from '../../viewmodels/chargeabilityDailySummaryResult';
import { ChargeabilityWeekSummaryGrouped } from '../../viewmodels/chargeabilityWeekSummaryGrouped';

type ViewState = 'Summary' | 'Details';

type NavLink = {
  title: string;
  routerLink: string;
};

@Component({
  selector: 'app-chargeability-view',
  imports: [DropDown, NavBar, PageComponent, RouterLink, Chargeability],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar pageTitle="Chargeability" [showFeedback]="false" [showHelp]="false">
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
        <div class="ml-4 flex">
          <button
            (click)="updateViewState('Summary')"
            class="btn rounded-r-none"
            [class.btn-active]="viewState() === 'Summary'"
            [class.btn-primary]="viewState() === 'Summary'"
            type="button"
            title="View Chargeability Summary">
            Summary
          </button>
          <button
            (click)="updateViewState('Details')"
            class="btn rounded-l-none"
            [class.btn-active]="viewState() === 'Details'"
            [class.btn-primary]="viewState() === 'Details'"
            type="button"
            title="View Chargeability Details">
            Details
          </button>
        </div>
        @if (viewState() === 'Details') {
          <div class="ml-4 flex gap-2" id="status-legend">
            <span class="legend-item bg-red-500 text-red-100">Overhead</span>
            <span class="legend-item border border-base-200 bg-yellow-600 text-yellow-100"
              >Proposal</span
            >
            <span class="legend-item bg-neutral-900 text-gray-100">Direct</span>
          </div>
        }
      </app-nav-bar>
    </ng-template>
    <app-chargeability [viewState]="viewState()" />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChargeabilityView {
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);

  protected readonly viewState = signal<ViewState>('Summary');
  chargeabilityData = signal<ChargeabilityWeekSummaryGrouped[] | ChargeabilityDailySummaryResult[]>(
    [],
  );

  updateViewState(viewState: ViewState) {
    this.viewState.set(viewState);
  }

  private generateNavLinks(): NavLink[] {
    return projectReviewRoutes
      .filter((route: Route) => route.path !== 'chargeability')
      .map((route: Route) => ({
        title: route.path ? route.path.toUpperCase().split('-').join(' ') : 'PROJECT REVIEW',
        routerLink: route.path ? `/project-review/${route.path}` : '/project-review',
      }));
  }
}
