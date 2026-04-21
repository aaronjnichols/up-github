import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ColDef, ICellRendererParams } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { DocumentGroupCreateForm } from 'app/modules/documentProcessor/components/document-group-create-form/document-group-create-form';
import { DocumentGroupManager } from 'app/modules/documentProcessor/components/document-group-manager/document-group-manager';
import { DocumentProcessorNavBar } from 'app/modules/documentProcessor/components/document-processor-nav-bar/document-processor-nav-bar';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import { DocumentGroupResponse } from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

@Component({
  selector: 'app-document-processor-admin',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Button,
    Card,
    CommonModule,
    DocumentGroupCreateForm,
    DocumentGroupManager,
    DocumentProcessorNavBar,
    PageComponent,
    Table,
    Modal,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-document-processor-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="flex flex-col gap-6">
        <app-card [title]="'Document Groups'">
          <app-table
            [rowData]="documentGroups()"
            [columnDefs]="columnDefs"
            (gridReadyEvent)="onGridReady()" />

          <div class="mt-4 card-actions justify-end">
            <app-button
              text="Refresh"
              color="Default"
              [disabled]="isProcessing()"
              (click)="loadGroups()" />
            <app-button
              text="Create New Group"
              color="Primary"
              [disabled]="isProcessing() || showCreateForm()"
              (click)="showCreateForm.set(true)" />
          </div>
        </app-card>

        @if (showCreateForm()) {
          <app-card>
            <div class="mb-4 flex items-center justify-between">
              <h2 class="card-title">Create New Document Group</h2>
              <button class="btn btn-circle btn-ghost btn-sm" (click)="showCreateForm.set(false)">
                ✕
              </button>
            </div>

            <app-document-group-create-form
              (groupCreated)="onGroupCreated($event)"
              (errorOccurred)="onError($event)"
              (processingChanged)="onProcessingChanged($event)" />
          </app-card>
        }

        <app-modal
          [visible]="currentGroup() !== null"
          (closed)="currentGroup.set(null)"
          [width]="'Large'"
          [title]="'Manage Group: ' + currentGroup()?.name">
          @if (currentGroup(); as group) {
            <app-document-group-manager
              [group]="group"
              (closed)="currentGroup.set(null)"
              (groupDeleted)="onGroupDeleted()"
              (groupUpdated)="onGroupUpdated($event)"
              (errorOccurred)="onError($event)"
              (successOccurred)="onSuccess($event)"
              (processingChanged)="onProcessingChanged($event)" />
          }
        </app-modal>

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
export class DocumentProcessorAdmin implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly documentProcessorService = inject(DocumentProcessorService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  protected readonly router = inject(Router);

  protected readonly documentGroups = signal<DocumentGroupResponse[]>([]);
  protected readonly currentGroup = signal<DocumentGroupResponse | null>(null);
  protected readonly showCreateForm = signal(false);
  protected readonly isProcessing = signal(false);
  protected readonly statusMessage = signal('');
  protected readonly isError = signal(false);
  protected readonly isSuccess = signal(false);
  protected readonly isAdmin = signal(false);

  protected readonly columnDefs: ColDef<DocumentGroupResponse>[] = [
    { field: 'name', headerName: 'Name', flex: 2 },
    { field: 'description', headerName: 'Description', flex: 3 },
    {
      field: 'isActive',
      headerName: 'Active',
      flex: 1,
      valueFormatter: (params) => (params.value ? 'Yes' : 'No'),
    },
    {
      field: 'createdUtc',
      headerName: 'Created',
      flex: 2,
      valueFormatter: (params) => new Date(params.value).toLocaleString(),
    },
    {
      headerName: '',
      flex: 1,
      cellRenderer: (params: ICellRendererParams<DocumentGroupResponse>) => {
        const btn = document.createElement('button');
        btn.innerText = 'Manage';
        btn.className = 'btn btn-xs btn-primary';
        btn.onclick = () => {
          if (params.data) {
            this.currentGroup.set(params.data);
          }
        };
        return btn;
      },
    },
  ];

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('DOCUMENTPROCESSOR_ADMIN'));
    });
    this.loadGroups();
  }

  protected loadGroups() {
    this.telemetryContextService.recordAction('submit', 'Loaded Document Groups');
    this.onProcessingChanged(true);
    this.documentProcessorService.getDocumentGroups().subscribe({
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

  protected onGridReady() {
    // Grid ready logic if needed
  }

  protected onGroupCreated(group: DocumentGroupResponse) {
    this.telemetryContextService.recordAction('save', 'Created Document Group');
    this.showCreateForm.set(false);
    this.loadGroups();
    this.currentGroup.set(group);
    this.onSuccess('Group created successfully. Now upload files.');
  }

  protected onGroupDeleted() {
    this.telemetryContextService.recordAction('submit', 'Deleted Document Group');
    this.currentGroup.set(null);
    this.loadGroups();
  }

  protected onGroupUpdated(group: DocumentGroupResponse) {
    this.telemetryContextService.recordAction('save', 'Saved Document Group');
    this.currentGroup.set(group);
    this.loadGroups();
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
