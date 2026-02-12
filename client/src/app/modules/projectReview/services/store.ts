import { computed, inject, Injectable, signal } from '@angular/core';
import { ProjectReviewService } from './project-review-service';

@Injectable({
  providedIn: 'root',
})
export class Store {
  private readonly projectReviewService = inject(ProjectReviewService);
  private readonly needsReload = signal(false);
  readonly shouldReloadData = this.needsReload.asReadonly();

  readonly activeEmployeeOrPm = computed(() => {
    const pm = this.getPmNumber();
    return pm || this.projectReviewService.getEmployeeNumber();
  });

  setEmployeeNumber(employeeNumber: string | null): void {
    const current = this.projectReviewService.getEmployeeNumber();
    if (current !== employeeNumber) {
      this.projectReviewService.setEmployeeNumber(employeeNumber);
      this.needsReload.set(true);
    }
  }

  setPmNumber(pmNumber: string | null): void {
    this.projectReviewService.setProjectManager(pmNumber);
    this.needsReload.set(true);
  }

  getPmNumber(): string | null {
    return this.projectReviewService.getProjectManagerNumber();
  }

  getEmployeeNumber(): string | null {
    return this.projectReviewService.getEmployeeNumber();
  }

  markDataAsLoaded(): void {
    this.needsReload.set(false);
  }
}
