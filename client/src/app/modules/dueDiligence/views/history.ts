import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import {
  formatDueDiligenceDate,
  getDueDiligenceStatusTone,
} from 'app/modules/dueDiligence/utils/due-diligence-utils';
import { DueDiligenceReportRequestViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-request';
import { firstValueFrom } from 'rxjs';

@Component({
  selector: 'app-due-diligence-history',
  imports: [Button, Icon, RouterLink],
  templateUrl: './history.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceHistory {
  private readonly dueDiligenceReportRequestsService = inject(DueDiligenceReportRequestsService);

  protected readonly errorMessage = signal('');
  protected readonly isLoading = signal(false);
  protected readonly requests = signal<DueDiligenceReportRequestViewModel[]>([]);

  ngOnInit() {
    void this.loadRequests();
  }

  protected formatDate(value?: number | null) {
    return formatDueDiligenceDate(value);
  }

  protected async loadRequests() {
    this.errorMessage.set('');
    this.isLoading.set(true);

    try {
      const requests = await firstValueFrom(this.dueDiligenceReportRequestsService.getAll());
      this.requests.set(requests);
    } catch (error) {
      this.errorMessage.set(this.toErrorMessage(error));
    } finally {
      this.isLoading.set(false);
    }
  }

  protected statusTone(status: string) {
    return getDueDiligenceStatusTone(status);
  }

  private toErrorMessage(error: unknown) {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim().length > 0) {
        return error.error;
      }

      if (error.status === 0) {
        return 'Unable to reach the server.';
      }

      return error.message;
    }

    if (error instanceof Error) {
      return error.message;
    }

    return 'Something went wrong.';
  }
}
