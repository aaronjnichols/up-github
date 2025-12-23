import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { PdfViewer } from 'app/components/pdf-viewer/pdf-viewer';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import {
  DocumentSearchResponse,
  DocumentSearchResult,
} from 'app/modules/documentProcessor/viewmodels/document-search.viewmodel';

@Component({
  selector: 'app-document-search',
  imports: [Button, FormsModule, InputText, Modal, PdfViewer, Icon],
  template: `
    <div class="flex flex-col gap-4">
      <div class="flex gap-2">
        <app-input-text
          class="flex-1"
          placeholder="Search documents..."
          [(ngModel)]="query"
          (keyup.enter)="search()" />
        <app-button
          text="Search"
          [loading]="isLoading()"
          [disabled]="isLoading() || !query()"
          (click)="search()" />
      </div>

      @if (searchHint() && !searchHintDismissed()) {
        <div class="alert alert-soft alert-info">
          <div class="aspect-square rounded bg-info-200 p-2">
            <app-icon iconCode="info" />
          </div>
          <div>
            <p class="text-sm">{{ searchHint() }}</p>
          </div>
          <app-button
            title="Hide Hint"
            icon="close"
            text=""
            color="Ghost"
            size="Small"
            shape="Circle"
            (click)="searchHintDismissed.set(true)" />
        </div>
      }

      @if (searchResult(); as result) {
        <div class="flex flex-col gap-6">
          <div class="card border border-primary/10 bg-primary/5 shadow-sm">
            <div class="card-body p-6">
              <h3 class="mb-2 card-title text-lg text-primary">Answer</h3>
              <p class="text-base leading-relaxed whitespace-pre-wrap">{{ result.answer }}</p>
              <div class="mt-4 flex items-center gap-2 text-xs text-base-content/50 italic">
                <span class="material-symbols-outlined text-sm">info</span>
                AI-generated content may be inaccurate. Please verify with the provided citations.
              </div>
            </div>
          </div>

          <div class="flex flex-col gap-4">
            <h3 class="px-1 text-lg font-bold">Citations</h3>
            <div class="grid grid-cols-1 gap-4">
              @for (chunk of groupedChunks(); track chunk.id) {
                <div class="card bg-base-200 shadow-sm">
                  <div class="card-body p-4">
                    <div class="mb-2 flex items-start justify-between">
                      <h4 class="font-bold text-primary">
                        <button
                          (click)="
                            viewDocument(
                              chunk.fileUrl,
                              chunk.pageNumber || 1,
                              chunk.fileName,
                              chunk.contents
                            )
                          "
                          class="cursor-pointer text-left hover:underline"
                          title="View Citation">
                          {{ chunk.fileName }}
                        </button>
                      </h4>
                      <app-button
                        text="View"
                        icon="visibility"
                        classes="btn-ghost btn-xs"
                        (click)="
                          viewDocument(
                            chunk.fileUrl,
                            chunk.pageNumber || 1,
                            chunk.fileName,
                            chunk.contents
                          )
                        " />
                    </div>

                    @if (chunk.headings) {
                      <div class="mb-2 text-xs text-base-content/70">
                        {{ chunk.headings }}
                      </div>
                    }

                    <p
                      [class.line-clamp-5]="!expandedChunkIds().has(chunk.id)"
                      class="text-sm whitespace-pre-wrap">
                      {{ chunk.content }}
                    </p>

                    <div class="mt-2 flex items-center justify-between">
                      <button
                        (click)="toggleChunkExpansion(chunk.id)"
                        class="text-xs text-primary hover:underline">
                        {{ expandedChunkIds().has(chunk.id) ? 'Show less' : 'Show more' }}
                      </button>
                      @if (chunk.pageNumber) {
                        <span class="text-xs text-base-content/50"
                          >Page {{ chunk.pageNumber }}</span
                        >
                      }
                    </div>
                  </div>
                </div>
              } @empty {
                <div
                  class="rounded-lg border border-warning/20 bg-warning/5 p-4 text-center text-warning">
                  No citations were found for this answer.
                </div>
              }
            </div>
          </div>
        </div>
      } @else if (hasSearched() && !isLoading()) {
        <div class="py-8 text-center text-base-content/50">
          No results found for "{{ query() }}"
        </div>
      }
    </div>

    <app-modal
      [visible]="isViewerVisible()"
      (visibleChange)="isViewerVisible.set($event)"
      [title]="selectedDocument()?.name || 'Document Viewer'"
      width="ExtraLarge"
      height="Full">
      @if (selectedDocument(); as doc) {
        <app-pdf-viewer [url]="doc.url" [pageNumber]="doc.page" [highlightTexts]="doc.contents" />
      }
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentSearch {
  private readonly documentProcessorService = inject(DocumentProcessorService);

  /** The document group code to filter by. If not provided, searches all groups. */
  readonly documentGroupCode = input<string | undefined>();
  /** Optional search hint to display to the user */
  readonly searchHint = input<string | null | undefined>();

  protected readonly query = signal('');
  protected readonly searchResult = signal<DocumentSearchResult | null>(null);
  protected readonly isLoading = signal(false);
  protected readonly hasSearched = signal(false);
  protected readonly expandedChunkIds = signal<Set<number>>(new Set());
  protected readonly searchHintDismissed = signal(false);

  protected readonly groupedChunks = computed(() => {
    const result = this.searchResult();
    if (!result) return [];

    const grouped: (DocumentSearchResponse & { contents: string[] })[] = [];
    let currentGroup: (DocumentSearchResponse & { contents: string[] }) | null = null;

    for (const chunk of result.chunks) {
      const cleanContent = chunk.content.replace(/\s+/g, ' ').trim();

      if (
        currentGroup &&
        currentGroup.headings === chunk.headings &&
        currentGroup.chunkId + 1 === chunk.chunkId &&
        currentGroup.documentId === chunk.documentId
      ) {
        currentGroup.content += '\n\n' + chunk.content;
        currentGroup.contents.push(cleanContent);
        currentGroup.chunkId = chunk.chunkId;
      } else {
        currentGroup = { ...chunk, contents: [cleanContent] };
        grouped.push(currentGroup);
      }
    }

    return grouped;
  });

  protected readonly selectedDocument = signal<{
    url: string;
    page: number;
    name: string;
    contents?: string[];
  } | null>(null);
  protected readonly isViewerVisible = signal(false);

  protected search() {
    const q = this.query().trim();
    if (!q) return;

    this.isLoading.set(true);
    this.hasSearched.set(true);
    this.searchResult.set(null);

    this.documentProcessorService
      .searchDocuments({
        query: q,
        documentGroupCode: this.documentGroupCode(),
        topK: 5,
      })
      .subscribe({
        next: (result) => {
          this.searchResult.set(result);
          this.isLoading.set(false);
        },
        error: (err) => {
          console.error('Search failed', err);
          this.isLoading.set(false);
        },
      });
  }

  protected viewDocument(url: string, page: number, name: string, contents?: string[]) {
    this.selectedDocument.set({ url, page, name, contents });
    this.isViewerVisible.set(true);
  }

  protected toggleChunkExpansion(chunkId: number) {
    const expanded = this.expandedChunkIds();
    const newExpanded = new Set(expanded);
    if (newExpanded.has(chunkId)) {
      newExpanded.delete(chunkId);
    } else {
      newExpanded.add(chunkId);
    }
    this.expandedChunkIds.set(newExpanded);
  }
}
