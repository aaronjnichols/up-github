import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { FileInput } from 'app/components/file-input/file-input';
import { Icon } from 'app/components/icon/icon';
import { ToastService } from 'app/components/toast/toast.service';
import { DueDiligenceBuilderMap } from 'app/modules/dueDiligence/components/due-diligence-builder-map';
import { DueDiligenceOptionEditor } from 'app/modules/dueDiligence/components/due-diligence-option-editor';
import { DueDiligenceAoiPreviewService } from 'app/modules/dueDiligence/services/due-diligence-aoi-preview.service';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import {
  formatDueDiligenceArea,
  formatDueDiligenceBytes,
} from 'app/modules/dueDiligence/utils/due-diligence-utils';
import {
  DueDiligenceAoiDraft,
  DueDiligenceAoiPreviewResponse,
  DueDiligenceDrawnAoiDraft,
  DueDiligenceGeoJson,
  DueDiligenceUploadedAoiDraft,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-aoi-preview';
import {
  DueDiligenceServiceOptionViewModel,
  DueDiligenceServiceOutputViewModel,
  DueDiligenceServiceOutputOptionViewModel,
  DueDiligenceServiceViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-service';
import { FileService } from 'app/services/files/file-service';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';
import { firstValueFrom } from 'rxjs';

@Component({
  selector: 'app-due-diligence-new-request',
  imports: [
    Button,
    DueDiligenceBuilderMap,
    DueDiligenceOptionEditor,
    FileInput,
    Icon,
    ReactiveFormsModule,
  ],
  templateUrl: './new-request.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceNewRequest {
  private static readonly processingPreviewStoragePrefix = 'due-diligence:processing-preview:';

  private readonly aoiPreviewService = inject(DueDiligenceAoiPreviewService);
  private readonly dueDiligenceReportRequestsService = inject(DueDiligenceReportRequestsService);
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);
  private readonly fb = inject(FormBuilder);
  private readonly fileService = inject(FileService);
  private readonly router = inject(Router);
  private readonly toastService = inject(ToastService);

  protected readonly form = this.fb.group({
    projectName: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    projectNumber: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    companyName: this.fb.control('Atwell', {
      validators: [Validators.required],
      nonNullable: true,
    }),
    drawnBy: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    mapScale: this.fb.control<number | null>(null, {
      validators: [Validators.required, Validators.min(1)],
    }),
    includeReport: this.fb.control(true, { nonNullable: true }),
  });
  protected readonly activeAoiMode = signal<'upload' | 'draw'>('upload');
  protected readonly activeBasemapId = signal('hybrid');
  protected readonly drawDraft = signal<DueDiligenceDrawnAoiDraft>({
    mode: 'draw',
    drawnGeoJson: null,
  });
  protected readonly drawPreview = signal<DueDiligenceAoiPreviewResponse | null>(null);
  protected readonly drawPreviewError = signal('');
  protected readonly errorMessage = signal('');
  protected readonly isLoadingServices = signal(false);
  protected readonly isPreviewing = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly selectedOutputIds = signal<Set<number>>(new Set<number>());
  protected readonly selectedServiceIds = signal<Set<number>>(new Set<number>());
  protected readonly serviceOptionValues = signal<Record<number, string>>({});
  protected readonly outputOptionValues = signal<Record<number, string>>({});
  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);
  protected readonly uploadDraft = signal<DueDiligenceUploadedAoiDraft>({
    mode: 'upload',
    file: null,
  });
  protected readonly uploadPreview = signal<DueDiligenceAoiPreviewResponse | null>(null);
  protected readonly uploadPreviewError = signal('');
  protected readonly expandedServiceIds = signal<Set<number>>(new Set<number>());

  protected readonly aoiDraft = computed<DueDiligenceAoiDraft>(() =>
    this.activeAoiMode() === 'upload' ? this.uploadDraft() : this.drawDraft(),
  );
  protected readonly currentPreview = computed(() =>
    this.activeAoiMode() === 'upload' ? this.uploadPreview() : this.drawPreview(),
  );
  protected readonly currentPreviewError = computed(() =>
    this.activeAoiMode() === 'upload' ? this.uploadPreviewError() : this.drawPreviewError(),
  );
  protected readonly selectedServices = computed(() =>
    this.services().filter((service) => this.selectedServiceIds().has(service.id)),
  );
  protected readonly selectedOutputs = computed(() =>
    this.services().flatMap((service) =>
      service.outputs
        .filter((output) => output.isActive && this.selectedOutputIds().has(output.id))
        .map((output) => ({
          ...output,
          serviceName: service.name,
        })),
    ),
  );
  protected readonly queueBlockingReasons = computed(() => {
    const reasons: string[] = [];

    if (this.form.controls.projectName.invalid || this.form.controls.projectNumber.invalid) {
      reasons.push('Complete the project name and number');
    }

    if (this.form.controls.companyName.invalid || this.form.controls.drawnBy.invalid) {
      reasons.push('Fill out the project contact details');
    }

    if (this.form.controls.mapScale.invalid) {
      reasons.push('Enter a valid map scale');
    }

    if (!this.currentPreview()) {
      reasons.push(
        this.activeAoiMode() === 'upload'
          ? 'Validate the uploaded AOI'
          : 'Draw an AOI on the map',
      );
    }

    if (!this.selectedServiceIds().size) {
      reasons.push('Choose at least one dataset');
    }

    if (
      this.selectedServiceIds().size > 0 &&
      this.selectedServices().some((service) => service.outputs.some((output) => output.isActive)) &&
      !this.selectedOutputs().length
    ) {
      reasons.push('Choose at least one deliverable');
    }

    return reasons;
  });
  protected readonly canSubmit = computed(() => {
    if (this.isSubmitting() || this.isPreviewing() || this.form.invalid) {
      return false;
    }

    if (this.selectedServiceIds().size === 0) {
      return false;
    }

    if (
      this.selectedServices().some((service) => service.outputs.some((output) => output.isActive)) &&
      !this.selectedOutputs().length
    ) {
      return false;
    }

    const draft = this.aoiDraft();
    if (draft.mode === 'upload') {
      return Boolean(draft.file && draft.uploadedAttachmentId && this.uploadPreview());
    }

    return Boolean(draft.drawnGeoJson && this.drawPreview());
  });

  private uploadPreviewVersion = 0;
  private drawPreviewVersion = 0;

  ngOnInit() {
    void this.loadServices();
  }

  protected activeOutputCountForService(service: DueDiligenceServiceViewModel) {
    return service.outputs.filter((output) => output.isActive).length;
  }

  protected activeServiceOptions(service: DueDiligenceServiceViewModel) {
    return service.options.filter((option) => option.isActive);
  }

  protected activeOutputOptions(output: DueDiligenceServiceOutputViewModel) {
    return output.options.filter((option) => option.isActive);
  }

  protected async clearUploadDraft() {
    this.uploadPreviewVersion += 1;
    this.uploadDraft.set({ mode: 'upload', file: null });
    this.uploadPreview.set(null);
    this.uploadPreviewError.set('');
    this.isPreviewing.set(false);
  }

  protected formatArea(areaSquareMeters?: number | null) {
    return formatDueDiligenceArea(areaSquareMeters ?? undefined);
  }

  protected formatBytes(bytes: number) {
    return formatDueDiligenceBytes(bytes);
  }

  protected isOutputSelected(outputId: number) {
    return this.selectedOutputIds().has(outputId);
  }

  protected isServiceExpanded(serviceId: number) {
    return this.expandedServiceIds().has(serviceId);
  }

  protected isServiceSelected(serviceId: number) {
    return this.selectedServiceIds().has(serviceId);
  }

  protected async onDrawnGeometryChanged(drawnGeoJson: DueDiligenceGeoJson | null) {
    this.drawDraft.set({
      mode: 'draw',
      drawnGeoJson,
    });
    this.drawPreviewError.set('');

    if (!drawnGeoJson) {
      this.drawPreviewVersion += 1;
      this.drawPreview.set(null);
      this.isPreviewing.set(false);
      return;
    }

    const version = ++this.drawPreviewVersion;
    this.isPreviewing.set(true);

    try {
      const preview = await firstValueFrom(this.aoiPreviewService.preview({ drawnGeoJson }));
      if (version !== this.drawPreviewVersion) {
        return;
      }

      this.drawPreview.set(preview);
    } catch (error) {
      if (version !== this.drawPreviewVersion) {
        return;
      }

      this.drawPreview.set(null);
      this.drawPreviewError.set(
        this.toErrorMessage(
          error,
          'We could not preview that AOI. Try another shape or upload a boundary file.',
        ),
      );
    } finally {
      if (version === this.drawPreviewVersion) {
        this.isPreviewing.set(false);
      }
    }
  }

  protected async onUploadFilesSelected(files: File[]) {
    const file = files[0] ?? null;
    this.uploadDraft.set({
      mode: 'upload',
      file,
    });
    this.uploadPreview.set(null);
    this.uploadPreviewError.set('');

    if (!file) {
      return;
    }

    const version = ++this.uploadPreviewVersion;
    this.isPreviewing.set(true);

    try {
      const attachment = await firstValueFrom(this.fileService.uploadAttachment(file));
      if (version !== this.uploadPreviewVersion) {
        return;
      }

      this.uploadDraft.set({
        mode: 'upload',
        file,
        uploadedAttachmentId: attachment.id,
        uploadedAttachmentUniqueId: attachment.uniqueId,
        uploadedFileName: attachment.fileName,
      });

      const preview = await firstValueFrom(
        this.aoiPreviewService.preview({
          uploadedFileAttachmentId: attachment.id,
          uploadedAttachmentUniqueId: attachment.uniqueId,
          uploadedFileName: attachment.fileName,
        }),
      );
      if (version !== this.uploadPreviewVersion) {
        return;
      }

      this.uploadPreview.set(preview);
    } catch (error) {
      if (version !== this.uploadPreviewVersion) {
        return;
      }

      this.uploadDraft.set({
        mode: 'upload',
        file,
      });
      this.uploadPreview.set(null);
      this.uploadPreviewError.set(
        this.toErrorMessage(
          error,
          'We could not preview that AOI. Try a different file or sketch the boundary on the map.',
        ),
      );
    } finally {
      if (version === this.uploadPreviewVersion) {
        this.isPreviewing.set(false);
      }
    }
  }

  protected async queueAnalysis() {
    if (!this.canSubmit()) {
      this.form.markAllAsTouched();
      this.toastService.warning(
        'Request Incomplete',
        'Add a valid AOI, complete the project details, and choose at least one dataset before queuing the analysis.',
      );
      return;
    }

    this.errorMessage.set('');
    this.isSubmitting.set(true);

    try {
      const aoiFile = await this.resolveSubmissionAoiFile();
      const services = this.services()
        .filter((service) => this.selectedServiceIds().has(service.id))
        .map((service) => ({
          serviceId: service.id,
          options: this.buildOptionPayload(service.options, this.serviceOptionValues()),
          selectedOutputs: service.outputs
            .filter((output) => output.isActive && this.selectedOutputIds().has(output.id))
            .map((output) => ({
              code: output.code,
              options: this.buildOptionPayload(output.options, this.outputOptionValues()),
            })),
        }));

      const submission = {
        files: [
          {
            fileName: aoiFile.attachment.fileName,
            fileType:
              aoiFile.attachment.contentType || aoiFile.file.type || 'application/octet-stream',
            fileSize: aoiFile.file.size,
            fileUrl: aoiFile.attachment.azureUri,
          },
        ],
        projectName: this.form.controls.projectName.value,
        projectNumber: this.form.controls.projectNumber.value,
        companyName: this.form.controls.companyName.value,
        drawnBy: this.form.controls.drawnBy.value,
        logoUrl: '',
        mapScale: Number(this.form.controls.mapScale.value),
        includeReport: this.form.controls.includeReport.value,
        services,
      };

      const created = await firstValueFrom(
        this.dueDiligenceReportRequestsService.create(submission),
      );
      this.storeProcessingPreview(created.id, this.currentPreview());
      this.toastService.success(
        'Analysis Queued',
        `Request ${created.id} is now processing in the Due Diligence workspace.`,
      );
      await this.router.navigate(['/due-diligence/requests', created.id], {
        state: {
          dueDiligenceAoiPreview: {
            requestId: created.id,
            preview: this.currentPreview(),
          },
        },
      });
    } catch (error) {
      this.errorMessage.set(
        this.toErrorMessage(error, 'We could not queue the request. Please review the inputs and try again.'),
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }

  protected selectAoiMode(mode: 'upload' | 'draw') {
    this.activeAoiMode.set(mode);
  }

  protected selectedOutputCountForService(service: DueDiligenceServiceViewModel) {
    return service.outputs.filter((output) => this.selectedOutputIds().has(output.id)).length;
  }

  protected selectedOutputsForService(service: DueDiligenceServiceViewModel) {
    return service.outputs.filter(
      (output) => output.isActive && this.selectedOutputIds().has(output.id),
    );
  }

  protected setOutputOptionValue(option: DueDiligenceServiceOutputOptionViewModel, value: string) {
    this.outputOptionValues.update((current) => ({
      ...current,
      [option.id]: value,
    }));
  }

  protected setServiceOptionValue(option: DueDiligenceServiceOptionViewModel, value: string) {
    this.serviceOptionValues.update((current) => ({
      ...current,
      [option.id]: value,
    }));
  }

  protected toggleOutput(serviceId: number, outputId: number) {
    const nextOutputs = new Set(this.selectedOutputIds());
    const nextServices = new Set(this.selectedServiceIds());

    if (nextOutputs.has(outputId)) {
      nextOutputs.delete(outputId);
    } else {
      nextOutputs.add(outputId);
      nextServices.add(serviceId);
    }

    this.selectedOutputIds.set(nextOutputs);
    this.selectedServiceIds.set(nextServices);
  }

  protected toggleService(serviceId: number) {
    const service = this.services().find((candidate) => candidate.id === serviceId);
    if (!service) {
      return;
    }

    const nextServices = new Set(this.selectedServiceIds());
    const nextOutputs = new Set(this.selectedOutputIds());
    const isSelected = nextServices.has(serviceId);

    if (isSelected) {
      nextServices.delete(serviceId);
      for (const output of service.outputs) {
        nextOutputs.delete(output.id);
      }
    } else {
      nextServices.add(serviceId);
      for (const output of service.outputs) {
        if (output.isActive) {
          nextOutputs.add(output.id);
        }
      }
    }

    this.selectedServiceIds.set(nextServices);
    this.selectedOutputIds.set(nextOutputs);
  }

  protected toggleServiceExpanded(serviceId: number) {
    this.expandedServiceIds.update((current) => {
      const next = new Set(current);
      if (next.has(serviceId)) {
        next.delete(serviceId);
      } else {
        next.add(serviceId);
      }
      return next;
    });
  }

  private buildOptionPayload(
    options: Array<DueDiligenceServiceOptionViewModel | DueDiligenceServiceOutputOptionViewModel>,
    values: Record<number, string>,
  ) {
    const activeOptions = options.filter((option) => option.isActive);
    if (!activeOptions.length) {
      return null;
    }

    return Object.fromEntries(
      activeOptions.map((option) => [
        option.code,
        this.parseOptionValue(option.typeCode, values[option.id] ?? option.defaultValue),
      ]),
    );
  }

  private async loadServices() {
    this.isLoadingServices.set(true);
    this.errorMessage.set('');

    try {
      const services = await firstValueFrom(this.dueDiligenceServicesService.getAllServices());
      const activeServices = services.filter((service) => service.isActive);
      this.services.set(activeServices);
      this.selectedServiceIds.set(new Set());
      this.selectedOutputIds.set(new Set());
      this.expandedServiceIds.set(new Set(activeServices.slice(0, 1).map((service) => service.id)));
    } catch (error) {
      this.errorMessage.set(this.toErrorMessage(error));
    } finally {
      this.isLoadingServices.set(false);
    }
  }

  private parseOptionValue(typeCode: string, rawValue: string) {
    if (typeCode === 'Boolean') {
      return rawValue === 'true';
    }

    if (typeCode === 'Multi-Select Dropdown') {
      try {
        const parsed = JSON.parse(rawValue);
        return Array.isArray(parsed) ? parsed : [];
      } catch {
        return rawValue ? [rawValue] : [];
      }
    }

    if (/number|integer|decimal|float/i.test(typeCode)) {
      const numericValue = Number(rawValue);
      return Number.isFinite(numericValue) ? numericValue : rawValue;
    }

    return rawValue;
  }

  private async resolveSubmissionAoiFile() {
    const draft = this.aoiDraft();

    if (draft.mode === 'upload') {
      if (!draft.file || !draft.uploadedAttachmentId) {
        throw new Error('The uploaded AOI is not ready yet.');
      }

      return {
        attachment: {
          id: draft.uploadedAttachmentId,
          uniqueId: '',
          fileName: draft.uploadedFileName ?? draft.file.name,
          contentType: draft.file.type || 'application/octet-stream',
          azureUri: (
            await firstValueFrom(this.fileService.getAttachment(draft.uploadedAttachmentId))
          ).azureUri,
        } satisfies FileAttachmentViewModel,
        file: draft.file,
      };
    }

    const previewGeometry = this.drawPreview()?.geometry ?? draft.drawnGeoJson;
    if (!previewGeometry) {
      throw new Error('The drawn AOI is not ready yet.');
    }

    const content = JSON.stringify(previewGeometry, null, 2);
    const file = new File([content], 'drawn-aoi.geojson', {
      type: 'application/geo+json',
    });
    const attachment = await firstValueFrom(this.fileService.uploadAttachment(file));
    return { attachment, file };
  }

  private toErrorMessage(error: unknown, fallbackMessage = 'Something went wrong.') {
    if (error instanceof HttpErrorResponse) {
      const serverMessage = this.extractServerErrorMessage(error.error);
      if (serverMessage) {
        return serverMessage;
      }

      if (error.status === 0) {
        return 'Unable to reach the server.';
      }

      return fallbackMessage;
    }

    if (error instanceof Error) {
      return error.message;
    }

    return fallbackMessage;
  }

  private extractServerErrorMessage(errorBody: unknown) {
    if (typeof errorBody === 'string') {
      const compact = errorBody.trim().replace(/\s+/g, ' ');
      if (!compact) {
        return '';
      }

      if (
        compact.length > 160 ||
        /exception|traceback|stack trace|system\./i.test(compact) ||
        /\s+at\s+/i.test(compact)
      ) {
        return '';
      }

      return compact;
    }

    if (typeof errorBody === 'object' && errorBody && 'message' in errorBody) {
      const candidate = `${(errorBody as { message?: unknown }).message ?? ''}`.trim();
      if (!candidate) {
        return '';
      }

      if (/exception|traceback|stack trace/i.test(candidate) || candidate.length > 160) {
        return '';
      }

      return candidate;
    }

    return '';
  }

  private storeProcessingPreview(
    requestId: number,
    preview: DueDiligenceAoiPreviewResponse | null,
  ) {
    if (!preview) {
      return;
    }

    try {
      window.sessionStorage.setItem(
        `${DueDiligenceNewRequest.processingPreviewStoragePrefix}${requestId}`,
        JSON.stringify(preview),
      );
    } catch {
    }
  }
}
