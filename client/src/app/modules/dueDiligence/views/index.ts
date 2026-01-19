import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { DueDiligenceAoiCard } from 'app/modules/dueDiligence/components/due-diligence-aoi-card';
import { DueDiligenceOutputListCard } from 'app/modules/dueDiligence/components/due-diligence-output-list-card';
import { DueDiligenceOutputOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-output-options-modal';
import { DueDiligenceProjectInfoCard } from 'app/modules/dueDiligence/components/due-diligence-project-info-card';
import { DueDiligenceServiceListCard } from 'app/modules/dueDiligence/components/due-diligence-service-list-card';
import { DueDiligenceServiceOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-service-options-modal';
import { DueDiligenceSuccessModal } from 'app/modules/dueDiligence/components/due-diligence-success-modal';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import type { DueDiligenceReportRequestSubmission } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-request';
import {
  DueDiligenceServiceOptionViewModel,
  DueDiligenceServiceOutputOptionViewModel,
  DueDiligenceServiceOutputViewModel,
  DueDiligenceServiceViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-service';
import { FileService } from 'app/services/files/file-service';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-due-diligence',
  imports: [
    Button,
    DueDiligenceAoiCard,
    DueDiligenceOutputListCard,
    DueDiligenceOutputOptionsModal,
    DueDiligenceProjectInfoCard,
    DueDiligenceServiceListCard,
    DueDiligenceServiceOptionsModal,
    DueDiligenceSuccessModal,
    Icon,
    NavBar,
    NavBarItemInternalLink,
    PageComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar pageTitle="Due Diligence">
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence']"
            >Home</app-nav-bar-item-internal-link
          >
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/admin']"
            >Admin</app-nav-bar-item-internal-link
          >

          <app-button
            icon="refresh"
            text="Refresh"
            color="Secondary"
            size="Small"
            [loading]="isLoading()"
            (click)="reload()" />
        </app-nav-bar>
      </ng-template>

      <div class="flex h-full flex-col gap-6 overflow-y-auto p-6">
        <div class="grid grid-cols-1 gap-6 lg:grid-cols-2">
          <app-due-diligence-aoi-card
            [aoiFile]="aoiFile()"
            (aoiFileSelected)="onAoiFilesSelected($event)" />

          <app-due-diligence-project-info-card
            [form]="form"
            [logoFile]="logoFile()"
            [isSubmitting]="isSubmitting()"
            (logoFileSelected)="onLogoFilesSelected($event)"
            (includeReportToggled)="toggleIncludeReport()" />
        </div>

        <div class="grid grid-cols-1 gap-6 lg:grid-cols-2">
          <app-due-diligence-service-list-card
            [services]="services()"
            [selectedServiceIds]="selectedServiceIds()"
            [isLoading]="isLoading()"
            (serviceToggled)="toggleService($event)"
            (optionsOpened)="openServiceOptions($event)" />

          <app-due-diligence-output-list-card
            [outputs]="outputs()"
            [selectedOutputIds]="selectedOutputIds()"
            [selectedServiceIds]="selectedServiceIds()"
            [isLoading]="isLoading()"
            (outputToggled)="toggleOutput($event)"
            (optionsOpened)="openOutputOptions($event)" />
        </div>

        @if (errorMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ errorMessage() }}</span>
          </div>
        }

        <div class="flex items-center justify-between gap-4">
          <div class="text-sm opacity-70">
            {{ selectedServiceCount() }} downloads, {{ selectedOutputCount() }} exhibits selected
          </div>

          <app-button
            icon="play_arrow"
            text="Start Processing"
            color="Primary"
            [disabled]="!canSubmit()"
            [loading]="isSubmitting()"
            (click)="startProcessing()" />
        </div>
      </div>

      <app-due-diligence-service-options-modal
        [(visible)]="showServiceOptionsModal"
        [service]="activeService()"
        [isLoading]="serviceOptionsLoading()"
        [values]="serviceOptionValues()"
        (valueChanged)="onServiceOptionValueChanged($event)" />

      <app-due-diligence-output-options-modal
        [(visible)]="showOutputOptionsModal"
        [service]="activeOutputService()"
        [isLoading]="outputOptionsLoading()"
        [values]="outputOptionValues()"
        (valueChanged)="onOutputOptionValueChanged($event)" />

      <app-due-diligence-success-modal
        [(visible)]="showSuccessModal"
        [requestId]="createdRequestId()" />
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceIndex implements OnInit {
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);
  private readonly dueDiligenceReportRequestsService = inject(DueDiligenceReportRequestsService);
  private readonly fb = inject(FormBuilder);
  private readonly fileService = inject(FileService);

  protected readonly isLoading = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');

  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);
  protected readonly selectedServiceIds = signal<Set<number>>(new Set<number>());
  protected readonly selectedOutputIds = signal<Set<number>>(new Set<number>());
  protected readonly aoiFile = signal<File | null>(null);
  protected readonly logoFile = signal<File | null>(null);

  protected readonly showServiceOptionsModal = signal(false);
  protected readonly serviceOptionsLoading = signal(false);
  protected readonly activeService = signal<DueDiligenceServiceViewModel | null>(null);
  protected readonly serviceOptionValues = signal<Record<number, string>>({});

  protected readonly showOutputOptionsModal = signal(false);
  protected readonly outputOptionsLoading = signal(false);
  protected readonly activeOutputService = signal<DueDiligenceServiceViewModel | null>(null);
  protected readonly outputOptionValues = signal<Record<number, string>>({});

  protected readonly showSuccessModal = signal(false);
  protected readonly createdRequestId = signal<number | null>(null);

  protected readonly form: FormGroup<{
    projectName: FormControl<string>;
    projectNumber: FormControl<string>;
    companyName: FormControl<string>;
    drawnBy: FormControl<string>;
    mapScale: FormControl<string>;
    includeReport: FormControl<boolean>;
  }> = this.fb.group({
    projectName: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    projectNumber: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    companyName: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    drawnBy: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    mapScale: this.fb.control('0', { validators: [Validators.required], nonNullable: true }),
    includeReport: this.fb.control(true, { nonNullable: true }),
  });

  protected readonly selectedServiceCount = computed(() => this.selectedServiceIds().size);
  protected readonly selectedOutputCount = computed(() => this.selectedOutputIds().size);

  protected readonly outputs = computed(() => {
    const allServices = this.services();
    const rows: Array<
      DueDiligenceServiceOutputViewModel & { serviceName: string; optionCount: number }
    > = [];
    for (const svc of allServices) {
      const optionCount = svc.outputOptions.length;
      for (const output of svc.outputs) {
        rows.push({ ...output, serviceName: svc.name, optionCount });
      }
    }
    rows.sort((a, b) => a.name.localeCompare(b.name));
    return rows;
  });

  ngOnInit(): void {
    this.reload();
  }

  protected reload() {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.dueDiligenceServicesService.getAllServices().subscribe({
      next: (services) => {
        const next = [...services].sort((a, b) => a.name.localeCompare(b.name));
        this.services.set(next);

        // Default all services and outputs to selected
        const allServiceIds = new Set(next.map((s) => s.id));
        this.selectedServiceIds.set(allServiceIds);

        const allOutputIds = new Set<number>();
        for (const s of next) {
          for (const o of s.outputs) {
            allOutputIds.add(o.id);
          }
        }
        this.selectedOutputIds.set(allOutputIds);

        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load Due Diligence configuration.');
        this.isLoading.set(false);
      },
    });
  }

  protected onAoiFilesSelected(file: File | null) {
    this.aoiFile.set(file);
  }

  protected onLogoFilesSelected(file: File | null) {
    this.logoFile.set(file);
  }

  protected toggleIncludeReport() {
    this.form.controls.includeReport.setValue(!this.form.controls.includeReport.value);
  }

  protected toggleService(serviceId: number) {
    this.selectedServiceIds.update((current) => {
      const next = new Set(current);
      if (next.has(serviceId)) {
        next.delete(serviceId);
        // Also deselect any outputs belonging to this service
        const service = this.services().find((s) => s.id === serviceId);
        if (service) {
          this.selectedOutputIds.update((currentOutputs) => {
            const nextOutputs = new Set(currentOutputs);
            for (const output of service.outputs) {
              nextOutputs.delete(output.id);
            }
            return nextOutputs;
          });
        }
      } else {
        next.add(serviceId);
      }
      return next;
    });
  }

  protected toggleOutput(outputId: number) {
    this.selectedOutputIds.update((current) => {
      const next = new Set(current);
      if (next.has(outputId)) next.delete(outputId);
      else next.add(outputId);
      return next;
    });
  }

  protected openServiceOptions(serviceId: number) {
    this.showServiceOptionsModal.set(true);
    this.serviceOptionsLoading.set(true);
    this.activeService.set(null);

    this.dueDiligenceServicesService.getServiceById(serviceId).subscribe({
      next: (service) => {
        this.activeService.set(service);
        this.serviceOptionValues.update((current) => {
          const next = { ...current };
          for (const opt of service.options) {
            if (next[opt.id] === undefined) {
              next[opt.id] = opt.defaultValue;
            }
          }
          return next;
        });
        this.serviceOptionsLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load service options.');
        this.serviceOptionsLoading.set(false);
      },
    });
  }

  protected openOutputOptions(serviceId: number) {
    this.showOutputOptionsModal.set(true);
    this.outputOptionsLoading.set(true);
    this.activeOutputService.set(null);

    this.dueDiligenceServicesService.getServiceById(serviceId).subscribe({
      next: (service) => {
        this.activeOutputService.set(service);
        this.outputOptionValues.update((current) => {
          const next = { ...current };
          for (const opt of service.outputOptions) {
            if (next[opt.id] === undefined) {
              next[opt.id] = opt.defaultValue;
            }
          }
          return next;
        });
        this.outputOptionsLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load exhibit options.');
        this.outputOptionsLoading.set(false);
      },
    });
  }

  protected onServiceOptionValueChanged(event: {
    option: DueDiligenceServiceOptionViewModel;
    value: string;
  }) {
    this.serviceOptionValues.update((current) => ({ ...current, [event.option.id]: event.value }));
  }

  protected onOutputOptionValueChanged(event: {
    option: DueDiligenceServiceOutputOptionViewModel;
    value: string;
  }) {
    this.outputOptionValues.update((current) => ({ ...current, [event.option.id]: event.value }));
  }

  protected startProcessing() {
    if (!this.canSubmit()) return;

    const aoi = this.aoiFile();
    const logo = this.logoFile();
    if (!aoi || !logo) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.createdRequestId.set(null);

    forkJoin({
      aoi: this.fileService.uploadAttachment(aoi),
      logo: this.fileService.uploadAttachment(logo),
    }).subscribe({
      next: (uploaded) => {
        const submission: DueDiligenceReportRequestSubmission = {
          fileName: aoi.name,
          fileType: aoi.type || this.getFileExtension(aoi.name),
          fileSize: aoi.size,
          fileUrl: uploaded.aoi.azureUri,
          projectName: this.form.controls.projectName.value,
          projectNumber: this.form.controls.projectNumber.value,
          companyName: this.form.controls.companyName.value,
          drawnBy: this.form.controls.drawnBy.value,
          logoUrl: uploaded.logo.azureUri,
          mapScale: this.toIntOrZero(this.form.controls.mapScale.value),
          includeReport: this.form.controls.includeReport.value,
        };

        this.dueDiligenceReportRequestsService.create(submission).subscribe({
          next: (created) => {
            this.createdRequestId.set(created.id);
            this.showSuccessModal.set(true);
            this.isSubmitting.set(false);
          },
          error: () => {
            this.errorMessage.set('Failed to create report request.');
            this.isSubmitting.set(false);
          },
        });
      },
      error: () => {
        this.errorMessage.set('Failed to upload files.');
        this.isSubmitting.set(false);
      },
    });
  }

  protected canSubmit() {
    return this.form.valid && !!this.aoiFile() && !!this.logoFile() && !this.isSubmitting();
  }

  private toIntOrZero(value: string) {
    const n = Number.parseInt(value, 10);
    return Number.isFinite(n) ? n : 0;
  }

  private getFileExtension(fileName: string) {
    const idx = fileName.lastIndexOf('.');
    return idx >= 0 ? fileName.slice(idx + 1) : '';
  }
}
