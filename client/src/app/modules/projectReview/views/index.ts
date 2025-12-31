import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Route, RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { OutstandingArAlertsComponent } from 'app/modules/projectReview/components/outstanding-ar-alerts/outstanding-ar-alerts';
import { ProjectManagerSelectorComponent } from 'app/modules/projectReview/components/project-manager-selector/project-manager-selector';
import { projectReviewRoutes } from 'app/modules/projectReview/project-review.routes';
import { ProjectReviewService } from 'app/modules/projectReview/services/project-review-service';
import { Employee } from 'app/modules/projectReview/viewmodels/employee';

type NavLink = {
  title: string;
  routerLink: string;
};

@Component({
  selector: 'app-project-review-index',
  imports: [
    Button,
    DropDown,
    FormsModule,
    NavBar,
    OutstandingArAlertsComponent,
    PageComponent,
    ProjectManagerSelectorComponent,
    RouterLink,
  ],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar pageTitle="Project Review" [showFeedback]="true" [showHelp]="true">
        <app-dropdown
          [items]="navLinks"
          label="Project Review Navigation"
          placeholder="Project Review Pages"
          [filterFn]="filterNavLinks">
          <ng-template #item let-item>
            <a [routerLink]="item.routerLink" class="block w-full px-4 py-2">
              {{ item.title }}
            </a>
          </ng-template>
        </app-dropdown>
        <app-project-manager-selector (projectManagerSelected)="updateProjectManager($event)" />
        <input
          [ngModel]="currentEmployee()"
          (ngModelChange)="currentEmployee.set($event)"
          placeholder="Employee Number"
          class="ml-4 rounded border p-2" />
        <app-button class="ml-2" (click)="updateEmployeeNumber()" text="Set Employee Number" />
        <input
          [ngModel]="pmNumber()"
          (ngModelChange)="pmNumber.set($event)"
          placeholder="PM Number"
          class="ml-4 rounded border p-2" />
        <app-button class="ml-2" (click)="updateProjectManagerNumber()" text="Set PM Number" />
      </app-nav-bar>
    </ng-template>
    <app-outstanding-ar-alerts />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectReviewIndex {
  protected readonly projectReviewService = inject(ProjectReviewService);
  protected readonly navLinks = this.generateNavLinks();
  protected readonly filterNavLinks = (item: NavLink, filterText: string): boolean =>
    item.title.toLowerCase().includes(filterText);

  pmNumber = signal('');
  currentEmployee = signal('');

  protected updateProjectManager(pm: Employee): void {
    this.projectReviewService.setProjectManager(pm.employeeNumber);
  }

  protected updateProjectManagerNumber(): void {
    this.projectReviewService.setProjectManager(this.pmNumber());
  }

  protected updateEmployeeNumber(): void {
    this.projectReviewService.setEmployeeNumber(this.currentEmployee());
  }

  private generateNavLinks(): NavLink[] {
    return projectReviewRoutes
      .filter((route: Route) => route.path && route.path !== '')
      .map((route: Route) => ({
        title: route.path!.toUpperCase().split('-').join(' '),
        routerLink: `/project-review/${route.path}`,
      }));
  }
}
