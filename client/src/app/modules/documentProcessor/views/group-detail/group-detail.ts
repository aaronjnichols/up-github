import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Card } from 'app/components/card/card';
import { PageComponent } from 'app/components/page/page';
import { DocumentProcessorNavBar } from 'app/modules/documentProcessor/components/document-processor-nav-bar/document-processor-nav-bar';
import { DocumentSearch } from 'app/modules/documentProcessor/components/document-search/document-search';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import { DocumentGroupResponse } from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

@Component({
  selector: 'app-document-processor-group-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, Card, DocumentProcessorNavBar, DocumentSearch, PageComponent],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-document-processor-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex max-w-6xl flex-col gap-6 p-6">
        @if (group(); as groupData) {
          <app-card>
            <h3 class="mb-4 card-title">Search {{ group()?.name || 'Loading...' }}</h3>
            <app-document-search
              [documentGroupCode]="groupData.code"
              [searchHint]="groupData.searchHint" />
          </app-card>
        } @else if (isError()) {
          <div class="alert alert-error">
            <span>{{ errorMessage() }}</span>
          </div>
        } @else {
          <div class="flex justify-center p-12">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        }

        @if (statusMessage()) {
          <div
            class="alert"
            [class.alert-info]="!isError()"
            [class.alert-error]="isError()"
            [class.alert-success]="isSuccess()">
            <span>{{ statusMessage() }}</span>
          </div>
        }
      </div>
    </app-page>
  `,
})
export class DocumentProcessorGroupDetail implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly documentProcessorService = inject(DocumentProcessorService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly group = signal<DocumentGroupResponse | null>(null);
  protected readonly isProcessing = signal(false);
  protected readonly statusMessage = signal('');
  protected readonly isError = signal(false);
  protected readonly isSuccess = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly isAdmin = signal(false);

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('DOCUMENTPROCESSOR_ADMIN'));
    });
    const code = this.route.snapshot.paramMap.get('code');
    if (code) {
      this.loadGroup(code);
    } else {
      this.onError('No group code provided');
    }
  }

  protected loadGroup(code: string) {
    this.telemetryContextService.recordAction('submit', 'Loaded Document Group Details');
    this.isProcessing.set(true);
    this.documentProcessorService.getDocumentGroup(code).subscribe({
      next: (group) => {
        this.group.set(group);
        this.isProcessing.set(false);
      },
      error: (err) => {
        this.onError('Failed to load group: ' + err.message);
        this.isProcessing.set(false);
      },
    });
  }

  protected onError(message: string) {
    this.statusMessage.set('Error: ' + message);
    this.errorMessage.set(message);
    this.isError.set(true);
    this.isSuccess.set(false);
  }

  protected onSuccess(message: string) {
    this.statusMessage.set(message);
    this.isSuccess.set(true);
    this.isError.set(false);
  }
}
