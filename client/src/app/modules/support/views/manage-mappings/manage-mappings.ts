import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ColDef } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { Table } from 'app/components/table/table';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { forkJoin } from 'rxjs';
import { ArticleSelector } from '../../components/article-selector/article-selector';
import { SupportErrorCodeCellRenderer } from '../../components/cell-renderers/support-error-code-cell-renderer';
import {
  SupportLinkedArticleCellRenderer,
  SupportLinkedArticleCellRendererParams,
} from '../../components/cell-renderers/support-linked-article-cell-renderer';
import {
  SupportMappingActionsCellRenderer,
  SupportMappingActionsCellRendererParams,
} from '../../components/cell-renderers/support-mapping-actions-cell-renderer';
import { SupportNavBar } from '../../components/support-nav-bar/support-nav-bar';
import {
  ErrorCodeMappingCreateRequest,
  ErrorCodeMappingDto,
  ErrorCodeMappingUpdateRequest,
} from '../../models/error-code-mapping.model';
import { SupportArticleDetailDto, SupportArticleListDto } from '../../models/support-article.model';
import { ErrorCodeLookupService } from '../../services/error-code-lookup-service';
import { SupportArticleService } from '../../services/support-article-service';

type MappingForm = {
  errorCode: FormControl<string>;
  articleId: FormControl<number>;
  description: FormControl<string>;
};

