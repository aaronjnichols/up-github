import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ColDef, ICellRendererParams } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';
import { InputText } from 'app/components/input-text/input-text';
import { Table } from 'app/components/table/table';
import { TextArea } from 'app/components/textarea/textarea';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import {
  DocumentGroupResponse,
  DocumentResponse,
} from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import {
  DocumentGroupSecurityGroupResponse,
  DocumentGroupSecurityGroupSubmission,
} from '../../viewmodels/document-group-security.viewmodel';
import { DocumentGroupSecurityListComponent } from '../document-group-security-list/document-group-security-list';
import { DocumentGroupSecurityModalComponent } from '../document-group-security-modal/document-group-security-modal';

@Component({
  selector: 'app-document-group-manager',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Button,
    Card,
    CommonModule,
    DocumentGroupSecurityListComponent,
    DocumentGroupSecurityModalComponent,
    FileInput,
    InputText,
    ReactiveFormsModule,
    Table,
    TextArea,
  ],
  template: `
    <div class="py-4">
      <div class="flex flex-col gap-6">
        <app-card>
          <div class="flex items-center justify-between">
            <h3 class="text-lg font-semibold">Group Details</h3>
            <app-button
              [text]="isEditing() ? 'Cancel' : 'Edit Details'"
              [color]="isEditing() ? 'Default' : 'Primary'"
              size="Small"
              [disabled]="isProcessing()"
              (click)="toggleEdit()" />
          </div>

          @if (isEditing()) {
            <div class="mt-4 flex flex-col gap-4">
              <app-input-text label="Name" [formControl]="nameControl" />
              <app-textarea label="Description" [formControl]="descriptionControl" />
              <app-textarea label="Search Hint" [formControl]="searchHintControl" />
              <div class="card-actions justify-end">
                <app-button
                  text="Save Changes"
                  color="Success"
                  size="Small"
                  [disabled]="nameControl.invalid || descriptionControl.invalid || isProcessing()"
                  (click)="updateGroup()" />
              </div>
            </div>
          } @else {
            <div class="mt-2 grid grid-cols-1 gap-2 md:grid-cols-2">
              <div>
                <span class="text-sm font-medium opacity-70">Name:</span>
                <p>{{ group().name }}</p>
              </div>
              <div>
                <span class="text-sm font-medium opacity-70">Description:</span>
                <p>{{ group().description }}</p>
              </div>
              <div>
                <span class="text-sm font-medium opacity-70">Search Hint:</span>
                <p>{{ group().searchHint || '(Not set)' }}</p>
              </div>
              <div>
                <span class="text-sm font-medium opacity-70">Status:</span>
                <div class="mt-1 flex items-center gap-2">
                  <span [class]="group().isActive ? 'badge badge-success' : 'badge badge-error'">
                    {{ group().isActive ? 'Active' : 'Inactive' }}
                  </span>
                  <app-button
                    [text]="group().isActive ? 'Deactivate' : 'Activate'"
                    [color]="group().isActive ? 'Warning' : 'Success'"
                    size="Small"
                    [disabled]="isProcessing()"
                    (click)="toggleActive()" />
                </div>
              </div>
            </div>
          }
        </app-card>

        <div class="divider"></div>

        <div>
          <div class="mb-4 flex items-center justify-between">
            <h3 class="text-lg font-semibold">Security</h3>
            <app-button
              text="Add Security Group"
              color="Primary"
              size="Small"
              [disabled]="isProcessing() || !canAddSecurityGroup()"
              (click)="openSecurityModal()" />
          </div>
          <app-document-group-security-list
            [securityGroups]="securityGroups()"
            (edit)="openSecurityModal($event)"
            (delete)="deleteSecurityGroup($event)" />
        </div>

        <div class="divider"></div>

        <div>
          <h3 class="mb-4 text-lg font-semibold">Documents</h3>
          <app-table [rowData]="documents()" [columnDefs]="documentColumnDefs" />
          <div class="mt-2 card-actions justify-end gap-2">
            <app-button
              text="Refresh Documents"
              color="Default"
              size="Small"
              [disabled]="isProcessing()"
              (click)="loadDocuments()" />
            <app-button
              [text]="isAddingDocuments() ? 'Cancel Adding' : 'Add Documents'"
              [color]="isAddingDocuments() ? 'Default' : 'Primary'"
              size="Small"
              [disabled]="isProcessing()"
              (click)="toggleAddDocuments()" />
          </div>
        </div>

        @if (isAddingDocuments()) {
          <div class="divider"></div>

          <div>
            <h3 class="mb-4 text-lg font-semibold">Upload New Files</h3>
            <p class="mb-4 text-sm text-base-content/60">Code: {{ group().code }}</p>

            <app-file-input (fileSelected)="onFilesSelected($event)" />

            @if (selectedFiles().length > 0) {
              <div class="mt-4">
                <h4 class="mb-2 font-medium">Selected Files:</h4>
                <ul class="list-inside list-disc text-sm">
                  @for (file of selectedFiles(); track file.name) {
                    <li>{{ file.name }} ({{ (file.size / 1024).toFixed(2) }} KB)</li>
                  }
                </ul>
              </div>
            }

            <div class="mt-6 card-actions justify-end">
              <app-button
                text="Upload Files"
                color="Primary"
                [disabled]="selectedFiles().length === 0 || isProcessing()"
                (click)="uploadFiles()" />
            </div>
          </div>
        }

        <div class="card-actions justify-end gap-2">
          @if (hasUnprocessedDocuments()) {
            <app-button
              text="Finalize & Process"
              color="Success"
              [disabled]="isProcessing()"
              (click)="finalize()" />
          }
          <app-button
            text="Delete Group"
            color="Error"
            [classes]="'btn-ghost'"
            [disabled]="isProcessing()"
            (click)="deleteGroup()" />
        </div>
      </div>
    </div>

    <app-document-group-security-modal
      [(visible)]="isSecurityModalVisible"
      [group]="selectedSecurityGroup()"
      [existingTypes]="existingSecurityGroupTypes()"
      [isSubmitting]="isProcessing()"
      (save)="onSecurityGroupSave($event)" />
  `,
})
export class DocumentGroupManager implements OnInit {
  private readonly documentProcessorService = inject(DocumentProcessorService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  /** The document group to manage */
  readonly group = input.required<DocumentGroupResponse>();

  /** Emitted when the manager is closed */
  readonly closed = output<void>();
  /** Emitted when the group is deleted */
  readonly groupDeleted = output<void>();
  /** Emitted when the group is updated */
  readonly groupUpdated = output<DocumentGroupResponse>();
  /** Emitted when an error occurs */
  readonly errorOccurred = output<string>();
  /** Emitted when processing state changes */
  readonly processingChanged = output<boolean>();
  /** Emitted when a success message should be shown */
  readonly successOccurred = output<string>();

  protected readonly documents = signal<DocumentResponse[]>([]);
  protected readonly securityGroups = signal<DocumentGroupSecurityGroupResponse[]>([]);
  protected readonly selectedFiles = signal<File[]>([]);
  protected readonly isProcessing = signal(false);
  protected readonly isEditing = signal(false);
  protected readonly isAddingDocuments = signal(false);
  protected readonly selectedSecurityGroup = signal<DocumentGroupSecurityGroupResponse | null>(
    null,
  );
  protected readonly isSecurityModalVisible = signal(false);

  protected readonly existingSecurityGroupTypes = computed(() =>
    this.securityGroups().map((g) => g.groupType),
  );

  protected readonly canAddSecurityGroup = computed(() => {
    const types = this.existingSecurityGroupTypes();
    return !types.includes('AD') || !types.includes('EntraDynamic');
  });

  protected readonly hasUnprocessedDocuments = computed(() =>
    this.documents().some((d) => d.chunkingStartUtc === null),
  );

  protected readonly nameControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly descriptionControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly searchHintControl = new FormControl('', {
    nonNullable: true,
  });

  protected readonly documentColumnDefs: ColDef<DocumentResponse>[] = [
    {
      field: 'fileName',
      headerName: 'File Name',
      flex: 3,
      cellRenderer: (params: ICellRendererParams<DocumentResponse>) => {
        if (!params.data?.fileUrl) return params.value;
        const link = document.createElement('a');
        link.href = params.data.fileUrl;
        link.target = '_blank';
        link.innerText = params.value;
        link.className = 'text-primary hover:underline';
        return link;
      },
    },
    {
      field: 'fileSize',
      headerName: 'Size',
      flex: 1,
      valueFormatter: (params) =>
        params.value ? (params.value / 1024).toFixed(2) + ' KB' : '0 KB',
    },
    {
      field: 'chunkingStartUtc',
      headerName: 'Chunking Start',
      flex: 2,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleString() : 'Pending',
    },
    {
      field: 'chunkingEndUtc',
      headerName: 'Chunking End',
      flex: 2,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleString() : 'Pending',
    },
    {
      field: 'embedStartUtc',
      headerName: 'Embed Start',
      flex: 2,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleString() : 'Pending',
    },
    {
      field: 'embedEndUtc',
      headerName: 'Embed End',
      flex: 2,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleString() : 'Pending',
    },
    {
      headerName: 'Actions',
      flex: 1,
      cellRenderer: (params: ICellRendererParams<DocumentResponse>) => {
        const container = document.createElement('div');
        container.className = 'flex items-center gap-2';
        const button = document.createElement('button');
        button.innerText = 'Delete';
        button.className = 'btn btn-error btn-ghost btn-xs';
        button.onclick = () => this.deleteDocument(params.data!);
        container.appendChild(button);
        return container;
      },
    },
  ];

  constructor() {
    effect(() => {
      const group = this.group();
      this.nameControl.setValue(group.name);
      this.descriptionControl.setValue(group.description);
      this.searchHintControl.setValue(group.searchHint || '');
    });
  }

  ngOnInit() {
    this.loadDocuments();
    this.loadSecurityGroups();
  }

  protected toggleEdit() {
    if (this.isEditing()) {
      this.nameControl.setValue(this.group().name);
      this.descriptionControl.setValue(this.group().description);
      this.searchHintControl.setValue(this.group().searchHint || '');
    }
    this.isEditing.update((v) => !v);
  }

  protected toggleAddDocuments() {
    if (this.isAddingDocuments()) {
      this.selectedFiles.set([]);
    }
    this.isAddingDocuments.update((v) => !v);
  }

  protected toggleActive() {
    this.setProcessing(true);
    this.documentProcessorService
      .updateDocumentGroup(this.group().code, {
        name: this.group().name,
        description: this.group().description,
        searchHint: this.group().searchHint,
        isActive: !this.group().isActive,
      })
      .subscribe({
        next: (updatedGroup) => {
          this.successOccurred.emit(
            `Group ${updatedGroup.isActive ? 'activated' : 'deactivated'} successfully.`,
          );
          this.groupUpdated.emit(updatedGroup);
          this.setProcessing(false);
        },
        error: (err) => {
          this.errorOccurred.emit('Failed to update group status: ' + err.message);
          this.setProcessing(false);
        },
      });
  }

  protected updateGroup() {
    if (this.nameControl.invalid || this.descriptionControl.invalid) return;

    this.setProcessing(true);
    this.documentProcessorService
      .updateDocumentGroup(this.group().code, {
        name: this.nameControl.value,
        description: this.descriptionControl.value,
        searchHint: this.searchHintControl.value || null,
        isActive: this.group().isActive,
      })
      .subscribe({
        next: (updatedGroup) => {
          this.successOccurred.emit('Group details updated successfully.');
          this.isEditing.set(false);
          this.groupUpdated.emit(updatedGroup);
          this.setProcessing(false);
        },
        error: (err) => {
          this.errorOccurred.emit('Failed to update group: ' + err.message);
          this.setProcessing(false);
        },
      });
  }

  protected loadDocuments() {
    this.telemetryContextService.recordAction('submit', 'Loaded Document Group Files');
    this.setProcessing(true);
    this.documentProcessorService.getDocuments(this.group().code).subscribe({
      next: (docs) => {
        this.documents.set(docs);
        this.setProcessing(false);
      },
      error: (err) => {
        this.errorOccurred.emit('Failed to load documents: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  protected loadSecurityGroups() {
    this.telemetryContextService.recordAction('submit', 'Loaded Document Group Security');
    this.setProcessing(true);
    this.documentProcessorService.getDocumentGroupSecurityGroups(this.group().id).subscribe({
      next: (groups) => {
        this.securityGroups.set(groups);
        this.setProcessing(false);
      },
      error: (err) => {
        this.errorOccurred.emit('Failed to load security groups: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  protected openSecurityModal(group: DocumentGroupSecurityGroupResponse | null = null) {
    this.selectedSecurityGroup.set(group);
    this.isSecurityModalVisible.set(true);
  }

  protected onSecurityGroupSave(submission: DocumentGroupSecurityGroupSubmission) {
    this.telemetryContextService.recordAction('save', 'Saved Document Security Group');
    this.setProcessing(true);
    const selected = this.selectedSecurityGroup();

    if (selected) {
      this.documentProcessorService
        .updateDocumentGroupSecurityGroup(this.group().id, selected.id, submission)
        .subscribe({
          next: () => {
            this.successOccurred.emit('Security group updated successfully.');
            this.isSecurityModalVisible.set(false);
            this.loadSecurityGroups();
          },
          error: (err) => {
            this.errorOccurred.emit('Updating security group: ' + err.message);
            this.setProcessing(false);
          },
        });
    } else {
      this.documentProcessorService
        .createDocumentGroupSecurityGroup(this.group().id, submission)
        .subscribe({
          next: () => {
            this.successOccurred.emit('Security group added successfully.');
            this.isSecurityModalVisible.set(false);
            this.loadSecurityGroups();
          },
          error: (err) => {
            this.errorOccurred.emit('Adding security group: ' + err.message);
            this.setProcessing(false);
          },
        });
    }
  }

  protected deleteSecurityGroup(group: DocumentGroupSecurityGroupResponse) {
    if (!confirm(`Are you sure you want to remove access for "${group.securityGroup}"?`)) return;

    this.telemetryContextService.recordAction('submit', 'Deleted Document Security Group');
    this.setProcessing(true);
    this.documentProcessorService
      .deleteDocumentGroupSecurityGroup(this.group().id, group.id)
      .subscribe({
        next: () => {
          this.successOccurred.emit('Security group removed successfully.');
          this.loadSecurityGroups();
        },
        error: (err) => {
          this.errorOccurred.emit('Removing security group: ' + err.message);
          this.setProcessing(false);
        },
      });
  }

  protected onFilesSelected(files: File[]) {
    if (files.length > 0) {
      this.telemetryContextService.recordAction('start-upload', 'Selected Document Upload Files');
    }
    this.selectedFiles.set(files);
  }

  protected uploadFiles() {
    this.telemetryContextService.recordAction('start-upload', 'Started Document Upload');
    this.setProcessing(true);
    this.documentProcessorService.uploadFiles(this.group().code, this.selectedFiles()).subscribe({
      next: () => {
        this.successOccurred.emit('Files uploaded successfully.');
        this.selectedFiles.set([]);
        this.isAddingDocuments.set(false);
        this.loadDocuments();
      },
      error: (err) => {
        this.errorOccurred.emit('Uploading files: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  protected finalize() {
    this.telemetryContextService.recordAction('submit', 'Queued Document Group Processing');
    this.setProcessing(true);
    this.documentProcessorService.finalizeDocumentGroup(this.group().code).subscribe({
      next: () => {
        this.successOccurred.emit('Group finalized and queued for processing.');
        this.closed.emit();
      },
      error: (err) => {
        this.errorOccurred.emit('Finalizing group: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  protected deleteGroup() {
    if (!confirm(`Are you sure you want to delete group "${this.group().name}"?`)) return;
    this.telemetryContextService.recordAction('submit', 'Deleted Document Group');
    this.setProcessing(true);
    this.documentProcessorService.deleteDocumentGroup(this.group().code).subscribe({
      next: () => {
        this.successOccurred.emit('Group deleted successfully.');
        this.groupDeleted.emit();
      },
      error: (err) => {
        this.errorOccurred.emit('Deleting group: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  protected deleteDocument(document: DocumentResponse) {
    if (
      !confirm(
        `Are you sure you want to delete "${document.fileName}"? This will also delete the file from Azure Blob Storage.`,
      )
    )
      return;
    this.telemetryContextService.recordAction('submit', 'Deleted Document File');
    this.setProcessing(true);
    this.documentProcessorService.deleteDocument(this.group().code, document.id).subscribe({
      next: () => {
        this.successOccurred.emit('Document deleted successfully.');
        this.loadDocuments();
      },
      error: (err) => {
        this.errorOccurred.emit('Deleting document: ' + err.message);
        this.setProcessing(false);
      },
    });
  }

  private setProcessing(isProcessing: boolean) {
    this.isProcessing.set(isProcessing);
    this.processingChanged.emit(isProcessing);
  }
}
