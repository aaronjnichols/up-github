import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ColDef } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import {
  ButtonCellRenderer,
  ButtonCellRendererParams,
} from 'app/components/button/button-cell-renderer';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { ProjectFolderCreateForm } from 'app/modules/projectFolderCreator/components/project-folder-create-form/project-folder-create-form';
import { ProjectFolderCreatorNavBar } from 'app/modules/projectFolderCreator/components/project-folder-creator-nav-bar/project-folder-creator-nav-bar';
import { ProjectFolderService } from 'app/modules/projectFolderCreator/services/project-folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { ProjectFolderQueueEntryViewModel } from 'app/modules/projectFolderCreator/viewmodels/project-folder.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { TourConfig } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-project-folder-creator',
  imports: [
    Button,
    Icon,
    Modal,
    PageComponent,
    ProjectFolderCreateForm,
    ProjectFolderCreatorNavBar,
    Table,
    TourDriver,
  ],
  template: `<app-page>
    <ng-template #navBar>
      <app-project-folder-creator-nav-bar [isAdmin]="isAdmin()" (helpRequested)="showTour()" />
    </ng-template>

    <div class="flex h-full flex-col overflow-hidden">
      <h2 class="my-2">Recent Project Folder Creation Queue</h2>
      <app-table
        id="project-folder-queue-table"
        [rowData]="projectFolders()"
        [columnDefs]="columnDefs()"
        [fullScreen]="true"
        class="flex-1" />

      <div class="fixed right-8 bottom-8">
        <app-button
          id="create-project-folder"
          [fab]="true"
          icon="add"
          text="Create Project Folder"
          color="Primary"
          (click)="showCreateModal.set(true)" />
      </div>
    </div>

    <app-modal [(visible)]="showCreateModal" title="Create Project Folder" width="Medium">
      @if (showCreateModal()) {
        <app-project-folder-create-form
          [standards]="allStandards()"
          (canceled)="showCreateModal.set(false)"
          (success)="onSuccess()" />
      }
    </app-modal>

    <app-modal [(visible)]="showSuccessModal" title="Success" width="Small">
      <div class="flex flex-col items-center gap-4 py-4">
        <app-icon iconCode="check_circle" class="text-6xl! text-success" />
        <p>The project folder creation has been queued successfully.</p>
      </div>
      <ng-template #footer>
        <div class="flex justify-end">
          <app-button
            text="Close"
            color="Primary"
            classes="btn-sm"
            (click)="showSuccessModal.set(false)" />
        </div>
      </ng-template>
    </app-modal>

    <app-modal [(visible)]="showLogModal" title="Project Folder Log" width="Large">
      <div class="flex h-96 flex-col gap-4 overflow-auto">
        @if (logLoading()) {
          <div class="flex h-full items-center justify-center">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        } @else if (logError()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ logError() }}</span>
          </div>
        } @else {
          <pre class="rounded bg-base-300 p-4 text-sm break-all whitespace-pre-wrap">{{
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
            (click)="showLogModal.set(false)" />
        </div>
      </ng-template>
    </app-modal>
    @if (isShowingTour()) {
      <app-tour-driver
        [config]="tourConfig"
        [autoPlay]="true"
        (destroyed)="isShowingTour.set(false)" />
    }
  </app-page>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectFolderCreatorIndex implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly projectFolderService = inject(ProjectFolderService);
  private readonly standardService = inject(StandardService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly allStandards = signal<StandardDetailViewModel[]>([]);
  protected readonly showSuccessModal = signal(false);
  protected readonly showCreateModal = signal(false);
  protected readonly showLogModal = signal(false);
  protected readonly projectFolders = signal<ProjectFolderQueueEntryViewModel[]>([]);
  protected readonly folderLog = signal('');
  protected readonly logLoading = signal(false);
  protected readonly logError = signal('');
  protected readonly isShowingTour = signal(false);
  protected readonly isAdmin = signal(false);

  protected readonly columnDefs = computed<ColDef<ProjectFolderQueueEntryViewModel>[]>(() => {
    const standardNameById = new Map(
      this.allStandards().map((standard) => [standard.id, standard.name]),
    );
    return [
      {
        field: 'projectNumber',
        headerName: 'Project Number',
        filter: true,
        minWidth: 150,
      },
      {
        headerName: 'Office',
        valueGetter: (p) => {
          return p.data?.officeName || 'Processing...';
        },
        filter: true,
        minWidth: 150,
      },
      {
        headerName: 'Standard',
        valueGetter: (p) => {
          const standardId = p.data?.standardId;
          if (!standardId) return '';
          return standardNameById.get(standardId);
        },
        filter: true,
        minWidth: 140,
      },
      {
        headerName: 'Folder Path',
        valueGetter: (p) => {
          const data = p.data;
          if (!data) return '';
          let path = `\\\\${data.serverName}\\${data.baseDirectory}`;
          if (data.parentFolderName) {
            path += `\\${data.parentFolderName}`;
          }
          path += `\\${data.projectNumber} ${data.projectName}`;
          return path;
        },
        filter: true,
        minWidth: 300,
      },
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
    ];
  });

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

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('PROJECTFOLDERCREATOR_ADMIN'));
    });
    this.loadStandards();
    this.loadProjectFolders();
  }

  protected onSuccess() {
    this.telemetryContextService.recordAction('save', 'Queued Project Folder Creation');
    this.showCreateModal.set(false);
    this.showSuccessModal.set(true);
    this.loadProjectFolders();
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
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Project.LoadLog',
      'project-folder-creator',
    );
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
