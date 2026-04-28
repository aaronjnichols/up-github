import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { DueDiligenceAoiCard } from 'app/modules/dueDiligence/components/due-diligence-aoi-card';
import { DueDiligenceNavBar } from 'app/modules/dueDiligence/components/due-diligence-nav-bar';
import { DueDiligenceOutputListCard } from 'app/modules/dueDiligence/components/due-diligence-output-list-card';
import { DueDiligenceOutputOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-output-options-modal';
import { DueDiligenceProjectInfoCard } from 'app/modules/dueDiligence/components/due-diligence-project-info-card';
import { DueDiligenceServiceListCard } from 'app/modules/dueDiligence/components/due-diligence-service-list-card';
import { DueDiligenceServiceOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-service-options-modal';
import { DueDiligenceSuccessModal } from 'app/modules/dueDiligence/components/due-diligence-success-modal';
import { DueDiligenceReportPromptProfilesService } from 'app/modules/dueDiligence/services/due-diligence-report-prompt-profiles.service';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import { DueDiligenceReportPromptProfileSummaryViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-prompt-profile';
import type {
  DueDiligenceReportRequestFileViewModel,
  DueDiligenceReportRequestSubmission,
  DueDiligenceReportRequestViewModel,
  ReportRequestOutputSubmission,
  ReportRequestServiceSubmission,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-report-request';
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
    Card,
    DueDiligenceAoiCard,
    DueDiligenceNavBar,
    DueDiligenceOutputListCard,
    DueDiligenceOutputOptionsModal,
    DueDiligenceProjectInfoCard,
    DueDiligenceServiceListCard,
    DueDiligenceServiceOptionsModal,
    DueDiligenceSuccessModal,
    Icon,
    PageComponent,
    Table,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-due-diligence-nav-bar [isLoading]="isLoading()" [showRefresh]="false" />
      </ng-template>

      <div class="flex min-h-full flex-col gap-6 p-6 pb-10">
        <div role="tablist" class="tabs-box tabs">
          <button
            type="button"
            role="tab"
            class="tab"
            [class.tab-active]="activeTab() === 'new'"
            (click)="activeTab.set('new')">
            New Request
          </button>
          <button
            type="button"
            role="tab"
            class="tab"
            [class.tab-active]="activeTab() === 'history'"
            (click)="switchToHistory()">
            Request History
          </button>
        </div>

        @if (activeTab() === 'new') {
          <div class="grid grid-cols-1 gap-6 xl:grid-cols-12 xl:items-start">
            <div class="order-2 xl:order-1 xl:col-span-5">
              <div
                class="flex flex-col gap-4 xl:sticky xl:top-6 xl:max-h-[calc(100dvh-7rem)] xl:self-start xl:overflow-y-auto xl:pr-2">
                <div class="rounded-box border border-base-300 bg-base-100 px-4 py-3 shadow-sm">
                  <div
                    class="text-xs font-semibold tracking-[0.24em] text-base-content/50 uppercase">
                    Request Builder
                  </div>
                  <div class="mt-1 text-sm opacity-70">
                    Select the downloads and exhibits you want, then queue the request once the AOI
                    is ready.
                  </div>
                </div>

                <app-due-diligence-project-info-card
                  [isSubmitting]="isSubmitting()"
                  [promptProfiles]="reportPromptProfiles()" />

                <app-card title="Downloads" bodyClasses="gap-3">
                  <div class="flex items-center justify-between gap-3 text-xs opacity-70">
                    <span>Source data and analysis services</span>
                    <span class="badge badge-sm">{{ services().length }}</span>
                  </div>

                  <app-due-diligence-service-list-card
                    [services]="services()"
                    [selectedServiceIds]="selectedServiceIds()"
                    [isLoading]="isLoading()"
                    (serviceToggled)="toggleService($event)"
                    (optionsOpened)="openServiceOptions($event)" />
                </app-card>

                <app-card title="Exhibits" bodyClasses="gap-3">
                  <div class="flex items-center justify-between gap-3 text-xs opacity-70">
                    <span>Generated mapping and deliverable outputs</span>
                    <span class="badge badge-sm">{{ outputs().length }}</span>
                  </div>

                  <app-due-diligence-output-list-card
                    [outputs]="outputs()"
                    [selectedOutputIds]="selectedOutputIds()"
                    [selectedServiceIds]="selectedServiceIds()"
                    [isLoading]="isLoading()"
                    (outputToggled)="toggleOutput($event)"
                    (optionsOpened)="openOutputOptions($event)" />
                </app-card>

                @if (errorMessage()) {
                  <div class="alert alert-error">
                    <app-icon iconCode="error" />
                    <span>{{ errorMessage() }}</span>
                  </div>
                }

                <app-card title="Submit" bodyClasses="gap-3">
                  <div class="flex items-center justify-between gap-3 text-xs opacity-70">
                    <span>{{ selectedServiceCount() }} downloads selected</span>
                    <span>{{ selectedOutputCount() }} exhibits selected</span>
                  </div>

                  <div class="rounded-box border border-base-300 bg-base-100 px-3 py-2">
                    <div
                      class="text-[11px] font-semibold tracking-[0.18em] text-base-content/55 uppercase">
                      Submission Requirements
                    </div>
                    <div class="mt-1 text-xs opacity-70">
                      These inputs are required before processing can begin.
                    </div>
                  </div>

                  <ul class="space-y-1 text-xs">
                    <li class="flex items-center gap-2">
                      <app-icon
                        [iconCode]="hasSelectedAoi() ? 'check_circle' : 'radio_button_unchecked'"
                        class="text-sm"
                        [class.text-success]="hasSelectedAoi()"
                        [class.opacity-40]="!hasSelectedAoi()" />
                      <span [class.opacity-50]="!hasSelectedAoi()">AOI selected</span>
                    </li>
                    <li class="flex items-center gap-2">
                      <app-icon
                        [iconCode]="
                          isProjectInfoReady() ? 'check_circle' : 'radio_button_unchecked'
                        "
                        class="text-sm"
                        [class.text-success]="isProjectInfoReady()"
                        [class.opacity-40]="!isProjectInfoReady()" />
                      <span [class.opacity-50]="!isProjectInfoReady()">Project info complete</span>
                    </li>
                    <li class="flex items-center gap-2">
                      <app-icon
                        [iconCode]="hasSelectedItems() ? 'check_circle' : 'radio_button_unchecked'"
                        class="text-sm"
                        [class.text-success]="hasSelectedItems()"
                        [class.opacity-40]="!hasSelectedItems()" />
                      <span [class.opacity-50]="!hasSelectedItems()">
                        Downloads or exhibits chosen
                      </span>
                    </li>
                  </ul>

                  <app-button
                    icon="play_arrow"
                    text="Queue for Processing"
                    color="Primary"
                    classes="w-full btn-sm"
                    [disabled]="!canSubmit()"
                    [loading]="isSubmitting()"
                    (click)="startProcessing()" />
                </app-card>
              </div>
            </div>

            <div class="order-1 xl:order-2 xl:col-span-7">
              <app-due-diligence-aoi-card (aoiFilesSelected)="onAoiFilesSelected($event)" />
            </div>
          </div>
        } @else {
          <div class="flex h-full min-h-0 flex-col gap-4">
            <div class="flex justify-end">
              <app-button
                icon="refresh"
                text="Refresh"
                color="Primary"
                classes="btn-sm"
                [loading]="isLoading()"
                [disabled]="isLoading()"
                (click)="refreshHistory()" />
            </div>

            <app-table
              class="flex min-h-0 flex-1 flex-col"
              [rowData]="reportRequests()"
              [columnDefs]="columnDefs"
              [defaultColumnDefs]="defaultColDef"
              [fullScreen]="true" />
          </div>
        }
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
})
export class DueDiligenceIndex implements OnInit {
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);
  private readonly dueDiligenceReportRequestsService = inject(DueDiligenceReportRequestsService);
  private readonly dueDiligenceReportPromptProfilesService = inject(
    DueDiligenceReportPromptProfilesService,
  );
  private readonly fileService = inject(FileService);

  protected readonly aoiCard = viewChild(DueDiligenceAoiCard);
  protected readonly projectInfoCard = viewChild(DueDiligenceProjectInfoCard);

  protected readonly isLoading = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly activeTab = signal<'new' | 'history'>('new');

  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);
  protected readonly reportPromptProfiles = signal<
    DueDiligenceReportPromptProfileSummaryViewModel[]
  >([]);
  protected readonly selectedServiceIds = signal<Set<number>>(new Set<number>());
  protected readonly selectedOutputIds = signal<Set<number>>(new Set<number>());
  protected readonly aoiFiles = signal<File[]>([]);
  protected readonly reportRequests = signal<DueDiligenceReportRequestViewModel[]>([]);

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

  protected readonly selectedServiceCount = computed(() => this.selectedServiceIds().size);
  protected readonly selectedOutputCount = computed(() => this.selectedOutputIds().size);
  protected readonly hasSelectedAoi = computed(() => this.aoiFiles().length > 0);
  protected readonly isProjectInfoReady = computed(() => {
    const info = this.projectInfoCard();
    return !!info && info.valid();
  });
  protected readonly hasSelectedItems = computed(
    () => this.selectedServiceCount() > 0 || this.selectedOutputCount() > 0,
  );

  protected readonly defaultColDef: ColDef = {
    sortable: true,
    filter: true,
    resizable: true,
  };

  protected readonly columnDefs: ColDef[] = [
    { field: 'projectName', headerName: 'Project Name', flex: 1 },
    { field: 'projectNumber', headerName: 'Project Number', width: 120 },
    { field: 'promptProfileName', headerName: 'Template', width: 180 },
    {
      field: 'createdUtc',
      headerName: 'Created',
      width: 150,
      valueFormatter: (params) => new Date(params.value).toLocaleString(),
    },
    {
      headerName: 'AOI Files',
      width: 150,
      valueGetter: (params) => {
        const files = params.data.files as DueDiligenceReportRequestFileViewModel[];
        if (!files || files.length === 0) return '';
        if (files.length === 1) return files[0].fileName;
        return `${files[0].fileName} (+${files.length - 1} more)`;
      },
    },
    {
      field: 'processingStartedUtc',
      headerName: 'Processing Started',
      width: 150,
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleString() : ''),
    },
    {
      field: 'processingCompletedUtc',
      headerName: 'Processing Completed',
      width: 150,
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleString() : ''),
    },
  ];

  protected readonly outputs = computed(() => {
    const allServices = this.services();
    const rows: (DueDiligenceServiceOutputViewModel & {
      serviceName: string;
      optionCount: number;
    })[] = [];
    for (const svc of allServices) {
      for (const output of svc.outputs) {
        rows.push({ ...output, serviceName: svc.name, optionCount: output.options.length });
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

    if (this.activeTab() === 'new') {
      forkJoin({
        services: this.dueDiligenceServicesService.getAllServices(),
        reportPromptProfiles: this.dueDiligenceReportPromptProfilesService.getActiveProfiles(),
      }).subscribe({
        next: ({ services, reportPromptProfiles }) => {
          const next = [...services].sort((a, b) => a.name.localeCompare(b.name));
          this.services.set(next);
          this.reportPromptProfiles.set(
            [...reportPromptProfiles].sort((a, b) => a.name.localeCompare(b.name)),
          );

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
        error: (error) => {
          this.errorMessage.set(
            this.getRequestErrorMessage(
              'Failed to load Due Diligence configuration.',
              'Failed to load Due Diligence configuration. The API may not be reachable.',
              error,
            ),
          );
          this.isLoading.set(false);
        },
      });
    } else {
      this.dueDiligenceReportRequestsService.getAll().subscribe({
        next: (requests) => {
          this.reportRequests.set(requests);
          this.isLoading.set(false);
        },
        error: (error) => {
          this.errorMessage.set(
            this.getRequestErrorMessage(
              'Failed to load request history.',
              'Failed to load request history. The API may not be reachable.',
              error,
            ),
          );
          this.isLoading.set(false);
        },
      });
    }
  }

  protected switchToHistory() {
    this.activeTab.set('history');
    this.reload();
  }

  protected refreshHistory() {
    if (this.activeTab() !== 'history') {
      return;
    }

    this.reload();
  }

  protected onAoiFilesSelected(files: File[]) {
    this.aoiFiles.set(files);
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
        // Also select all outputs belonging to this service by default
        const service = this.services().find((s) => s.id === serviceId);
        if (service) {
          this.selectedOutputIds.update((currentOutputs) => {
            const nextOutputs = new Set(currentOutputs);
            for (const output of service.outputs) {
              nextOutputs.add(output.id);
            }
            return nextOutputs;
          });
        }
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
          for (const output of service.outputs) {
            for (const opt of output.options) {
              if (next[opt.id] === undefined) {
                next[opt.id] = opt.defaultValue;
              }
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

    const info = this.projectInfoCard();
    if (!info) return;

    const aoiFiles = this.aoiFiles();
    if (!aoiFiles.length) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.createdRequestId.set(null);

    const uploads = aoiFiles.map((file) => this.fileService.uploadAttachment(file, 'duediligence'));

    forkJoin(uploads).subscribe({
      next: (responses) => {
        const selectedServices: ReportRequestServiceSubmission[] = [];
        const allServices = this.services();
        const selectedSvcIds = this.selectedServiceIds();
        const selectedOutIds = this.selectedOutputIds();
        const optionValues = this.serviceOptionValues();
        const outputOptionValues = this.outputOptionValues();

        for (const svc of allServices) {
          // Map Selected Outputs
          const selectedOutputs: ReportRequestOutputSubmission[] = [];
          for (const out of svc.outputs) {
            if (selectedOutIds.has(out.id)) {
              const outputOptions: Record<string, unknown> = {};
              for (const opt of out.options) {
                const val = outputOptionValues[opt.id] ?? opt.defaultValue;
                outputOptions[opt.code] = val;
              }

              selectedOutputs.push({
                code: out.code,
                options: Object.keys(outputOptions).length > 0 ? outputOptions : null,
              });
            }
          }

          if (!selectedSvcIds.has(svc.id) && selectedOutputs.length === 0) continue;

          // Map Service Options
          const serviceOptions: Record<string, unknown> = {};
          if (svc.options) {
            for (const opt of svc.options) {
              const val = optionValues[opt.id] ?? opt.defaultValue;
              serviceOptions[opt.code] = val;
            }
          }

          selectedServices.push({
            serviceId: svc.id,
            options: Object.keys(serviceOptions).length > 0 ? serviceOptions : null,
            selectedOutputs: selectedOutputs.length > 0 ? selectedOutputs : null,
          });
        }

        const submission: DueDiligenceReportRequestSubmission = {
          files: responses.map((r, i) => ({
            fileName: aoiFiles[i].name,
            fileType: aoiFiles[i].type || this.getFileExtension(aoiFiles[i].name),
            fileSize: aoiFiles[i].size,
            fileUrl: r.azureUri,
          })),
          projectName: info.value().projectName,
          projectNumber: info.value().projectNumber,
          companyName: info.value().companyName,
          drawnBy: info.value().drawnBy,
          logoUrl: '',
          mapScale: this.toIntOrZero(info.value().mapScale),
          includeReport: info.value().includeReport,
          promptProfileId: info.value().includeReport ? info.value().promptProfileId : null,
          services: selectedServices,
        };

        this.dueDiligenceReportRequestsService.create(submission).subscribe({
          next: (created) => {
            this.createdRequestId.set(created.id);
            this.showSuccessModal.set(true);
            this.resetNewRequest();
            this.switchToHistory();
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
    const info = this.projectInfoCard();
    const hasReportTemplate = !info?.value().includeReport || info.value().promptProfileId !== null;
    return (
      !!info &&
      info.valid() &&
      hasReportTemplate &&
      !!this.aoiFiles().length &&
      !this.isSubmitting()
    );
  }

  private toIntOrZero(value: string) {
    const n = Number.parseInt(value, 10);
    return Number.isFinite(n) ? n : 0;
  }

  private getFileExtension(fileName: string) {
    const idx = fileName.lastIndexOf('.');
    return idx >= 0 ? fileName.slice(idx + 1) : '';
  }

  private getRequestErrorMessage(
    defaultMessage: string,
    unreachableMessage: string,
    error: unknown,
  ) {
    if (error instanceof HttpErrorResponse && error.status === 0) {
      return unreachableMessage;
    }

    return defaultMessage;
  }

  private resetNewRequest() {
    this.projectInfoCard()?.reset();
    this.aoiCard()?.reset();
    this.aoiFiles.set([]);
    this.serviceOptionValues.set({});
    this.outputOptionValues.set({});
    const allServiceIds = new Set(this.services().map((service) => service.id));
    this.selectedServiceIds.set(allServiceIds);
    const allOutputIds = new Set<number>();
    for (const service of this.services()) {
      for (const output of service.outputs) {
        allOutputIds.add(output.id);
      }
    }
    this.selectedOutputIds.set(allOutputIds);
  }
}
