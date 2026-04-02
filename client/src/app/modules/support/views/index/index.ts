import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ColDef } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { Table } from 'app/components/table/table';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import {
  SupportArticleActionsCellRenderer,
  SupportArticleActionsCellRendererParams,
} from '../../components/cell-renderers/support-article-actions-cell-renderer';
import { SupportArticleStatusCellRenderer } from '../../components/cell-renderers/support-article-status-cell-renderer';
import {
  SupportArticleTitleCellRenderer,
  SupportArticleTitleCellRendererParams,
} from '../../components/cell-renderers/support-article-title-cell-renderer';
import {
  SupportArticleEditorModal,
  SupportArticleEditorSubmitRequest,
} from '../../components/support-article-editor-modal/support-article-editor-modal';
import { SupportNavBar } from '../../components/support-nav-bar/support-nav-bar';
import {
  SupportArticleCreateRequest,
  SupportArticleDetailDto,
  SupportArticleListDto,
  SupportArticleStatus,
  SupportArticleUpdateRequest,
} from '../../models/support-article.model';
import { SupportArticleService } from '../../services/support-article-service';

@Component({
  selector: 'app-support-index',
  imports: [
    Button,
    Modal,
    PageComponent,
    RichTextEditor,
    SupportArticleEditorModal,
    SupportNavBar,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-support-nav-bar />
    <app-page>
      <div class="h-full space-y-2 p-2">
        <div class="mb-4 flex flex-row items-end justify-between">
          <div>
            <h2 class="font-bold text-base-content">Support Articles</h2>
            <h5 class="text-lg text-base-content/70">
              Find answers to common questions and troubleshooting guides
            </h5>
          </div>

          <div class="flex justify-end gap-4">
            @if (isAdmin()) {
              <div class="flex items-center justify-end gap-2">
                <span class="text-sm text-base-content/70">Show archived</span>
                <input
                  type="checkbox"
                  class="toggle toggle-sm"
                  [checked]="showArchived()"
                  (change)="toggleShowArchived($event)" />
              </div>
            }
            @if (isAdmin()) {
              <app-button
                text="Create Article"
                color="Primary"
                icon="add"
                (click)="openCreateArticleModal()" />
            }
          </div>
        </div>

        <app-table
          style="height: 85%; width: 100%;"
          [columnDefs]="columnDefs()"
          [rowData]="visibleArticles()"
          [gridOptions]="gridOptions"
          [fullScreen]="true" />
      </div>

      <app-modal
        [visible]="showCardModal()"
        [title]="selectedArticle()?.title || ''"
        width="ExtraLarge"
        height="Large"
        (closed)="closeCardModal()">
        @if (selectedArticle() && articleContent()) {
          <div class="flex h-full flex-col space-y-4">
            <div class="space-y-2">
              <p class="text-base-content/80">
                {{ selectedArticle()!.summary }}
              </p>
              @if (selectedArticle()!.modifiedAt) {
                <p class="text-sm text-base-content/60">
                  Last updated: {{ formatDateTime(selectedArticle()!.modifiedAt!) }}
                </p>
              }
            </div>

            <div class="min-h-0 flex-1">
              <app-rich-text-editor
                [value]="articleContent()"
                [readOnly]="true"
                [showToolbarInReadonly]="false"
                [showFooter]="false"
                classes="h-full border-0 p-0" />
            </div>

            <div class="flex justify-end gap-2 border-t border-base-200 pt-4">
              <app-button text="Close" color="Primary" (click)="closeCardModal()" />
            </div>
          </div>
        }
      </app-modal>

      <app-support-article-editor-modal
        [visible]="showEditorModal()"
        [mode]="editorMode()"
        [article]="editingArticle()"
        [loading]="saving()"
        [errorMessage]="editorError()"
        (closed)="closeEditorModal()"
        (submitted)="saveArticle($event)" />

      <app-modal [visible]="showDeleteModal()" (closed)="closeDeleteModal()">
        <div class="space-y-6">
          <div>
            <h2 class="text-xl font-bold">Delete Article</h2>
            <p class="mt-1 text-base-content/70">
              Are you sure you want to delete "{{ articleToDelete()?.title }}"? This action cannot
              be undone.
            </p>
          </div>
          <div class="flex justify-end gap-2">
            <app-button text="Cancel" color="Ghost" (click)="closeDeleteModal()" />
            <app-button
              text="Delete Article"
              color="Error"
              [loading]="deleting()"
              (click)="deleteArticle()" />
          </div>
        </div>
      </app-modal>
    </app-page>
  `,
})
export class SupportIndex implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly supportArticleService = inject(SupportArticleService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly articles = signal<SupportArticleListDto[]>([]);
  readonly loading = signal(true);
  readonly isAdmin = signal(false);
  readonly showArchived = signal(false);
  readonly showCardModal = signal(false);
  readonly selectedArticle = signal<SupportArticleListDto | null>(null);
  readonly selectedArticleContent = signal<SupportArticleDetailDto | null>(null);
  readonly loadingArticleContent = signal(false);
  readonly showEditorModal = signal(false);
  readonly editingArticle = signal<SupportArticleDetailDto | null>(null);
  readonly saving = signal(false);
  readonly editorError = signal<string | null>(null);
  readonly showDeleteModal = signal(false);
  readonly articleToDelete = signal<SupportArticleListDto | null>(null);
  readonly deleting = signal(false);
  readonly articleSlugFromRoute = signal<string | null>(null);
  readonly editorMode = computed(() => (this.editingArticle() ? 'edit' : 'create'));
  readonly articleContent = computed(() => {
    const article = this.selectedArticleContent();
    if (!article?.contentJson) return null;
    try {
      return JSON.parse(article.contentJson);
    } catch {
      return null;
    }
  });
  readonly visibleArticles = computed(() => {
    if (this.isAdmin() && this.showArchived()) {
      return this.articles();
    }

    return this.articles().filter((article) => article.status !== SupportArticleStatus.Archived);
  });

  readonly gridOptions = {
    pagination: true,
    paginationPageSize: 25,
    defaultColDef: {
      sortable: true,
      filter: true,
      resizable: true,
    },
  };

  readonly columnDefs = computed<ColDef<SupportArticleListDto>[]>(() => {
    const columns: ColDef<SupportArticleListDto>[] = [
      {
        headerName: 'Title',
        field: 'title',
        flex: 2,
        cellRenderer: SupportArticleTitleCellRenderer,
        cellRendererParams: {
          onSelect: (articleId: number) => this.openArticleCard(articleId),
        } as SupportArticleTitleCellRendererParams,
        sortable: true,
        filter: 'agTextColumnFilter',
      },
      {
        headerName: 'Status',
        field: 'status',
        width: 120,
        cellRenderer: SupportArticleStatusCellRenderer,
        sortable: true,
      },
      {
        headerName: 'Created',
        field: 'createdAt',
        width: 190,
        valueFormatter: (params) => this.formatDateTime(params.value as number),
        sortable: true,
      },
      {
        headerName: 'Updated',
        field: 'modifiedAt',
        width: 190,
        valueFormatter: (params) =>
          params.value ? this.formatDateTime(params.value as number) : 'N/A',
        sortable: true,
      },
    ];

    if (this.isAdmin()) {
      columns.push({
        headerName: 'Actions',
        width: 220,
        resizable: false,
        sortable: false,
        filter: false,
        cellRenderer: SupportArticleActionsCellRenderer,
        cellRendererParams: {
          onEdit: (id: number) => this.openEditArticleModal(id),
          onArchive: (id: number) => this.archiveArticle(id),
          onRestore: (id: number) => this.restoreArticle(id),
          onDelete: (id: number) => {
            const article = this.articles().find((x) => x.id === id);
            if (article) {
              this.confirmDeleteArticle(article);
            }
          },
        } as SupportArticleActionsCellRendererParams,
      });
    }

    return columns;
  });

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const slug = params.get('slug');
      this.articleSlugFromRoute.set(slug);
      if (slug) {
        this.openArticleBySlug(slug);
      }
    });

    this.currentUserService.getUser().subscribe((user) => {
      const userIsAdmin = user.claims.includes('SUPPORT_ADMIN');
      this.isAdmin.set(userIsAdmin);
      this.loadArticles();
    });
  }

  openArticleCard(articleId: number): void {
    const article = this.articles().find((x) => x.id === articleId);
    if (article) {
      this.selectedArticle.set(article);
      this.showCardModal.set(true);
      this.loadArticleContent(articleId);
    }
  }

  closeCardModal(): void {
    if (this.articleSlugFromRoute()) {
      this.router.navigate(['/support']);
    }
    this.showCardModal.set(false);
    this.selectedArticle.set(null);
    this.selectedArticleContent.set(null);
  }

  toggleShowArchived(event: Event): void {
    if (!this.isAdmin()) {
      return;
    }

    const input = event.target as HTMLInputElement | null;
    this.showArchived.set(Boolean(input?.checked));
  }

  openCreateArticleModal(): void {
    if (!this.isAdmin()) {
      return;
    }

    this.editorError.set(null);
    this.editingArticle.set(null);
    this.showEditorModal.set(true);
  }

  openEditArticleModal(id: number): void {
    if (!this.isAdmin()) {
      return;
    }

    this.editorError.set(null);
    this.supportArticleService.getById(id).subscribe({
      next: (article) => {
        this.editingArticle.set(article);
        this.showEditorModal.set(true);
      },
      error: (error) => {
        console.error('Failed to load article:', error);
        this.editorError.set(this.getErrorMessage(error, 'Failed to load article.'));
      },
    });
  }

  closeEditorModal(): void {
    this.showEditorModal.set(false);
    this.editingArticle.set(null);
    this.editorError.set(null);
  }

  saveArticle(request: SupportArticleEditorSubmitRequest): void {
    if (!this.isAdmin()) {
      return;
    }

    this.saving.set(true);
    this.editorError.set(null);

    if (this.editingArticle()) {
      const updateRequest: SupportArticleUpdateRequest = {
        title: request.title,
        summary: request.summary,
        contentJson: request.contentJson,
        status: request.status,
      };
      this.supportArticleService.update(this.editingArticle()!.id, updateRequest).subscribe({
        next: () => {
          this.saving.set(false);
          this.closeEditorModal();
          this.loadArticles();
        },
        error: (error) => {
          console.error('Failed to update article:', error);
          this.editorError.set(this.getErrorMessage(error, 'Failed to update article.'));
          this.saving.set(false);
        },
      });
      return;
    }

    const createRequest: SupportArticleCreateRequest = {
      title: request.title,
      summary: request.summary,
      contentJson: request.contentJson,
    };
    this.supportArticleService.create(createRequest).subscribe({
      next: () => {
        this.saving.set(false);
        this.closeEditorModal();
        this.loadArticles();
      },
      error: (error) => {
        console.error('Failed to create article:', error);
        this.editorError.set(this.getErrorMessage(error, 'Failed to create article.'));
        this.saving.set(false);
      },
    });
  }

  confirmDeleteArticle(article: SupportArticleListDto): void {
    if (!this.isAdmin()) {
      return;
    }

    this.articleToDelete.set(article);
    this.showDeleteModal.set(true);
  }

  closeDeleteModal(): void {
    this.showDeleteModal.set(false);
    this.articleToDelete.set(null);
  }

  deleteArticle(): void {
    if (!this.isAdmin()) {
      return;
    }

    const article = this.articleToDelete();
    if (!article) {
      return;
    }

    this.deleting.set(true);
    this.supportArticleService.delete(article.id).subscribe({
      next: () => {
        this.deleting.set(false);
        this.closeDeleteModal();
        this.loadArticles();
      },
      error: (error) => {
        console.error('Failed to delete article:', error);
        this.deleting.set(false);
      },
    });
  }

  formatDateTime(timestamp: number): string {
    return new Date(timestamp).toLocaleString();
  }

  private loadArticles(): void {
    this.loading.set(true);
    const request = this.isAdmin()
      ? this.supportArticleService.getAll()
      : this.supportArticleService.getPublished();

    request.subscribe({
      next: (articles) => {
        this.articles.set(articles);
        this.loading.set(false);
      },
      error: (error) => {
        console.error('Failed to load articles:', error);
        this.loading.set(false);
      },
    });
  }

  private loadArticleContent(articleId: number): void {
    this.loadingArticleContent.set(true);
    this.supportArticleService.getById(articleId).subscribe({
      next: (article) => {
        this.selectedArticleContent.set(article);
        this.loadingArticleContent.set(false);
      },
      error: (error) => {
        console.error('Failed to load article content:', error);
        this.loadingArticleContent.set(false);
      },
    });
  }

  private openArticleBySlug(slug: string): void {
    this.supportArticleService.getBySlug(slug).subscribe({
      next: (article) => {
        this.selectedArticle.set({
          id: article.id,
          title: article.title,
          slug: article.slug,
          summary: article.summary,
          status: article.status,
          createdAt: article.createdAt,
          modifiedAt: article.modifiedAt,
        });
        this.selectedArticleContent.set(article);
        this.showCardModal.set(true);
      },
      error: (error) => {
        console.error('Failed to load article by slug:', error);
      },
    });
  }

  private archiveArticle(id: number): void {
    if (!this.isAdmin()) {
      return;
    }

    this.supportArticleService.getById(id).subscribe({
      next: (article) => {
        if (article.status === SupportArticleStatus.Archived) {
          return;
        }

        const request: SupportArticleUpdateRequest = {
          title: article.title,
          summary: article.summary,
          contentJson: article.contentJson,
          status: SupportArticleStatus.Archived,
        };

        this.supportArticleService.update(id, request).subscribe({
          next: () => this.loadArticles(),
          error: (error) => {
            console.error('Failed to archive article:', error);
          },
        });
      },
      error: (error) => {
        console.error('Failed to load article for archive:', error);
      },
    });
  }

  private restoreArticle(id: number): void {
    if (!this.isAdmin()) {
      return;
    }

    this.supportArticleService.getById(id).subscribe({
      next: (article) => {
        if (article.status !== SupportArticleStatus.Archived) {
          return;
        }

        const request: SupportArticleUpdateRequest = {
          title: article.title,
          summary: article.summary,
          contentJson: article.contentJson,
          status: SupportArticleStatus.Published,
        };

        this.supportArticleService.update(id, request).subscribe({
          next: () => this.loadArticles(),
          error: (error) => {
            console.error('Failed to restore article:', error);
          },
        });
      },
      error: (error) => {
        console.error('Failed to load article for restore:', error);
      },
    });
  }

  private getErrorMessage(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim().length > 0) {
        return error.error;
      }
      if (error.error && typeof error.error === 'object') {
        const payload = error.error as {
          description?: string;
          detail?: string;
          title?: string;
          message?: string;
        };
        return (
          payload.description ??
          payload.detail ??
          payload.title ??
          payload.message ??
          error.message ??
          fallback
        );
      }
      return error.message || fallback;
    }
    if (typeof error === 'object' && error !== null) {
      const payload = error as {
        description?: string;
        detail?: string;
        title?: string;
        message?: string;
      };
      return payload.description ?? payload.detail ?? payload.title ?? payload.message ?? fallback;
    }

    return fallback;
  }
}
