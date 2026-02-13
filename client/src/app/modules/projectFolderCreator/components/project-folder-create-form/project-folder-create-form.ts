import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { ProjectFolderService } from 'app/modules/projectFolderCreator/services/project-folder.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { CreateProjectFolderRequest } from 'app/modules/projectFolderCreator/viewmodels/project-folder.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';

@Component({
  selector: 'app-project-folder-create-form',
  imports: [Button, DropDown, Icon, InputText, Modal, ReactiveFormsModule],
  template: `
    <div class="flex flex-col gap-6 py-4">
      <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-6">
        <div class="w-full">
          <label class="label" for="office-selection">
            <span class="font-semibold">Office</span>
          </label>
          <app-dropdown
            id="office-selection"
            [items]="offices()"
            [selectedItem]="form.controls.office.value"
            placeholder="Select an office"
            (selectionChange)="onOfficeSelected($event)"
            class="w-full">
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
            [selectedItem]="form.controls.standard.value"
            [disabled]="!selectedOfficeId() || isSubmitting()"
            placeholder="Select a standard"
            (selectionChange)="onStandardSelected($event)"
            class="w-full">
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

        @if (selectedServer()?.isParentFolderRequired) {
          <div class="w-full">
            <div class="flex items-end gap-2">
              <div class="flex-1">
                <label class="label" for="parent-folder-selection">
                  <span class="font-semibold">Parent Folder</span>
                </label>
                <app-dropdown
                  id="parent-folder-selection"
                  [items]="parentFolders()"
                  [selectedItem]="form.controls.parentFolder.value"
                  [disabled]="isSubmitting() || isLoadingFolders()"
                  placeholder="Select a parent folder"
                  (selectionChange)="onParentFolderSelected($event)"
                  class="w-full">
                  <ng-template #selected let-item>
                    <div>
                      {{ item }}
                    </div>
                  </ng-template>
                  <ng-template #item let-item>
                    <div class="px-4 py-3">
                      {{ item }}
                    </div>
                  </ng-template>
                </app-dropdown>
              </div>
              <app-button
                text="Create New Folder"
                color="Ghost"
                (click)="openCreateFolderModal()"
                [disabled]="isSubmitting() || isLoadingFolders()" />
            </div>
          </div>
        }

        <app-input-text
          [formControl]="form.controls.projectNumber"
          placeholder="Enter project number"
          label="Project Number"
          [inputClasses]="
            'input-transition ' + (isProjectNumberEightChars() ? 'input-success-highlight' : '')
          " />

        <app-input-text
          [formControl]="form.controls.projectName"
          placeholder="Enter project name (optional)"
          label="Project Name"
          patternError="Project name must contain only alphanumeric characters and spaces" />

        @if (uncPath()) {
          <div class="flex flex-col gap-1">
            <span class="text-xs font-semibold text-base-content/60">Target Path:</span>
            <span class="text-sm font-bold break-all text-base-content/80">{{ uncPath() }}</span>
          </div>
        }

        @if (errorMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ errorMessage() }}</span>
          </div>
        }

        <div class="modal-action">
          <app-button
            text="Cancel"
            color="Neutral"
            (click)="canceled.emit()"
            [disabled]="isSubmitting()" />
          <app-button
            type="submit"
            text="Create Project Folder"
            color="Primary"
            [disabled]="form.invalid || isSubmitting()" />
        </div>
      </form>
    </div>

    <app-modal
      [(visible)]="isFolderModalOpen"
      title="Create New Parent Folder"
      (closed)="closeCreateFolderModal()">
      @if (isFolderModalOpen()) {
        <div class="flex flex-col gap-4 py-4">
          <app-input-text
            [formControl]="newFolderForm.controls.folderName"
            placeholder="Enter folder name"
            label="Folder Name" />

          @if (folderCreationMessage()) {
            <div class="alert" [class]="isFolderCreationError() ? 'alert-error' : 'alert-success'">
              <app-icon [iconCode]="isFolderCreationError() ? 'error' : 'check_circle'" />
              <span>{{ folderCreationMessage() }}</span>
            </div>
          }

          <div class="modal-action">
            <app-button
              text="Cancel"
              color="Neutral"
              (click)="closeCreateFolderModal()"
              [disabled]="isCreatingFolder()" />
            <app-button
              text="Create Parent Folder"
              color="Primary"
              (click)="createParentFolder()"
              [disabled]="newFolderForm.invalid || isCreatingFolder()" />
          </div>
        </div>
      }
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host ::ng-deep .input-success-highlight {
      background-color: color-mix(
        in srgb,
        var(--color-success) 20%,
        var(--color-base-100)
      ) !important;
    }
    :host ::ng-deep .input-transition {
      transition: background-color 200ms ease;
    }
  `,
})
export class ProjectFolderCreateForm {
  private readonly fb = inject(FormBuilder);
  private readonly projectFolderService = inject(ProjectFolderService);
  private readonly serverService = inject(ServerService);

