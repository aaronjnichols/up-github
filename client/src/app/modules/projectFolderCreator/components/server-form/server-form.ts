import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { OfficeFormComponent } from 'app/modules/projectFolderCreator/components/office-form/office-form';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { OfficeViewModel } from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import {
  CreateServerRequest,
  ServerDetailViewModel,
  UpdateServerRequest,
} from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-server-form',
  imports: [Button, InputText, ReactiveFormsModule, OfficeFormComponent],
  template: `
    <form class="flex flex-col gap-3" [formGroup]="form" (ngSubmit)="submit()">
      <app-input-text
        id="server-name"
        label="Server Name"
        formControlName="name"
        [formControl]="form.controls.name" />

      <app-input-text id="server-alias" label="Alias" formControlName="alias" />

      <app-input-text
        id="server-base-directory"
        label="Base Directory"
        formControlName="baseDirectory"
        [formControl]="form.controls.baseDirectory" />

      <div>
        <div class="mb-1 flex items-center justify-between">
          <label class="label" for="office-selection"><span>Office</span></label>
          <button type="button" class="btn btn-outline btn-xs" (click)="showOfficeForm.set(true)">
            Add Office
          </button>
        </div>
        <select
          id="office-selection"
          class="select-bordered select w-full"
          formControlName="officeId">
          <option [ngValue]="0" disabled>Choose an office</option>
          @for (office of offices(); track office.id) {
            <option [ngValue]="office.id">{{ office.name }}</option>
          }
        </select>
        @if (
          form.controls.officeId.invalid &&
          (form.controls.officeId.dirty || form.controls.officeId.touched)
        ) {
          <span class="mt-1 text-xs text-error">Office is required</span>
        }
        @if (showOfficeForm()) {
          <div class="fixed inset-0 z-50 flex items-center justify-center bg-black/30">
            <div class="max-w-[90vw] min-w-[320px] rounded bg-base-100 p-6 shadow-lg">
              <app-office-form
                (success)="onOfficeCreated($event)"
                (cancelled)="showOfficeForm.set(false)" />
            </div>
          </div>
        }
      </div>
      <div>
        <div class="flex items-end gap-2">
          <app-input-text
            id="server-script-path"
            class="flex-1"
            label="Post-Creation Script Path (UNC)"
            [formControl]="form.controls.scriptPath"
            placeholder="\\\\server\\share\\scripts\\post-create.ps1"
            (input)="scriptStatus.set('Idle')" />
          <app-button
            type="button"
            text="Verify"
            icon="task_alt"
            color="Secondary"
            classes="btn-soft"
            [disabled]="isValidatingScript() || !form.value.scriptPath"
            (click)="validateScript()">
            @if (isValidatingScript()) {
              <span class="loading loading-xs loading-spinner"></span>
            }
          </app-button>
        </div>
        @if (scriptStatus() === 'Valid') {
          <span class="mt-1 text-xs text-success">Script exists and is accessible</span>
        } @else if (scriptStatus() === 'Invalid') {
          <span class="mt-1 text-xs text-error">Script not found or inaccessible</span>
        }
      </div>
      <div>
        <label class="label flex cursor-pointer items-center justify-start gap-3">
          <input
            type="checkbox"
            class="checkbox checkbox-primary"
            formControlName="isParentFolderRequired" />
          <span class="label-text">Parent Folder Required</span>
        </label>
      </div>
      <div>
        <span class="label mb-1">Standards</span>
        <div class="flex flex-col gap-2">
          @for (std of standards(); track std.id) {
            <label class="flex cursor-pointer items-center gap-2">
              <input
                type="checkbox"
                class="checkbox"
                [checked]="(form.value.standardIds ?? []).includes(std.id)"
                (change)="onStandardToggle(std.id, $event.target.checked)" />
              <span>{{ std.name }}</span>
            </label>
          }
        </div>
      </div>
      <div class="mt-4 flex justify-end gap-2">
        <app-button
          text="Cancel"
          color="Secondary"
          classes="btn-sm min-w-20"
          (click)="cancelled.emit()" />
        <app-button
          type="submit"
          [text]="submitText()"
          color="Primary"
          classes="btn-sm min-w-20"
          [disabled]="form.invalid || isSubmitting()" />
      </div>
      @if (errorMessage()) {
        <p class="mt-2 text-xs text-error">{{ errorMessage() }}</p>
      }
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly officeService = inject(OfficeService);
  private readonly serverService = inject(ServerService);
  private readonly standardService = inject(StandardService);

  /** Server to edit. If null, creates a new server. */
  readonly server = input<ServerDetailViewModel | null>(null);

  /** Emitted on successful create or update with the resulting detail. */
  readonly success = output<ServerDetailViewModel>();
  /** Emitted when user cancels the form. */
  readonly cancelled = output<void>();

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    alias: [''],
    baseDirectory: ['', [Validators.required]],
    officeId: [0, [Validators.required]],
    isParentFolderRequired: [false],
    scriptPath: [''],
    standardIds: [[] as number[]],
  });
  protected readonly showOfficeForm = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly isValidatingScript = signal(false);
  protected readonly scriptStatus = signal<'Idle' | 'Valid' | 'Invalid'>('Idle');
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly offices = signal<OfficeViewModel[]>([]);
  protected readonly standards = signal<StandardViewModel[]>([]);
  protected readonly submitText = signal('Create');

  protected onOfficeCreated(newOffice: OfficeViewModel): void {
    const updated = [...this.offices(), newOffice].sort((a, b) =>
      (a.name ?? '').localeCompare(b.name ?? ''),
    );
    this.offices.set(updated);
    this.form.patchValue({ officeId: newOffice.id });
    this.showOfficeForm.set(false);
  }

  protected onStandardToggle(id: number, checked: boolean): void {
    const current = this.form.value.standardIds ?? [];
    if (checked) {
      if (!current.includes(id)) {
        this.form.patchValue({ standardIds: [...current, id] });
      }
    } else {
      this.form.patchValue({ standardIds: current.filter((x) => x !== id) });
    }
  }

  protected validateScript(): void {
    const path = this.form.value.scriptPath;
    if (!path) {
      this.scriptStatus.set('Idle');
      return;
    }

    this.isValidatingScript.set(true);
    this.serverService.validateScriptPath(path).subscribe({
      next: (isValid) => {
        this.scriptStatus.set(isValid ? 'Valid' : 'Invalid');
        this.isValidatingScript.set(false);
      },
      error: () => {
        this.scriptStatus.set('Invalid');
        this.isValidatingScript.set(false);
      },
    });
  }

  constructor() {
    effect(() => {
      const s = this.server();
      if (s) {
        this.form.patchValue({
          name: s.name ?? '',
          alias: s.alias ?? '',
          baseDirectory: s.baseDirectory ?? '',
          officeId: s.officeId,
          isParentFolderRequired: s.isParentFolderRequired,
          scriptPath: s.scriptPath ?? '',
          standardIds: (s.standards ?? []).map((std) => std.id),
        });
        this.submitText.set('Update');
      } else {
        this.form.reset({
          name: '',
          alias: '',
          baseDirectory: '',
          officeId: 0,
          isParentFolderRequired: false,
          scriptPath: '',
          standardIds: [],
        });
        this.submitText.set('Create');
      }
    });
    this.officeService.getAll().subscribe({
      next: (items) => {
        const sorted = (items ?? [])
          .slice()
          .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''));
        this.offices.set(sorted);
        const current = this.server();
        if (!current && sorted.length > 0 && (this.form.value.officeId ?? 0) === 0) {
          this.form.patchValue({ officeId: sorted[0].id });
        }
      },
      error: () => {
        this.offices.set([]);
      },
    });
    this.standardService.getAll().subscribe({
      next: (items) => {
        const sorted = (items ?? [])
          .slice()
          .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''));
        this.standards.set(sorted);
      },
      error: () => {
        this.standards.set([]);
      },
    });
  }

  protected submit(): void {
    if (this.form.invalid || this.isSubmitting()) return;
    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const values = this.form.getRawValue();
    const name = values.name ?? '';
    const alias = values.alias ?? null;
    const baseDirectory = values.baseDirectory ?? '';
    const officeId = values.officeId ?? 0;
    const isParentFolderRequired = values.isParentFolderRequired ?? false;
    const scriptPath = values.scriptPath ?? null;
    const standardIds = values.standardIds ?? [];

    const s = this.server();
    if (!s) {
      const request: CreateServerRequest = {
        name,
        alias,
        baseDirectory,
        officeId,
        isParentFolderRequired,
        scriptPath,
      };
      this.serverService.create(request).subscribe({
        next: (created) => {
          if (standardIds.length > 0) {
            const addRequests = standardIds.map((stdId) =>
              this.serverService.addStandard(created.id, { standardId: stdId }),
            );
            forkJoin(addRequests).subscribe({
              next: () => {
                this.serverService.getById(created.id).subscribe({
                  next: (detail) => {
                    this.success.emit(detail);
                    this.isSubmitting.set(false);
                  },
                  error: () => {
                    this.errorMessage.set('Failed to load created server');
                    this.isSubmitting.set(false);
                  },
                });
              },
              error: () => {
                this.errorMessage.set('Failed to add standards');
                this.isSubmitting.set(false);
              },
            });
          } else {
            this.serverService.getById(created.id).subscribe({
              next: (detail) => {
                this.success.emit(detail);
                this.isSubmitting.set(false);
              },
              error: () => {
                this.errorMessage.set('Failed to load created server');
                this.isSubmitting.set(false);
              },
            });
          }
        },
        error: () => {
          this.errorMessage.set('Failed to create server');
          this.isSubmitting.set(false);
        },
      });
    } else {
      const request: UpdateServerRequest = {
        name,
        alias,
        baseDirectory,
        officeId,
        isParentFolderRequired,
        scriptPath,
      };
      this.serverService.update(s.id, request).subscribe({
        next: (updated) => {
          const currentStandardIds = (s.standards ?? []).map((std) => std.id);
          const toAdd = standardIds.filter((id) => !currentStandardIds.includes(id));
          const toRemove = currentStandardIds.filter((id) => !standardIds.includes(id));

          const addRequests = toAdd.map((stdId) =>
            this.serverService.addStandard(s.id, { standardId: stdId }),
          );
          const removeRequests = toRemove.map((stdId) =>
            this.serverService.removeStandard(s.id, stdId),
          );
          const allRequests = [...addRequests, ...removeRequests];

          if (allRequests.length > 0) {
            forkJoin(allRequests).subscribe({
              next: () => {
                this.serverService.getById(updated.id).subscribe({
                  next: (detail) => {
                    this.success.emit(detail);
                    this.isSubmitting.set(false);
                  },
                  error: () => {
                    this.errorMessage.set('Failed to load updated server');
                    this.isSubmitting.set(false);
                  },
                });
              },
              error: () => {
                this.errorMessage.set('Failed to update standards');
                this.isSubmitting.set(false);
              },
            });
          } else {
            this.serverService.getById(updated.id).subscribe({
              next: (detail) => {
                this.success.emit(detail);
                this.isSubmitting.set(false);
              },
              error: () => {
                this.errorMessage.set('Failed to load updated server');
                this.isSubmitting.set(false);
              },
            });
          }
        },
        error: () => {
          this.errorMessage.set('Failed to update server');
          this.isSubmitting.set(false);
        },
      });
    }
  }
}
