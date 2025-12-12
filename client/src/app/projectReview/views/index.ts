import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { NavBar } from '../../components/nav-bar/nav-bar';
import { PageComponent } from '../../components/page/page';
import { OutstandingArAlertsComponent } from '../components/outstanding-ar-alerts';
import { ProjectManagerSelectorComponent } from '../components/project-manager-selector';
import { ProjectReviewService } from '../services/project-review.service';
import { Employee } from '../viewmodels/employee';

@Component({
  selector: 'app-project-review-index',
  imports: [
    PageComponent,
    NavBar,
    OutstandingArAlertsComponent,
    FormsModule,
    ProjectManagerSelectorComponent,
    Button,
  ],
  template: `<app-page>
    <ng-template #navBar>
      <app-nav-bar [pageTitle]="'Project Review'" [showFeedback]="true" [showHelp]="true">
        <app-project-manager-selector (projectManagerSelected)="updateProjectManager($event)" />
        <input
          [(ngModel)]="currentEmployee"
          placeholder="Employee Number"
          class="ml-4 p-2 border rounded"
        />
        <app-button class="ml-2" (click)="updateEmployeeNumber()" text="Set Employee Number" />
        <input [(ngModel)]="pmNumber" placeholder="PM Number" class="ml-4 p-2 border rounded" />
        <app-button class="ml-2" (click)="updateProjectManagerNumber()" text="Set PM Number" />
      </app-nav-bar>
    </ng-template>
    <app-outstanding-ar-alerts />
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectReviewIndex {
  protected readonly projectReviewService = inject(ProjectReviewService);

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
}