  standards = input.required<StandardDetailViewModel[]>();
  canceled = output<void>();
  success = output<void>();

  protected readonly form = this.fb.group({
    office: this.fb.control<{ id: number; name: string } | null>(null, Validators.required),
    standard: this.fb.control<StandardDetailViewModel | null>(null, Validators.required),
    parentFolder: this.fb.control<string | null>(null),
    projectNumber: this.fb.control({ value: '', disabled: true }, [Validators.required]),
    projectName: this.fb.control({ value: '', disabled: true }, [
      Validators.maxLength(35),
      Validators.pattern(/^[a-zA-Z0-9 ]*$/),
    ]),
  });

  protected readonly projectNumberValue = toSignal(this.form.controls.projectNumber.valueChanges, {
    initialValue: this.form.controls.projectNumber.value,
  });

  protected readonly projectNameValue = toSignal(this.form.controls.projectName.valueChanges, {
    initialValue: this.form.controls.projectName.value,
  });

  protected readonly parentFolderValue = toSignal(this.form.controls.parentFolder.valueChanges, {
    initialValue: this.form.controls.parentFolder.value,
  });

  protected readonly isProjectNumberEightChars = computed(
    () => (this.projectNumberValue()?.length ?? 0) === 8,
  );

  protected readonly uncPath = computed(() => {
    const server = this.selectedServer();
    const projectNumber = this.projectNumberValue()?.trim() ?? '';
    if (!server || !projectNumber) return '';

    let path = '';
    if (server.name && !server.baseDirectory.startsWith('\\\\')) {
      path = `\\\\${server.name}\\`;
    }

    path += server.baseDirectory;

    if (!path.endsWith('\\') && !path.endsWith('/')) {
      path += '\\';
    }

    const parentFolder = this.parentFolderValue();
    if (parentFolder) {
      path += parentFolder;
      if (!path.endsWith('\\') && !path.endsWith('/')) {
        path += '\\';
      }
    }

    path += projectNumber;

    const projectName = this.projectNameValue()?.trim();
    if (projectName) {
      path += ' ' + projectName;
    }

    return path;
  });

  protected readonly newFolderForm = this.fb.group({
    folderName: this.fb.control('', Validators.required),
  });

  protected readonly selectedOfficeId = signal<number | null>(null);
  protected readonly selectedStandard = signal<StandardDetailViewModel | null>(null);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly parentFolders = signal<string[]>([]);
  protected readonly isLoadingFolders = signal(false);
  protected readonly isFolderModalOpen = signal(false);
  protected readonly isCreatingFolder = signal(false);
  protected readonly folderCreationMessage = signal('');
  protected readonly isFolderCreationError = signal(false);

  protected readonly selectedServer = computed(() => {
    const standard = this.selectedStandard();
    const officeId = this.selectedOfficeId();
    if (!standard || !officeId) return null;
    return standard.servers.find((s) => s.office.id === officeId) ?? null;
  });

