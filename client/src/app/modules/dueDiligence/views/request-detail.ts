import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceViewerMap } from 'app/modules/dueDiligence/components/due-diligence-viewer-map';
import { DueDiligenceViewerService } from 'app/modules/dueDiligence/services/due-diligence-viewer.service';
import {
  deriveDueDiligenceAnalysisSections,
  formatDueDiligenceDate,
  getDueDiligenceStatusTone,
  resolveDueDiligenceApiUrl,
} from 'app/modules/dueDiligence/utils/due-diligence-utils';
import { DueDiligenceAoiPreviewResponse } from 'app/modules/dueDiligence/viewmodels/due-diligence-aoi-preview';
import { DueDiligenceChatTurn } from 'app/modules/dueDiligence/viewmodels/due-diligence-chat';
import { DueDiligenceMapStyleViewModel, DueDiligenceViewerResponse } from 'app/modules/dueDiligence/viewmodels/due-diligence-viewer';
import { firstValueFrom } from 'rxjs';

type DueDiligenceChatMessage = DueDiligenceChatTurn & {
  usedSections?: string[];
};

type DueDiligenceProcessingPreviewState = {
  requestId: number;
  preview: DueDiligenceAoiPreviewResponse;
};

@Component({
  selector: 'app-due-diligence-request-detail',
  imports: [Button, DueDiligenceViewerMap, Icon, RouterLink],
  templateUrl: './request-detail.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceRequestDetail {
  private static readonly processingPreviewStoragePrefix = 'due-diligence:processing-preview:';

  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly dueDiligenceViewerService = inject(DueDiligenceViewerService);

  protected readonly activeBasemapId = signal('hybrid');
  protected readonly chatDraft = signal('');
  protected readonly chatMessages = signal<DueDiligenceChatMessage[]>([]);
  protected readonly errorMessage = signal('');
  protected readonly fallbackPreview = signal<DueDiligenceAoiPreviewResponse | null>(null);
  protected readonly isChatLoading = signal(false);
  protected readonly isLoading = signal(false);
  protected readonly layerVisibilityOverrides = signal<Record<string, boolean>>({});
  protected readonly requestId = signal<number | null>(null);
  protected readonly viewer = signal<DueDiligenceViewerResponse | null>(null);

  protected readonly analysisSections = computed(() =>
    deriveDueDiligenceAnalysisSections(this.viewer()?.analysisResults ?? null),
  );
  protected readonly chatEnabled = computed(() => Boolean(this.viewer()?.chatEnabled));
  protected readonly hasMapContext = computed(
    () => Boolean(this.viewer()?.layerCatalog.length) || Boolean(this.fallbackPreview()),
  );
  protected readonly layerGroups = computed(() => {
    const groups = new Map<string, DueDiligenceViewerResponse['layerCatalog']>();

    for (const layer of this.viewer()?.layerCatalog ?? []) {
      const key = layer.group || 'Results';
      const existing = groups.get(key) ?? [];
      existing.push(layer);
      groups.set(key, existing);
    }

    return Array.from(groups.entries()).map(([name, layers]) => ({
      name,
      layers: [...layers].sort((left, right) => left.zIndex - right.zIndex),
    }));
  });
  protected readonly processingMessage = computed(() => {
    const status = this.viewer()?.requestStatus ?? 'PENDING';
    return this.isTerminalStatus(status)
      ? 'This request completed, but no map layers are ready yet.'
      : 'Processing is still underway.';
  });
  protected readonly resolveViewerUrl = resolveDueDiligenceApiUrl;
  protected readonly visibleLayerIds = computed(() => {
    const viewer = this.viewer();
    const overrides = this.layerVisibilityOverrides();
    return new Set(
      (viewer?.layerCatalog ?? [])
        .filter((layer) => overrides[layer.id] ?? layer.visibleByDefault)
        .map((layer) => layer.id),
    );
  });

  private pollingHandle: ReturnType<typeof setTimeout> | null = null;

  ngOnInit() {
    this.activatedRoute.paramMap.subscribe((paramMap) => {
      const rawId = paramMap.get('id');
      const requestId = rawId ? Number(rawId) : Number.NaN;

      if (!Number.isFinite(requestId) || requestId <= 0) {
        this.errorMessage.set('The request id in the URL is invalid.');
        this.viewer.set(null);
        this.fallbackPreview.set(null);
        return;
      }

      this.requestId.set(requestId);
      this.chatMessages.set([]);
      this.errorMessage.set('');
      this.layerVisibilityOverrides.set({});
      this.viewer.set(null);
      this.fallbackPreview.set(this.loadProcessingPreview(requestId));
      void this.loadViewer(true);
    });
  }

  ngOnDestroy() {
    this.clearPolling();
  }

  protected canSendChat() {
    return this.chatEnabled() && !this.isChatLoading() && this.chatDraft().trim().length > 0;
  }

  protected formatDate(value?: number | null) {
    return formatDueDiligenceDate(value);
  }

  protected isLayerVisible(layerId: string) {
    return this.visibleLayerIds().has(layerId);
  }

  protected legendBackground(style: DueDiligenceMapStyleViewModel) {
    const strokeColor = style.strokeColor ?? '#1c2b39';
    const fillColor = style.fillColor ?? strokeColor;

    if (style.patternName) {
      return `repeating-linear-gradient(135deg, ${strokeColor} 0 3px, transparent 3px 6px), ${fillColor}33`;
    }

    if ((style.fillOpacity ?? 0) > 0 && style.fillColor) {
      return fillColor;
    }

    return strokeColor;
  }

  protected legendBorderColor(style: DueDiligenceMapStyleViewModel) {
    return style.strokeColor ?? style.fillColor ?? '#1c2b39';
  }

  protected legendHeight(style: DueDiligenceMapStyleViewModel) {
    return (style.fillOpacity ?? 0) > 0 || style.patternName ? 12 : 4;
  }

  protected async refresh() {
    await this.loadViewer(true);
  }

  protected updateChatDraft(event: Event) {
    this.chatDraft.set((event.target as HTMLTextAreaElement).value);
  }

  protected async sendChat() {
    const requestId = this.requestId();
    const latestUserMessage = this.chatDraft().trim();
    if (!requestId || !latestUserMessage || !this.chatEnabled()) {
      return;
    }

    const recentConversation = this.chatMessages().map((message) => ({
      role: message.role,
      message: message.message,
    }));

    this.chatDraft.set('');
    this.isChatLoading.set(true);
    this.chatMessages.update((current) => [
      ...current,
      {
        role: 'user',
        message: latestUserMessage,
      },
    ]);

    try {
      const response = await firstValueFrom(
        this.dueDiligenceViewerService.chat(requestId, {
          latestUserMessage,
          recentConversation,
        }),
      );

      this.chatMessages.update((current) => [
        ...current,
        {
          role: 'assistant',
          message: response.answer,
          usedSections: response.usedSections,
        },
      ]);
    } catch (error) {
      this.chatMessages.update((current) => [
        ...current,
        {
          role: 'assistant',
          message: this.toErrorMessage(error),
        },
      ]);
    } finally {
      this.isChatLoading.set(false);
    }
  }

  protected statusTone(status: string) {
    return getDueDiligenceStatusTone(status);
  }

  protected toggleLayer(layerId: string) {
    this.layerVisibilityOverrides.update((current) => ({
      ...current,
      [layerId]: !this.isLayerVisible(layerId),
    }));
  }

  protected isTerminalStatus(status: string) {
    const normalizedStatus = status.toUpperCase();
    return ['COMPLETED', 'COMPLETE', 'FAILED', 'ERROR', 'CANCELLED'].includes(normalizedStatus);
  }

  private clearPolling() {
    if (this.pollingHandle) {
      clearTimeout(this.pollingHandle);
      this.pollingHandle = null;
    }
  }

  private async loadViewer(showLoading: boolean) {
    const requestId = this.requestId();
    if (!requestId) {
      return;
    }

    this.clearPolling();
    this.errorMessage.set('');
    if (showLoading) {
      this.isLoading.set(true);
    }

    try {
      const viewer = await firstValueFrom(this.dueDiligenceViewerService.getViewer(requestId));
      this.viewer.set(viewer);

      if (viewer.layerCatalog.some((layer) => layer.id === 'aoi' || layer.group === 'AOI')) {
        this.clearStoredProcessingPreview(requestId);
        this.fallbackPreview.set(null);
      }

      if (!this.isTerminalStatus(viewer.requestStatus)) {
        this.pollingHandle = setTimeout(() => {
          void this.loadViewer(false);
        }, 5000);
      }
    } catch (error) {
      this.errorMessage.set(this.toErrorMessage(error));
    } finally {
      this.isLoading.set(false);
    }
  }

  private loadProcessingPreview(requestId: number) {
    const navigationPreview = this.readNavigationPreview(requestId);
    if (navigationPreview) {
      return navigationPreview;
    }

    try {
      const raw = window.sessionStorage.getItem(
        `${DueDiligenceRequestDetail.processingPreviewStoragePrefix}${requestId}`,
      );
      if (!raw) {
        return null;
      }

      return this.asPreviewResponse(JSON.parse(raw));
    } catch {
      return null;
    }
  }

  private readNavigationPreview(requestId: number) {
    const state = window.history.state?.dueDiligenceAoiPreview;
    if (!state || typeof state !== 'object') {
      return null;
    }

    const parsedState = state as Partial<DueDiligenceProcessingPreviewState>;
    if (parsedState.requestId !== requestId) {
      return null;
    }

    return this.asPreviewResponse(parsedState.preview);
  }

  private asPreviewResponse(value: unknown): DueDiligenceAoiPreviewResponse | null {
    if (!value || typeof value !== 'object') {
      return null;
    }

    const preview = value as Partial<DueDiligenceAoiPreviewResponse>;
    if (!preview.geometry || !preview.bounds || !preview.metadata) {
      return null;
    }

    return preview as DueDiligenceAoiPreviewResponse;
  }

  private clearStoredProcessingPreview(requestId: number) {
    try {
      window.sessionStorage.removeItem(
        `${DueDiligenceRequestDetail.processingPreviewStoragePrefix}${requestId}`,
      );
    } catch {
    }
  }

  private toErrorMessage(error: unknown) {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) {
        return 'Unable to reach the server.';
      }

      const serverMessage = this.extractServerErrorMessage(error.error);
      if (serverMessage) {
        return serverMessage;
      }

      return 'The analysis chat is temporarily unavailable.';
    }

    if (error instanceof Error) {
      return error.message;
    }

    return 'The analysis chat is temporarily unavailable.';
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
}