@Component({
  selector: 'app-manage-mappings',
  imports: [
    ArticleSelector,
    Button,
    Icon,
    InputText,
    Modal,
    PageComponent,
    ReactiveFormsModule,
    RichTextEditor,
    SupportNavBar,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-support-nav-bar />
    <app-page>
      <div class="mb-4 h-full space-y-2 p-2">
        <!-- Header -->
        <div class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h1 class="text-3xl font-bold text-base-content">Error Code Mappings</h1>
            <p class="mt-1 text-base-content/70">
              Map error codes to help articles for contextual assistance
            </p>
          </div>
          @if (isAdmin()) {
            <app-button
              text="Create Mapping"
              color="Primary"
              icon="add"
              (click)="openMappingModal()" />
          }
        </div>

        <!-- Info Card -->
        <div class="mb-4 flex items-start gap-4">
          <app-icon iconCode="info" classes="text-info text-xl mt-1" />
          <div>
            <h3 class="font-medium text-base-content">How Error Code Mappings Work</h3>
            <p class="mt-1 text-sm text-base-content/70">
              When users encounter errors, the system can automatically suggest relevant help
              articles based on these mappings. For example, mapping error code "401" to a login
              troubleshooting article.
            </p>
          </div>
        </div>

        @if (isAdmin()) {
          <div class="flex items-center justify-end gap-2">
            <span class="text-sm text-base-content/70">Show inactive</span>
            <input
              type="checkbox"
              class="toggle toggle-sm"
              [checked]="showInactive()"
              (change)="toggleShowInactive($event)" />
          </div>
        }

        <!-- Mappings Table -->
        @if (loading()) {
          <div class="py-12 text-center">
            <span class="loading loading-lg loading-spinner"></span>
            <p class="mt-4 text-base-content/70">Loading mappings...</p>
          </div>
        } @else {
          <app-table
            style="height: 80%; width: 100%;"
            [columnDefs]="columnDefs()"
            [rowData]="visibleMappings()"
            [fullScreen]="true" />
        }
        <app-modal
          [visible]="showLinkedArticleModal()"
          [title]="linkedArticle() ? linkedArticle()!.title : 'Article'"
          width="ExtraLarge"
          height="Large"
          (closed)="closeLinkedArticleModal()">
          @if (loadingLinkedArticle()) {
            <div class="py-12 text-center">
              <span class="loading loading-lg loading-spinner"></span>
              <p class="mt-4 text-base-content/70">Loading article...</p>
            </div>
          } @else if (linkedArticleError()) {
            <div class="space-y-4">
              <p class="text-sm text-error">{{ linkedArticleError() }}</p>
              <div class="flex justify-end">
                <app-button text="Close" color="Primary" (click)="closeLinkedArticleModal()" />
              </div>
            </div>
          } @else if (linkedArticle() && linkedArticleContent()) {
            <div class="flex h-full flex-col space-y-4">
              <div class="space-y-2">
                <p class="text-base-content/80">{{ linkedArticle()!.summary }}</p>
                @if (linkedArticle()!.modifiedAt) {
                  <p class="text-sm text-base-content/60">
                    Last updated: {{ formatDateTime(linkedArticle()!.modifiedAt!) }}
                  </p>
                }
              </div>
              <div class="min-h-0 flex-1">
                <app-rich-text-editor
                  [value]="linkedArticleContent()"
                  [readOnly]="true"
                  [showToolbarInReadonly]="false"
                  [showFooter]="false"
                  classes="h-full border-0 p-0" />
              </div>
              <div class="flex justify-end gap-2 border-t border-base-200 pt-4">
                <app-button text="Close" color="Primary" (click)="closeLinkedArticleModal()" />
              </div>
            </div>
          } @else {
            <div class="space-y-4">
              <p class="text-sm text-base-content/70">No readable content is available.</p>
              <div class="flex justify-end">
                <app-button text="Close" color="Primary" (click)="closeLinkedArticleModal()" />
              </div>
            </div>
          }
        </app-modal>

        <!-- Mapping Modal -->
        <app-modal [visible]="showMappingModal()" (closed)="closeMappingModal()">
          <div class="space-y-6">
            <div>
              <h2 class="text-xl font-bold">
                {{ editingMapping() ? 'Edit Mapping' : 'Create Mapping' }}
              </h2>
              <p class="mt-1 text-base-content/70">
                {{
                  editingMapping()
                    ? 'Update the mapping details below.'
                    : 'Create a new error code mapping.'
                }}
              </p>
            </div>

            <form [formGroup]="mappingForm" class="space-y-4">
              <!-- Error Code -->
              <app-input-text
                label="Error Code"
                formControlName="errorCode"
                required="true"
                placeholder="e.g., 401, 404, 500" />

              <!-- Article -->
              <app-article-selector
                label="Linked Article"
                placeholder="Select an article"
                formControlName="articleId"
                [articles]="articles()"
                [required]="true" />

              <!-- Description -->
              <app-input-text
                label="Description"
                formControlName="description"
                required="true"
                placeholder="Brief description for the error" />
            </form>
            @if (mappingError()) {
              <p class="text-sm text-error">{{ mappingError() }}</p>
            }

            <div class="flex justify-end gap-2">
              <app-button text="Cancel" color="Ghost" (click)="closeMappingModal()" />
              <app-button
                [text]="editingMapping() ? 'Update Mapping' : 'Create Mapping'"
                color="Primary"
                [disabled]="mappingForm.invalid || saving()"
                [loading]="saving()"
                (click)="saveMapping()" />
            </div>
          </div>
        </app-modal>

        <!-- Delete Confirmation Modal -->
        <app-modal [visible]="showDeleteModal()" (closed)="closeDeleteModal()">
          <div class="space-y-6">
            <div>
              <h2 class="text-xl font-bold">Delete Mapping</h2>
              <p class="mt-1 text-base-content/70">
                Are you sure you want to delete the mapping for error code "{{
                  mappingToDelete()?.errorCode
                }}"? This action cannot be undone.
              </p>
            </div>

            <div class="flex justify-end gap-2">
              <app-button text="Cancel" color="Ghost" (click)="closeDeleteModal()" />
              <app-button
                text="Delete Mapping"
                color="Error"
                [loading]="deleting()"
                (click)="deleteMapping()" />
            </div>
          </div>
        </app-modal>
      </div>
    </app-page>
  `,
})
export class ManageMappings implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly errorCodeLookupService = inject(ErrorCodeLookupService);
  private readonly supportArticleService = inject(SupportArticleService);

  protected readonly isAdmin = signal(false);
  protected readonly mappings = signal<ErrorCodeMappingDto[]>([]);
  protected readonly showInactive = signal(false);
  protected readonly articles = signal<SupportArticleListDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly showMappingModal = signal(false);
  protected readonly showDeleteModal = signal(false);
  protected readonly editingMapping = signal<ErrorCodeMappingDto | null>(null);
  protected readonly mappingToDelete = signal<ErrorCodeMappingDto | null>(null);
  protected readonly saving = signal(false);
  protected readonly deleting = signal(false);
  protected readonly mappingError = signal<string | null>(null);
  protected readonly showLinkedArticleModal = signal(false);
  protected readonly loadingLinkedArticle = signal(false);
  protected readonly linkedArticleError = signal<string | null>(null);
  protected readonly linkedArticle = signal<SupportArticleDetailDto | null>(null);
  protected readonly linkedArticleContent = signal<object | null>(null);
  protected readonly visibleMappings = computed(() => {
    if (this.showInactive()) {
      return this.mappings();
    }

    return this.mappings().filter((mapping) => mapping.isActive);
  });

  protected readonly columnDefs = computed<ColDef<ErrorCodeMappingDto>[]>(() => {
    const columns: ColDef<ErrorCodeMappingDto>[] = [
      {
        field: 'errorCode',
        headerName: 'Error Code',
        width: 150,
        cellRenderer: SupportErrorCodeCellRenderer,
      },
      {
        field: 'description',
        headerName: 'Description',
        minWidth: 200,
      },
      {
        headerName: 'Linked Article',
        minWidth: 250,
        cellRenderer: SupportLinkedArticleCellRenderer,
        cellRendererParams: {
          onView: (articleSlug: string) => this.openLinkedArticle(articleSlug),
        } as SupportLinkedArticleCellRendererParams,
      },
    ];

    if (this.isAdmin()) {
      columns.push({
        headerName: 'Actions',
        width: 150,
        resizable: false,
        sortable: false,
        filter: false,
        cellRenderer: SupportMappingActionsCellRenderer,
        cellRendererParams: {
          onEdit: (id: number) => {
            const mapping = this.mappings().find((m) => m.id === id);
            if (mapping) {
              this.editMapping(mapping);
            }
          },
          onDelete: (id: number) => {
            const mapping = this.mappings().find((m) => m.id === id);
            if (mapping) {
              this.confirmDeleteMapping(mapping);
            }
          },
        } as SupportMappingActionsCellRendererParams,
      });
    }

    return columns;
  });

  protected readonly mappingForm = new FormGroup<MappingForm>({
    errorCode: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)],
    }),
    articleId: new FormControl(0, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
  });

  ngOnInit(): void {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('SUPPORT_ADMIN'));
      if (this.isAdmin()) {
        this.loadData();
        return;
      }

      this.loadMappings(true);
    });

    this.route.queryParamMap.subscribe((params) => {
      const errorCode = params.get('errorCode');
      const description = params.get('description');

      if (errorCode) {
        this.openPrefilledMappingModal(errorCode, description ?? errorCode);
      }
    });
  }

  protected openMappingModal(): void {
    if (!this.isAdmin()) {
      return;
    }

    if (this.articles().length === 0) {
      this.loadArticlesSeparately();
    }

    this.editingMapping.set(null);
    this.mappingError.set(null);
    this.mappingForm.reset({
      errorCode: '',
      articleId: 0,
      description: '',
    });
    this.showMappingModal.set(true);
  }

  protected toggleShowInactive(event: Event): void {
    if (!this.isAdmin()) {
      return;
    }

    const input = event.target as HTMLInputElement | null;
    this.showInactive.set(Boolean(input?.checked));
  }

  protected openPrefilledMappingModal(errorCode: string, description: string): void {
    if (!this.isAdmin()) {
      return;
    }

    if (this.articles().length === 0) {
      this.loadArticlesSeparately();
    }

    this.editingMapping.set(null);
    this.mappingError.set(null);
    this.mappingForm.reset({
      errorCode,
      articleId: 0,
      description,
    });
    this.showMappingModal.set(true);
  }

  protected closeMappingModal(): void {
    this.showMappingModal.set(false);
    this.editingMapping.set(null);
    this.mappingError.set(null);
  }

  protected editMapping(mapping: ErrorCodeMappingDto): void {
    if (!this.isAdmin()) {
      return;
    }

    this.editingMapping.set(mapping);
    this.mappingError.set(null);
    this.mappingForm.patchValue({
      errorCode: mapping.errorCode,
      articleId: mapping.articleId,
      description: mapping.description,
    });
    this.showMappingModal.set(true);
  }

  protected saveMapping(): void {
    if (!this.isAdmin() || this.mappingForm.invalid) return;

    this.mappingError.set(null);
    this.saving.set(true);
    const formValue = this.mappingForm.value;

    if (this.editingMapping()) {
      const updateRequest: ErrorCodeMappingUpdateRequest = {
        errorCode: formValue.errorCode!,
        articleId: formValue.articleId!,
        description: formValue.description!,
      };

      this.errorCodeLookupService
        .updateMapping(this.editingMapping()!.id, updateRequest)
        .subscribe({
          next: () => {
            this.saving.set(false);
            this.closeMappingModal();
            this.loadMappings();
          },
          error: (error) => {
            console.error('Failed to update mapping:', error);
            this.mappingError.set(this.getErrorMessage(error, 'Failed to update mapping.'));
            this.saving.set(false);
          },
        });
    } else {
      const createRequest: ErrorCodeMappingCreateRequest = {
        errorCode: formValue.errorCode!,
        articleId: formValue.articleId!,
        description: formValue.description!,
      };

      this.errorCodeLookupService.createMapping(createRequest).subscribe({
        next: () => {
          this.saving.set(false);
          this.closeMappingModal();
          this.loadMappings();
        },
        error: (error) => {
          console.error('Failed to create mapping:', error);
          this.mappingError.set(this.getErrorMessage(error, 'Failed to create mapping.'));
          this.saving.set(false);
        },
      });
    }
  }

  protected confirmDeleteMapping(mapping: ErrorCodeMappingDto): void {
    if (!this.isAdmin()) {
      return;
    }

    this.mappingToDelete.set(mapping);
    this.showDeleteModal.set(true);
  }

  protected closeDeleteModal(): void {
    this.showDeleteModal.set(false);
    this.mappingToDelete.set(null);
  }

  protected deleteMapping(): void {
    if (!this.isAdmin()) {
      return;
    }

    const mapping = this.mappingToDelete();
    if (!mapping) return;

    this.deleting.set(true);
    this.errorCodeLookupService.deleteMapping(mapping.id).subscribe({
      next: () => {
        this.deleting.set(false);
        this.closeDeleteModal();
        this.loadMappings();
      },
      error: (error) => {
        console.error('Failed to delete mapping:', error);
        this.deleting.set(false);
      },
    });
  }

  protected closeLinkedArticleModal(): void {
    this.showLinkedArticleModal.set(false);
    this.loadingLinkedArticle.set(false);
    this.linkedArticleError.set(null);
    this.linkedArticle.set(null);
    this.linkedArticleContent.set(null);
  }

  private loadData(): void {
    this.loading.set(true);

    forkJoin({
      mappings: this.errorCodeLookupService.getAllMappings(),
      articles: this.supportArticleService.getAll(),
    }).subscribe({
      next: ({ mappings, articles }) => {
        this.mappings.set(mappings || []);
        this.articles.set(articles || []);
        this.loading.set(false);
      },
      error: (error) => {
        console.error('Failed to load data:', error);
        this.loading.set(false);
        this.loadArticlesSeparately();
      },
    });
  }

  private loadArticlesSeparately(): void {
    this.supportArticleService.getAll().subscribe({
      next: (articles) => {
        this.articles.set(articles || []);
      },
      error: (error) => {
        console.error('Failed to load articles separately:', error);
      },
    });

    this.errorCodeLookupService.getAllMappings().subscribe({
      next: (mappings) => {
        this.mappings.set(mappings || []);
      },
      error: (error) => {
        console.error('Failed to load mappings separately:', error);
      },
    });
  }

  private loadMappings(updateLoadingState = false): void {
    if (updateLoadingState) {
      this.loading.set(true);
    }

    this.errorCodeLookupService.getAllMappings().subscribe({
      next: (mappings) => {
        this.mappings.set(mappings);
        if (updateLoadingState) {
          this.loading.set(false);
        }
      },
      error: (error) => {
        console.error('Failed to load mappings:', error);
        if (updateLoadingState) {
          this.loading.set(false);
        }
      },
    });
  }

  private openLinkedArticle(articleSlug: string): void {
    this.showLinkedArticleModal.set(true);
    this.loadingLinkedArticle.set(true);
    this.linkedArticleError.set(null);
    this.linkedArticle.set(null);
    this.linkedArticleContent.set(null);
    this.supportArticleService.getBySlug(articleSlug).subscribe({
      next: (article) => {
        this.linkedArticle.set(article);
        try {
          this.linkedArticleContent.set(JSON.parse(article.contentJson) as object);
        } catch {
          this.linkedArticleContent.set(null);
        }
        this.loadingLinkedArticle.set(false);
      },
      error: (error) => {
        this.linkedArticleError.set(this.getErrorMessage(error, 'Failed to load article.'));
        this.loadingLinkedArticle.set(false);
      },
    });
  }

  protected formatDateTime(value: number): string {
    return new Date(value).toLocaleString();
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
      const payload = error as { description?: string; detail?: string; title?: string };
      return payload.description ?? payload.detail ?? payload.title ?? fallback;
    }
    return fallback;
  }
}