  protected readonly offices = computed(() => {
    const standards = this.standards();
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
    return this.standards()
      .filter((standard) => standard.servers.some((server) => server.office.id === officeId))
      .sort((a, b) => a.name.localeCompare(b.name));
  });

  protected onOfficeSelected(office: { id: number; name: string } | null) {
    this.selectedOfficeId.set(office?.id ?? null);
    this.form.controls.office.setValue(office);
    if (this.selectedStandard()) {
      this.selectedStandard.set(null);
      this.form.controls.standard.setValue(null);
    }
    this.form.controls.standard.setValue(null);
    this.form.controls.parentFolder.setValue(null);
    this.parentFolders.set([]);
    this.form.controls.projectNumber.disable();
    this.form.controls.projectName.disable();
  }

  protected onStandardSelected(standard: StandardDetailViewModel | null) {
    this.selectedStandard.set(standard);
    this.form.controls.standard.setValue(standard);
    this.form.controls.parentFolder.setValue(null);
    this.parentFolders.set([]);

    if (standard) {
      this.form.controls.projectNumber.enable();
      this.form.controls.projectName.enable();

      const server = this.selectedServer();
      if (server?.isParentFolderRequired) {
        this.form.controls.parentFolder.setValidators(Validators.required);
        this.form.controls.parentFolder.updateValueAndValidity();
        this.loadParentFolders(server.id);
      } else {
        this.form.controls.parentFolder.clearValidators();
        this.form.controls.parentFolder.updateValueAndValidity();
      }
    } else {
      this.form.controls.projectNumber.disable();
      this.form.controls.projectName.disable();
    }
  }

  protected onParentFolderSelected(folder: string | null) {
    this.form.controls.parentFolder.setValue(folder);
  }

  protected openCreateFolderModal() {
    this.newFolderForm.reset();
    this.folderCreationMessage.set('');
    this.isFolderCreationError.set(false);
    this.isFolderModalOpen.set(true);
  }

  protected closeCreateFolderModal() {
    if (this.isCreatingFolder()) return;
    this.isFolderModalOpen.set(false);
  }

  protected createParentFolder() {
    const server = this.selectedServer();
    const folderName = this.newFolderForm.controls.folderName.value;

    if (!server || !folderName) return;

    this.isCreatingFolder.set(true);
    this.folderCreationMessage.set('');

    this.serverService.createDirectory(server.id, { directoryName: folderName }).subscribe({
      next: () => {
        this.isFolderCreationError.set(false);
        this.folderCreationMessage.set('Created Successfully');

        this.serverService.getDirectories(server.id).subscribe({
          next: (folders) => {
            this.parentFolders.set(folders);
            this.form.controls.parentFolder.setValue(folderName);
            setTimeout(() => {
              this.isCreatingFolder.set(false);
              this.closeCreateFolderModal();
            }, 500);
          },
        });
      },
      error: (err) => {
        this.isFolderCreationError.set(true);
        this.folderCreationMessage.set(
          err?.error?.message ?? err?.message ?? 'Failed to create folder',
        );
        this.isCreatingFolder.set(false);
      },
    });
  }

  private loadParentFolders(serverId: number) {
    this.isLoadingFolders.set(true);
    this.serverService.getDirectories(serverId).subscribe({
      next: (folders) => {
        this.parentFolders.set(folders);
        this.isLoadingFolders.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load parent folders');
        this.isLoadingFolders.set(false);
      },
    });
  }

  protected onSubmit() {
    if (this.form.invalid || !this.selectedStandard() || !this.selectedOfficeId()) return;
    const standard = this.selectedStandard()!;
    const server = this.selectedServer();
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
      parentFolderName: this.form.controls.parentFolder.value ?? undefined,
    };
    this.projectFolderService.createProjectFolders(request).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.form.enable();
        this.form.reset();
        this.selectedOfficeId.set(null);
        this.selectedStandard.set(null);
        this.parentFolders.set([]);
        this.success.emit();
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
}
