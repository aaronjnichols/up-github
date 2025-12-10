import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import {
  ButtonCellRenderer,
  ButtonCellRendererParams,
} from 'app/components/button/button-cell-renderer';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { ProjectFolderCreatorNavBar } from 'app/modules/projectFolderCreator/components/project-folder-creator-nav-bar/project-folder-creator-nav-bar';
import { ProjectFolderService } from 'app/modules/projectFolderCreator/services/project-folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import {
  CreateProjectFolderRequest,
  ProjectFolderQueueEntryViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/project-folder.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TourConfig } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-project-folder-creator',
  imports: [
    Button,
    DropDown,
    Icon,
    InputText,
    Modal,
    PageComponent,
    ProjectFolderCreatorNavBar,
    ReactiveFormsModule,
    Table,
    TourDriver,
  ],
  template: `<app-page>
    <ng-template #navBar>
      <app-project-folder-creator-nav-bar [isAdmin]="isAdmin()" (helpRequested)="showTour()" />
    </ng-template>

    <div class="flex flex-col h-full overflow-hidden">
      <h2 class="my-2">Recent Project Folder Creation Queue</h2>
      <app-table
        id="project-folder-queue-table"
        [rowData]="projectFolders()"
        [columnDefs]="columnDefs()"
        [fullScreen]="true"
        class="flex-1"
      />

      <div class="fixed bottom-8 right-8">
        <app-button
          id="create-project-folder"
          [fab]="true"
          icon="add"
          text="Create Project Folder"
          color="Primary"
          (click)="showCreateModal.set(true)"
        />
      </div>
    </div>

    <app-modal [(visible)]="showCreateModal" title="Create Project Folder" width="Medium">
      <div class="flex flex-col gap-6 py-4">
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-6">
          <div class="w-full">
            <label class="label" for="office-selection">
              <span class="font-semibold">Office</span>
            </label>
            <app-dropdown
              id="office-selection"
              [items]="offices()"
              placeholder="Select an office"
              (selectionChange)="onOfficeSelected($event)"
              class="w-full"
            >
              <ng-template #selected let-item>
                <div>
                  {{ item.name }}
                </div>
              </ng-template>
              <ng-template #item let-item>
                <div class="px-4 py-3">
                  {{ item.name }}
                </div>
              </ng-template>
            </app-dropdown>
          </div>

          <div class="w-full">
            <label class="label" for="standard-selection">
              <span class="font-semibold">Standard</span>
            </label>
            <app-dropdown
              id="standard-selection"
              [items]="availableStandards()"
              [disabled]="!selectedOfficeId() || isSubmitting()"
              placeholder="Select a standard"
              (selectionChange)="onStandardSelected($event)"
              class="w-full"
            >
              <ng-template #selected let-item>
                <div>
                  {{ item.name }}
                </div>
              </ng-template>
              <ng-template #item let-item>
                <div class="px-4 py-3">
                  {{ item.name }}
                </div>
              </ng-template>
            </app-dropdown>
          </div>

          <app-input-text
            [formControl]="form.controls.projectNumber"
            placeholder="Enter project number"
            label="Project Number"
            patternError="Project number must be 8 numeric digits"
          />

          <app-input-text
            [formControl]="form.controls.projectName"
            placeholder="Enter project name (optional)"
            label="Project Name"
            patternError="Project name must contain only alphanumeric characters and spaces"
          />

          @if (errorMessage()) {
            <div class="alert alert-error">
              <app-icon iconCode="error" />
              <span>{{ errorMessage() }}</span>
            </div>
          }

          <div class="modal-action">
            <app-button
              text="Cancel"
              color="Ghost"
              (click)="showCreateModal.set(false)"
              [disabled]="isSubmitting()"
            />
            <app-button
              type="submit"
              text="Create Project Folder"
              color="Primary"
              [disabled]="form.invalid || isSubmitting()"
            />
          </div>
        </form>
      </div>
    </app-modal>

    <app-modal [(visible)]="showSuccessModal" title="Success" width="Small">
      <div class="flex flex-col items-center gap-4 py-4">
        <app-icon iconCode="check_circle" class="text-success text-6xl!" />
        <p>The project folder creation has been queued successfully.</p>
      </div>
      <ng-template #footer>
        <div class="flex justify-end">
          <app-button
            text="Close"
            color="Primary"
            classes="btn-sm"
            (click)="showSuccessModal.set(false)"
          />
        </div>
      </ng-template>
    </app-modal>

    <app-modal [(visible)]="showLogModal" title="Project Folder Log" width="Large">
      <div class="flex flex-col h-96 overflow-auto gap-4">
        @if (logLoading()) {
          <div class="flex items-center justify-center h-full">
            <span class="loading loading-spinner loading-lg"></span>
          </div>
        } @else if (logError()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ logError() }}</span>
          </div>
        } @else {
          <pre class="text-sm whitespace-pre-wrap break-all p-4 bg-base-300 rounded">{{
            folderLog()
          }}</pre>
        }
      </div>
      <ng-template #footer>
        <div class="flex justify-end">
          <app-button
            text="Close"
            color="Primary"
            classes="btn-sm"
            (click)="showLogModal.set(false)"
          />
        </div>
      </ng-template>
    </app-modal>
    @if (isShowingTour()) {
      <app-tour-driver
        [config]="tourConfig"
        [autoPlay]="true"
        (destroyed)="isShowingTour.set(false)"
      />
    }
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectFolderCreatorIndex implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly fb = inject(FormBuilder);
  private readonly projectFolderService = inject(ProjectFolderService);
  private readonly standardService = inject(StandardService);

  protected readonly form = this.fb.group({
    office: this.fb.control<{ id: number; name: string } | null>(null, Validators.required),
    standard: this.fb.control<StandardDetailViewModel | null>(null, Validators.required),
    projectNumber: this.fb.control({ value: '', disabled: true }, [
      Validators.required,
      Validators.pattern(/^\d{8}$/),
    ]),
    projectName: this.fb.control({ value: '', disabled: true }, [
      Validators.maxLength(35),
      Validators.pattern(/^[a-zA-Z0-9 ]*$/),
    ]),
  });
  protected readonly allStandards = signal<StandardDetailViewModel[]>([]);
  protected readonly selectedOfficeId = signal<number | null>(null);
  protected readonly selectedStandard = signal<StandardDetailViewModel | null>(null);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly showSuccessModal = signal(false);
  protected readonly showCreateModal = signal(false);
  protected readonly showLogModal = signal(false);
  protected readonly projectFolders = signal<ProjectFolderQueueEntryViewModel[]>([]);
  protected readonly folderLog = signal('');
  protected readonly logLoading = signal(false);
  protected readonly logError = signal('');
  protected readonly isShowingTour = signal(false);
  protected readonly isAdmin = signal(false);

  protected readonly columnDefs = signal<ColDef<ProjectFolderQueueEntryViewModel>[]>([
    {
      field: 'projectNumber',
      headerName: 'Project Number',
      filter: true,
      minWidth: 150,
    },
    { field: 'projectName', headerName: 'Project Name', filter: true, minWidth: 150 },
    { field: 'serverName', headerName: 'Server', filter: true, minWidth: 100 },
    { field: 'baseDirectory', headerName: 'Path', filter: true, minWidth: 100 },
    {
      headerName: 'Status',
      valueGetter: (p) =>
        p.data?.isErrored ? 'Error' : p.data?.isCompleted ? 'Completed' : 'Pending',
      filter: true,
      minWidth: 100,
    },
    {
      field: 'createdUtc',
      headerName: 'Queued',
      valueFormatter: (p) => (p.value ? new Date(p.value).toLocaleString() : ''),
      sortable: true,
      minWidth: 100,
      filter: false,
    },
    { field: 'createdBy', headerName: 'Queued By', filter: true, minWidth: 100 },
    {
      field: 'modifiedUtc',
      headerName: 'Modified',
      valueFormatter: (p) => (p.value ? new Date(p.value).toLocaleString() : ''),
      sortable: true,
      minWidth: 100,
      filter: false,
    },
    { field: 'modifiedBy', headerName: 'Modified By', filter: true, minWidth: 100 },
    {
      headerName: '',
      filter: false,
      width: 100,
      resizable: false,
      pinned: 'right',
      cellRenderer: ButtonCellRenderer,
      cellRendererParams: {
        text: 'View Log',
        classes: 'btn-sm',
        color: 'Ghost',
        onClick: (data) => this.onViewLog(data.id),
      } as ButtonCellRendererParams<ProjectFolderQueueEntryViewModel>,
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
  ]);

  protected readonly tourConfig: TourConfig = {
    steps: [
      {
        popover: {
          title: 'Project Folder Creator',
          description:
            'Welcome to the Project Folder Creator. You can use this tool to create project folders based on predefined standards.',
        },
      },
      {
        element: '#create-project-folder',
        popover: {
          title: 'Queue Project Folder Creation',
          description:
            'Click this button to open the form for creating a new project folder. You will need to select an office and standard, and provide a project number.',
        },
      },
      {
        element: '#project-folder-queue-table',
        popover: {
          title: 'Project Folder Queue',
          description:
            'This table displays the queue of project folders to be created. You can view the status and details of each queued project folder.',
        },
      },
    ],
  };

  protected readonly offices = computed(() => {
    const standards = this.allStandards();
    const officeMap = new Map<number, { id: number; name: string; serverIds: Set<number> }>();
    standards.forEach((standard) => {
      standard.servers.forEach((server) => {
        if (!officeMap.has(server.office.id)) {
          officeMap.set(server.office.id, {
            id: server.office.id,
            name: server.office.name,
            serverIds: new Set(),
          });
        }
        officeMap.get(server.office.id)!.serverIds.add(server.id);
      });
    });
    return Array.from(officeMap.values())
      .map((o) => ({ id: o.id, name: o.name }))
      .sort((a, b) => a.name.localeCompare(b.name));
  });
  protected readonly availableStandards = computed(() => {
    const officeId = this.selectedOfficeId();
    if (!officeId) return [];
    return this.allStandards()
      .filter((standard) => standard.servers.some((server) => server.office.id === officeId))
      .sort((a, b) => a.name.localeCompare(b.name));
  });

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('PROJECT_FOLDER_CREATOR_ADMIN'));
    });
    this.loadStandards();
    this.loadProjectFolders();
  }

  protected onOfficeSelected(office: { id: number; name: string } | null) {
    this.selectedOfficeId.set(office?.id ?? null);
    this.form.controls.office.setValue(office);
    if (this.selectedStandard()) {
      this.selectedStandard.set(null);
      this.form.controls.standard.setValue(null);
    }
    this.form.controls.standard.setValue(null);
    this.form.controls.projectNumber.disable();
    this.form.controls.projectName.disable();
  }

  protected onStandardSelected(standard: StandardDetailViewModel | null) {
    this.selectedStandard.set(standard);
    this.form.controls.standard.setValue(standard);
    if (standard) {
      this.form.controls.projectNumber.enable();
      this.form.controls.projectName.enable();
    } else {
      this.form.controls.projectNumber.disable();
      this.form.controls.projectName.disable();
    }
  }

  protected onSubmit() {
    if (this.form.invalid || !this.selectedStandard() || !this.selectedOfficeId()) return;
    const standard = this.selectedStandard()!;
    const officeId = this.selectedOfficeId()!;
    const server = standard.servers.find((s) => s.office.id === officeId);
    const serverId = server?.id;
    if (!serverId) {
      this.errorMessage.set('No server found for selected office/standard');
      return;
    }
    this.errorMessage.set('');
    this.isSubmitting.set(true);
    this.form.disable();
    const request: CreateProjectFolderRequest = {
      serverId,
      standardId: standard.id,
      projectNumber: this.form.controls.projectNumber.value ?? '',
      projectName: this.form.controls.projectName.value ?? undefined,
    };
    this.projectFolderService.createProjectFolders(request).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.form.enable();
        this.showCreateModal.set(false);
        this.showSuccessModal.set(true);
        this.form.reset();
        this.selectedOfficeId.set(null);
        this.selectedStandard.set(null);
        this.loadProjectFolders();
      },
      error: (err) => {
        this.isSubmitting.set(false);
        this.form.enable();
        this.errorMessage.set(
          err?.error?.message ?? err?.message ?? 'Failed to create project folder',
        );
      },
    });
  }

  private loadStandards() {
    this.standardService.getAll().subscribe((standards) => {
      this.allStandards.set(standards);
    });
  }

  private loadProjectFolders() {
    this.projectFolderService.getProjectFolders().subscribe((folders) => {
      this.projectFolders.set(folders);
    });
  }

  protected onViewLog(id: number) {
    this.showLogModal.set(true);
    this.logLoading.set(true);
    this.logError.set('');
    this.folderLog.set('');
    this.projectFolderService.getProjectFolderLog(id).subscribe({
      next: (log) => {
        this.logLoading.set(false);
        this.folderLog.set(log);
      },
      error: (err) => {
        this.logLoading.set(false);
        if (err.status === 404) {
          this.logError.set('No log found for this project folder.');
        } else {
          this.logError.set(err?.error?.message ?? 'Failed to load log.');
        }
      },
    });
  }

  protected showTour() {
    this.isShowingTour.set(true);
  }
}
