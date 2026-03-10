import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { saveFile } from '../utils/save-file';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSummaryViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-admin',
  imports: [Button, Card, Icon, PageComponent, TitleResearchNavBar],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex w-full max-w-6xl flex-col gap-6 p-6">
        <div class="text-sm opacity-70">View all submitted requests and retrieve files.</div>

        @if (!isAdmin()) {
          <app-card classes="bg-base-100" [hoverable]="false">
            <div class="flex items-center gap-2 text-error">
              <app-icon iconCode="error" />
              <span>Admin access is required for this page.</span>
            </div>
          </app-card>
        } @else {
          @if (!selectedRequest()) {
            <div class="flex items-center justify-end">
              <app-button
                text="Refresh"
                icon="refresh"
                color="Ghost"
                [loading]="isLoading()"
                [disabled]="isLoading()"
                (click)="loadRequests()" />
            </div>

            @if (isLoading()) {
              <div class="flex justify-center p-10">
                <span class="loading loading-lg loading-spinner"></span>
              </div>
            } @else if (requestSummaries().length === 0) {
              <app-card classes="bg-base-100" [hoverable]="false">
                <div class="text-sm opacity-70">No requests found.</div>
              </app-card>
            } @else {
              <div class="grid grid-cols-1 gap-4">
                @for (request of requestSummaries(); track request.id) {
                  <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
                    <div class="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
                      <div class="min-w-0">
                        <div class="truncate text-base font-semibold">{{ request.name }}</div>
                        <div class="text-sm opacity-70">
                          {{ request.status }} • {{ request.requestSetCount }} set(s) •
                          {{ request.fileCount }} file(s)
                        </div>
                        <div class="text-xs opacity-60">
                          Created {{ formatTimestamp(request.createdUtc) }} by
                          {{ request.createdBy }}
                        </div>
                      </div>
                      <app-button
                        text="View Details"
                        color="Primary"
                        classes="btn-soft"
                        size="Small"
                        [loading]="loadingRequestId() === request.id"
                        [disabled]="loadingRequestId() !== null"
                        (click)="openRequest(request.id)" />
                    </div>
                  </app-card>
                }
              </div>
            }
          } @else if (selectedRequest(); as request) {
            <div class="flex items-center justify-between gap-3">
              <app-button
                text="Back to Queue"
                icon="arrow_back"
                color="Ghost"
                (click)="selectedRequest.set(null)" />
              <app-button
                text="Refresh Detail"
                icon="refresh"
                color="Ghost"
                [loading]="loadingRequestId() === request.id"
                [disabled]="loadingRequestId() !== null"
                (click)="openRequest(request.id)" />
            </div>

            <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
              <div class="flex flex-col gap-2">
                <div class="text-lg font-semibold">{{ request.name }}</div>
                <div class="text-sm opacity-70">
                  {{ request.status }} • {{ request.requestSets.length }} set(s)
                </div>
                <div class="text-xs opacity-60">
                  Created {{ formatTimestamp(request.createdUtc) }} by {{ request.createdBy }}
                </div>
              </div>
            </app-card>

            <div class="grid grid-cols-1 gap-4">
              @for (requestSet of request.requestSets; track requestSet.id; let setIndex = $index) {
                <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
                  <div class="flex flex-col gap-3">
                    <div class="text-base font-semibold">
                      Set {{ setIndex + 1 }}: {{ requestSet.name }}
                    </div>
                    <div class="text-sm opacity-70">
                      {{ requestSet.status }} • {{ requestSet.files.length }} file(s)
                    </div>

                    <div class="flex flex-col gap-2">
                      @for (file of requestSet.files; track file.id) {
                        <div
                          class="flex items-center justify-between gap-3 rounded border border-base-300 p-3">
                          <div class="min-w-0">
                            <div class="truncate text-sm font-medium">{{ file.fileName }}</div>
                            <div class="text-xs opacity-70">
                              {{ file.fileType }} • {{ formatFileSize(file.fileSize) }}
                            </div>
                          </div>
                          <app-button
                            text=""
                            icon="download"
                            title="Download File"
                            color="Primary"
                            classes="btn-soft"
                            size="Small"
                            [loading]="isFileDownloading(file.id)"
                            [disabled]="isFileDownloading(file.id)"
                            (click)="download(request.id, file)" />
                        </div>
                      }
                    </div>
                  </div>
                </app-card>
              }
            </div>
          }
        }

        @if (errorMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ errorMessage() }}</span>
          </div>
        }
      </div>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdmin implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly titleResearchRequestsService = inject(TitleResearchRequestsService);
  private readonly toastService = inject(ToastService);

  protected readonly isAdmin = signal(false);
  protected readonly isLoading = signal(false);
  protected readonly loadingRequestId = signal<number | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly selectedRequest = signal<TitleResearchRequestViewModel | null>(null);
  protected readonly requestSummaries = signal<TitleResearchRequestSummaryViewModel[]>([]);
  protected readonly downloadingFileIds = signal<Set<number>>(new Set<number>());

  ngOnInit() {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        const admin = user.claims.includes('TITLERESEARCH_ADMIN');
        this.isAdmin.set(admin);
        if (admin) {
          this.loadRequests();
        }
      },
      error: () => {
        this.errorMessage.set('Unable to load current user.');
      },
    });
  }

  protected loadRequests() {
    if (!this.isAdmin()) {
      return;
    }
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getAll().subscribe({
      next: (requests) => {
        this.requestSummaries.set(requests);
        this.isLoading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.isLoading.set(false);
      },
    });
  }

  protected openRequest(requestId: number) {
    this.loadingRequestId.set(requestId);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getById(requestId).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.loadingRequestId.set(null);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.loadingRequestId.set(null);
      },
    });
  }

  protected download(requestId: number, file: TitleResearchRequestFileViewModel) {
    this.downloadingFileIds.update((current) => {
      const next = new Set(current);
      next.add(file.id);
      return next;
    });
    this.titleResearchRequestsService.downloadFile(requestId, file.id).subscribe({
      next: (response) => {
        const fileName = this.resolveFileName(response, file.fileName);
        saveFile(response.body ?? new Blob(), fileName);
        this.downloadingFileIds.update((current) => {
          const next = new Set(current);
          next.delete(file.id);
          return next;
        });
      },
      error: (error: unknown) => {
        this.downloadingFileIds.update((current) => {
          const next = new Set(current);
          next.delete(file.id);
          return next;
        });
        const message = this.toErrorMessage(error);
        this.errorMessage.set(message);
        this.toastService.error('Download Failed', message);
      },
    });
  }

  protected isFileDownloading(fileId: number) {
    return this.downloadingFileIds().has(fileId);
  }

  protected formatTimestamp(timestamp: number) {
    return new Date(timestamp).toLocaleString();
  }

  protected formatFileSize(bytes: number) {
    if (!Number.isFinite(bytes) || bytes <= 0) {
      return '0 B';
    }
    if (bytes < 1024) {
      return `${bytes} B`;
    }
    if (bytes < 1024 * 1024) {
      return `${(bytes / 1024).toFixed(1)} KB`;
    }
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  private resolveFileName(response: HttpResponse<Blob>, fallback: string) {
    const disposition = response.headers.get('content-disposition');
    if (!disposition) {
      return fallback;
    }
    const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
    if (utf8Match && utf8Match[1]) {
      return decodeURIComponent(utf8Match[1]);
    }
    const standardMatch = disposition.match(/filename="?([^";]+)"?/i);
    if (standardMatch && standardMatch[1]) {
      return standardMatch[1];
    }
    return fallback;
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
    return 'Something went wrong.';
  }
}
