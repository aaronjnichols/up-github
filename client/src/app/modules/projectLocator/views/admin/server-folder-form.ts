import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { InputText } from 'app/components/input-text/input-text';
import {
  IndexServerViewModel,
  ProjectLocatorService,
  ServerFolderExpandedViewModel,
  ServerFolderViewModel,
  ServerViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';

@Component({
  selector: 'app-server-folder-form',
  imports: [Button, Checkbox, InputText, ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="onSubmit()" class="py-4">
      <div class="flex flex-col gap-y-2">
        <div>
          <label class="label" for="serverId">
            <span>Server</span>
          </label>
          <select
            class="select w-full"
            [formControl]="form.controls.serverId"
            id="serverId"
            name="serverId">
            @for (server of servers(); track server.id) {
              <option [ngValue]="server.id">{{ server.name }}</option>
            }
          </select>
        </div>
        <div>
          <label class="label" for="indexServerId">
            <span>Index Server</span>
          </label>
          <select
            class="select w-full"
            [formControl]="form.controls.indexServerId"
            id="indexServerId"
            name="indexServerId">
            @for (indexServer of indexServers(); track indexServer.id) {
              <option [ngValue]="indexServer.id">{{ indexServer.name }}</option>
            }
          </select>
        </div>
        <app-input-text
          id="absolutePath"
          name="absolutePath"
          label="Folder Path"
          placeholder="Z:\\Server Backups\\..."
          [required]="true"
          [formControl]="form.controls.absolutePath" />
        <app-input-text
          id="indexName"
          name="indexName"
          label="Index Name"
          placeholder="server-share"
          [required]="true"
          [formControl]="form.controls.indexName" />
        <app-input-text
          id="pathAlias"
          name="pathAlias"
          label="Path Alias"
          placeholder="\\\\SERVER\\Share"
          [formControl]="form.controls.pathAlias" />
        <app-input-text
          id="minutesBetweenScans"
          name="minutesBetweenScans"
          label="Scan Interval (minutes)"
          type="number"
          placeholder="1440"
          [formControl]="form.controls.minutesBetweenScans" />
        <div class="w-full">
          <app-checkbox
            id="isEnabled"
            name="isEnabled"
            label="Enabled"
            [formControl]="form.controls.isEnabled" />
        </div>
      </div>
      <div class="divider my-6"></div>
      <div class="flex justify-end gap-3">
        <app-button text="Cancel" color="Neutral" (click)="onCancel()" />
        <app-button text="Save" color="Primary" type="submit" [disabled]="form.invalid" />
      </div>
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerFolderForm implements OnInit {
  private readonly fb = new FormBuilder();
  private readonly projectLocatorService = inject(ProjectLocatorService);

  readonly serverFolder = input<ServerFolderExpandedViewModel | undefined>();
  readonly servers = input.required<ServerViewModel[]>();
  readonly indexServers = input.required<IndexServerViewModel[]>();

  readonly submitted = output<ServerFolderExpandedViewModel>();
  readonly cancelled = output<void>();

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly form = this.fb.group({
    serverId: [null as number | null, [Validators.required]],
    indexServerId: [null as number | null, [Validators.required]],
    absolutePath: ['', [Validators.required]],
    indexName: ['', [Validators.required]],
    pathAlias: ['', [Validators.required]],
    minutesBetweenScans: [0, [Validators.required, Validators.min(1)]],
    isEnabled: [false],
  });

  ngOnInit(): void {
    const serverFolder = this.serverFolder();

    this.form.patchValue({
      serverId: serverFolder?.server?.id ?? null,
      indexServerId: serverFolder?.indexServer?.id ?? null,
      absolutePath: serverFolder?.absolutePath ?? '',
      indexName: serverFolder?.indexName ?? '',
      pathAlias: serverFolder?.pathAlias ?? '',
      minutesBetweenScans: serverFolder?.minutesBetweenScans ?? 0,
      isEnabled: serverFolder?.isEnabled ?? true,
    });
  }

  protected onSubmit(): void {
    if (this.form.valid) {
      this.isSubmitting.set(true);
      this.form.disable();
      this.errorMessage.set(null);

      const formValue = this.form.getRawValue();
      const serverFolder: ServerFolderViewModel = {
        id: this.serverFolder()?.id,
        serverId: formValue.serverId!,
        indexServerId: formValue.indexServerId!,
        absolutePath: formValue.absolutePath ?? '',
        indexName: formValue.indexName ?? '',
        pathAlias: formValue.pathAlias ?? '',
        minutesBetweenScans: formValue.minutesBetweenScans ?? 0,
        isEnabled: formValue.isEnabled ?? false,
        lastScanStartedUtc: this.serverFolder()?.lastScanStartedUtc,
        lastScanFinishedUtc: this.serverFolder()?.lastScanFinishedUtc,
        createdUtc: this.serverFolder()?.createdUtc ?? Date.now(),
        createdBy: this.serverFolder()?.createdBy ?? '',
        modifiedUtc: Date.now(),
        modifiedBy: '',
      };

      if (serverFolder.id) {
        this.projectLocatorService.updateServerFolder(serverFolder).subscribe({
          next: (updatedServerFolder) => {
            this.submitted.emit(updatedServerFolder);
          },
          error: (e: unknown) => {
            this.handleError(e);
          },
        });
      } else {
        this.projectLocatorService.addServerFolder(serverFolder).subscribe({
          next: (createdServerFolder) => {
            this.submitted.emit(createdServerFolder);
          },
          error: (e: unknown) => {
            this.handleError(e);
          },
        });
      }
    } else {
      this.errorMessage.set('Please correct the errors in the form before submitting.');
    }
  }

  private handleError(e: unknown): void {
    this.errorMessage.set(this.getErrorMessage(e));
    this.isSubmitting.set(false);
    this.form.enable();
  }

  private getErrorMessage(e: unknown): string {
    if (e instanceof HttpErrorResponse) {
      if (typeof e.error === 'string') return e.error;
      if (e.error?.message) return e.error.message;
      if (e.error?.title) return e.error.title;
      return e.message || 'An error occurred. Please try again.';
    }
    return 'An unexpected error occurred.';
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }
}
