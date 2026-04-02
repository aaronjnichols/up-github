import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { DocumentProcessorNavBar } from 'app/modules/documentProcessor/components/document-processor-nav-bar/document-processor-nav-bar';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import { DocumentGroupResponse } from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

@Component({
  selector: 'app-document-processor-index',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Button, Card, CommonModule, DocumentProcessorNavBar, PageComponent, RouterModule, Icon],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-document-processor-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex max-w-6xl flex-col gap-6 p-6">
        @if (isProcessing() && documentGroups().length === 0) {
          <div class="flex justify-center p-12">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        } @else {
          <div class="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
            @for (group of documentGroups(); track group.code) {
              <app-card
                class="cursor-pointer"
                [shadowed]="false"
                [hoverable]="false"
                classes="border-2 border-transparent hover:border-primary shadow-xl hover:shadow-2xl"
                (click)="navigateToGroup(group.code)">
                <h2 class="card-title"><app-icon iconCode="library_books" /> {{ group.name }}</h2>
                <p class="line-clamp-2 text-left text-sm opacity-70">{{ group.description }}</p>
              </app-card>
            } @empty {
              <div class="col-span-full flex flex-col items-center justify-center p-12 text-center">
                <p class="text-lg opacity-50">No document groups found.</p>
                @if (isAdmin()) {
                  <app-button
                    text="Go to Admin to Create One"
                    color="Primary"
                    class="mt-4"
                    (click)="router.navigate(['/document-processor/admin'])" />
                }
              </div>
            }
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
export class DocumentProcessorIndex implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly documentProcessorService = inject(DocumentProcessorService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  protected readonly router = inject(Router);

  protected readonly documentGroups = signal<DocumentGroupResponse[]>([]);
  protected readonly isProcessing = signal(false);
  protected readonly statusMessage = signal('');
  protected readonly isError = signal(false);
  protected readonly isSuccess = signal(false);
  protected readonly isAdmin = signal(false);

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('DOCUMENTPROCESSOR_ADMIN'));
    });
    this.loadGroups();
  }

  protected loadGroups() {
    this.telemetryContextService.recordAction('submit', 'Loaded Accessible Document Groups');
    this.onProcessingChanged(true);
    this.documentProcessorService.getAccessibleDocumentGroups().subscribe({
      next: (groups) => {
        this.documentGroups.set(groups);
        this.onProcessingChanged(false);
      },
      error: (err) => {
        this.onError('Failed to load groups: ' + err.message);
        this.onProcessingChanged(false);
      },
    });
  }

  protected navigateToGroup(code: string) {
    this.telemetryContextService.recordAction('click', 'Opened Document Group');
    this.router.navigate(['/document-processor/group', code]);
  }

  protected onError(message: string) {
    this.statusMessage.set('Error: ' + message);
    this.isError.set(true);
    this.isSuccess.set(false);
  }

  protected onSuccess(message: string) {
    this.statusMessage.set(message);
    this.isSuccess.set(true);
    this.isError.set(false);
  }

  protected onProcessingChanged(isProcessing: boolean) {
    this.isProcessing.set(isProcessing);
    if (isProcessing) {
      this.statusMessage.set('');
      this.isError.set(false);
      this.isSuccess.set(false);
    }
  }
}
