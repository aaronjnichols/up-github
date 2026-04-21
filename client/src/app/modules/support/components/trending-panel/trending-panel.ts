import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import {
  ErrorCodeMappingCreateRequest,
  ErrorCodeMappingUpdateRequest,
} from '../../models/error-code-mapping.model';
import {
  SupportArticleCreateRequest,
  SupportArticleDetailDto,
  SupportArticleListDto,
  SupportArticleStatus,
} from '../../models/support-article.model';
import { TrendingIssueDto } from '../../models/trending-issue.model';
import { ErrorCodeLookupService } from '../../services/error-code-lookup-service';
import { SupportArticleService } from '../../services/support-article-service';
import {
  TrendingAnalysisResult,
  TrendingErrorsService,
} from '../../services/trending-errors-service';
import {
  SupportArticleEditorDefaults,
  SupportArticleEditorModal,
  SupportArticleEditorSubmitRequest,
} from '../support-article-editor-modal/support-article-editor-modal';

type ExistingArticleOption = {
  id: number;
  title: string;
  summary: string;
  status: SupportArticleStatus;
  modifiedAt: number | null;
};

@Component({
  selector: 'app-trending-panel',
  host: {
    class: 'block',
  },
  imports: [
    Button,
    Card,
    DropDown,
    Icon,
    Modal,
    RichTextEditor,
    RouterLink,
    SupportArticleEditorModal,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-card bodyClasses="flex flex-col">
      <div class="flex flex-col space-y-4">
        <div class="flex items-center justify-between">
          <h2 class="mr-5">Trending Issues</h2>
          <p class="text-sm text-base-content/70">Top issues from the last 7 days</p>
          <app-button
            text="Analyze current trends"
            color="Primary"
            size="Small"
            icon="refresh"
            [disabled]="analyzingTrending()"
            (click)="refreshTrendingAnalysis()" />
        </div>
        @if (analysisResult()) {
          <div class="mb-3 rounded-lg bg-success/10 p-3 text-sm">
            <div class="flex items-center gap-2 font-semibold text-success">
              <app-icon iconCode="check_circle" classes="text-sm" />
              <span>Analysis Complete</span>
            </div>
            <ul class="mt-1 list-inside list-disc text-success/80">
              <li>{{ analysisResult()!.issuesFound }} issues found</li>
              <li>{{ analysisResult()!.snapshotsCreated }} snapshots created</li>
              <li>{{ analysisResult()!.oldSnapshotsDeleted }} old snapshots cleaned</li>
              <li>Captured {{ formatDateTime(analysisResult()!.capturedAt) }}</li>
            </ul>
          </div>
        }
        @if (analysisError()) {
          <div class="mb-3 rounded-lg bg-error/10 p-3 text-sm">
            <div class="flex items-center gap-2 font-semibold text-error">
              <app-icon iconCode="error" classes="text-sm" />
              <span>Analysis Failed</span>
            </div>
            <p class="text-error/80">{{ analysisError() }}</p>
          </div>
        }
        @if (loading() || analyzingTrending()) {
          <div class="py-8 text-center">
            <span class="loading loading-spinner"></span>
            <p class="text-sm text-base-content/70">Loading trending issues...</p>
          </div>
        } @else if (trendingIssues().length === 0) {
          <div class="py-8 text-center">
            <app-icon iconCode="trending_up" classes="text-4xl text-base-content/30" />
            <p class="text-sm text-base-content/70">No trending issues found</p>
          </div>
        } @else {
          <div class="space-y-3 pb-3">
            @for (issue of trendingIssues(); track issue.errorCode) {
              <div class="hover:bg-base-50 rounded-lg border border-base-300 p-1 transition-colors">
                <div class="flex items-start justify-between gap-3">
                  <div class="min-w-0 flex-1">
                    <div class="flex flex-wrap items-center gap-2 text-xs">
                      <code class="rounded bg-base-200 px-2 py-1 font-mono text-xs">
                        {{ issue.errorCode }}
                      </code>
                      @if (!issue.hasArticle) {
                        <span class="badge badge-xs badge-warning">No Linked Articles</span>
                      }
                      <div class="badge flex items-center gap-1 badge-sm">
                        <app-icon iconCode="error_outline" [size]="16" />
                        <span>{{ issue.count }} errors</span>
                      </div>
                      <div class="badge flex items-center gap-1 badge-sm">
                        <app-icon iconCode="people" [size]="16" />
                        <span>{{ issue.affectedUsers ?? 0 }} users</span>
                      </div>
                      @if (issue.percentChange !== null) {
                        <div class="badge flex items-center gap-1 badge-sm">
                          <app-icon
                            [iconCode]="issue.percentChange >= 0 ? 'trending_up' : 'trending_down'"
                            [size]="20" />
                          <span>{{ formatPercentChange(issue.percentChange) }}</span>
                        </div>
                      }
                      @if (issue.lastSeen !== null) {
                        <div class="badge flex items-center gap-1 badge-sm">
                          <app-icon iconCode="schedule" [size]="16" />
                          <span>Last seen {{ formatDateTime(issue.lastSeen) }}</span>
                        </div>
                      }
                    </div>
                    @if (issue.summary) {
                      <p class="mb-2 text-xs text-base-content/70">
                        {{ issue.summary }}
                      </p>
                    }
                    @if (issue.topOperationName || issue.topExceptionType) {
                      <div
                        class="mt-2 flex flex-wrap items-center gap-2 text-xs text-base-content/70">
                        @if (issue.topOperationName) {
                          <span class="badge badge-outline badge-xs">{{
                            issue.topOperationName
                          }}</span>
                        }
                        @if (issue.topExceptionType) {
                          <span class="badge badge-outline badge-xs">{{
                            issue.topExceptionType
                          }}</span>
                        }
                      </div>
                    }
                  </div>
                  <div class="shrink-0">
                    <button
                      type="button"
                      class="btn btn-ghost btn-xs"
                      [attr.aria-expanded]="isIssueExpanded(issue.errorCode)"
                      (click)="toggleIssueExpanded(issue.errorCode)">
                      <app-icon
                        [iconCode]="
                          isIssueExpanded(issue.errorCode) ? 'expand_less' : 'expand_more'
                        " />
                    </button>
                  </div>
                </div>
                @if (isIssueExpanded(issue.errorCode)) {
                  <div class="mt-3 space-y-3">
                    <div class="rounded-lg bg-base-200/50 p-2">
                      <div class="flex items-center justify-between">
                        <span class="text-xs font-medium">
                          Most recent errors ({{ issue.recentErrors.length }})
                        </span>
                        <button
                          type="button"
                          class="btn btn-ghost btn-xs"
                          [attr.aria-expanded]="isIssueRecentErrorsExpanded(issue.errorCode)"
                          (click)="toggleIssueRecentErrorsFromEvent($event, issue.errorCode)">
                          <app-icon
                            [iconCode]="
                              isIssueRecentErrorsExpanded(issue.errorCode)
                                ? 'expand_less'
                                : 'expand_more'
                            " />
                        </button>
                      </div>
                      @if (isIssueRecentErrorsExpanded(issue.errorCode)) {
                        @if (issue.recentErrors.length === 0) {
                          <div class="mt-2 text-xs text-base-content/60">
                            No recent errors were returned for this issue.
                          </div>
                        } @else {
                          <div class="mt-2 space-y-2">
                            @for (recentError of issue.recentErrors; track $index) {
                              <div
                                class="rounded border border-base-300 bg-base-200/60 p-2 text-xs">
                                <div class="flex flex-wrap items-center gap-2 text-base-content/70">
                                  <span>{{ formatDateTime(recentError.timestamp) }}</span>
                                  @if (recentError.exceptionType) {
                                    <span class="badge badge-outline badge-xs">
                                      {{ recentError.exceptionType }}
                                    </span>
                                  }
                                  @if (recentError.operationName) {
                                    <span class="badge badge-outline badge-xs">
                                      {{ recentError.operationName }}
                                    </span>
                                  }
                                </div>
                                @if (recentError.message) {
                                  <p
                                    class="mt-1 whitespace-pre-wrap text-base-content/80"
                                    [title]="recentError.message">
                                    {{ getRecentErrorMessagePreview(recentError.message) }}
                                  </p>
                                }
                              </div>
                            }
                          </div>
                        }
                      }
                    </div>
                    <div class="flex flex-col items-end gap-2">
                      @if (issue.linkedArticles.length > 0) {
                        <div class="flex flex-wrap items-center justify-end gap-2">
                          @for (linkedArticle of issue.linkedArticles; track linkedArticle.id) {
                            <button
                              type="button"
                              class="btn gap-1 btn-xs btn-primary"
                              [title]="'View linked article: ' + linkedArticle.title"
                              (click)="openLinkedArticle(linkedArticle.slug)">
                              <app-icon iconCode="article_shortcut" />
                              <span>{{ getLinkedArticleTitleExcerpt(linkedArticle.title) }}</span>
                            </button>
                          }
                        </div>
                      }
                      @if (isAdmin()) {
                        <div class="flex items-center gap-2">
                          <app-button
                            text="Create Article"
                            color="Primary"
                            size="Small"
                            (click)="openCreateArticleModal(issue)" />
                          <app-button
                            text="Link Existing Article"
                            color="Default"
                            size="Small"
                            (click)="openAddExistingArticleModal(issue)" />
                        </div>
                      }
                    </div>
                  </div>
                }
              </div>
            }
          </div>
          @if (showViewAll()) {
            <div class="pt-2 text-center">
              <a [routerLink]="['/support']" class="link text-sm link-primary">
                View all help articles ->
              </a>
            </div>
          }
        }
      </div>
    </app-card>

    <app-support-article-editor-modal
      [visible]="showCreateArticleModal()"
      mode="create"
      [defaults]="createArticleEditorDefaults()"
      [description]="createArticleEditorDescription()"
      [showDescription]="true"
      descriptionLabel="Description"
      submitText="Create and Link"
      [loading]="creatingArticle() || mappingActionLoading()"
      [errorMessage]="createArticleEditorError()"
      (closed)="closeCreateArticleModal()"
      (submitted)="saveCreatedArticle($event)" />

    <app-modal [visible]="showAddExistingArticleModal()" (closed)="closeAddExistingArticleModal()">
      <div class="space-y-6">
        <div>
          <h2 class="text-xl font-bold">Add Existing Article</h2>
          @if (selectedIssueForArticleAction()) {
            <p class="mt-1 text-sm text-base-content/70">
              Link an article to <code>{{ selectedIssueForArticleAction()!.errorCode }}</code>
            </p>
          }
        </div>
        @if (existingArticlesLoading()) {
          <div class="py-4 text-center">
            <span class="loading loading-spinner"></span>
          </div>
        } @else if (existingArticleOptions().length === 0) {
          <p class="text-sm text-base-content/70">No articles are available for linking.</p>
        } @else {
          <div class="space-y-2">
            <span class="text-sm font-medium">Article</span>
            <app-dropdown
              [items]="existingArticleOptions()"
              [selectedItem]="selectedExistingArticleOption()"
              [trackBy]="trackExistingArticleOption"
              placeholder="Select an article"
              (selectionChange)="selectExistingArticle($event)">
              <ng-template #selected let-item>
                <div class="truncate">
                  {{ item.title }}
                </div>
              </ng-template>
              <ng-template #item let-item>
                <div class="w-full px-3 py-2">
                  <div class="truncate text-sm font-medium">{{ item.title }}</div>
                  <div class="mt-1 flex flex-wrap items-center gap-1 text-xs">
                    <span class="badge badge-outline badge-xs">{{
                      getStatusDisplay(item.status)
                    }}</span>
                    @if (item.modifiedAt) {
                      <span class="text-base-content/60">
                        Updated {{ formatDateTime(item.modifiedAt) }}
                      </span>
                    }
                  </div>
                  @if (item.summary) {
                    <p class="mt-1 text-xs text-base-content/70">
                      {{ item.summary }}
                    </p>
                  }
                </div>
              </ng-template>
            </app-dropdown>
            <div class="form-control">
              <label class="label" for="link-existing-description">
                <span class="label-text">
                  Description
                  <span class="text-error">*</span>
                </span>
              </label>
              <input
                id="link-existing-description"
                class="input-bordered input w-full"
                type="text"
                [value]="mappingDescription()"
                placeholder="Brief description for the error mapping"
                (input)="onMappingDescriptionInput($event)" />
            </div>
          </div>
        }
        @if (mappingActionError()) {
          <p class="text-sm text-error">{{ mappingActionError() }}</p>
        }
        <div class="flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="closeAddExistingArticleModal()" />
          <app-button
            text="Link Article"
            color="Primary"
            [disabled]="!canSubmitExistingArticleLink() || mappingActionLoading()"
            [loading]="mappingActionLoading()"
            (click)="linkSelectedExistingArticle()" />
        </div>
      </div>
    </app-modal>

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
  `,
})
export class TrendingPanel implements OnInit {
  private readonly errorCodeLookupService = inject(ErrorCodeLookupService);
  private readonly supportArticleService = inject(SupportArticleService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly trendingErrorsService = inject(TrendingErrorsService);

  readonly showViewAll = input(true);
  readonly isAdmin = input(false);

  protected readonly trendingIssues = signal<TrendingIssueDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly analyzingTrending = signal(false);
  protected readonly analysisResult = signal<TrendingAnalysisResult | null>(null);
  protected readonly analysisError = signal<string | null>(null);
  protected readonly expandedIssueCards = signal<Set<string>>(new Set());
  protected readonly expandedRecentErrorMenus = signal<Set<string>>(new Set());
  protected readonly showCreateArticleModal = signal(false);
  protected readonly showAddExistingArticleModal = signal(false);
  protected readonly selectedIssueForArticleAction = signal<TrendingIssueDto | null>(null);
  protected readonly creatingArticle = signal(false);
  protected readonly createArticleError = signal<string | null>(null);
  protected readonly mappingActionLoading = signal(false);
  protected readonly mappingActionError = signal<string | null>(null);
  protected readonly existingArticlesLoading = signal(false);
  protected readonly existingArticles = signal<SupportArticleListDto[]>([]);
  protected readonly selectedExistingArticleOption = signal<ExistingArticleOption | null>(null);
  protected readonly showLinkedArticleModal = signal(false);
  protected readonly loadingLinkedArticle = signal(false);
  protected readonly linkedArticleError = signal<string | null>(null);
  protected readonly linkedArticle = signal<SupportArticleDetailDto | null>(null);
  protected readonly linkedArticleContent = signal<object | null>(null);
  protected readonly mappingDescription = signal('');
  protected readonly createArticleEditorDefaults = computed<SupportArticleEditorDefaults | null>(
    () => {
      const selectedIssue = this.selectedIssueForArticleAction();
      if (!selectedIssue) {
        return null;
      }

      return {
        title: selectedIssue.description || selectedIssue.errorCode,
        summary: selectedIssue.summary ?? selectedIssue.description ?? '',
        description: selectedIssue.description || selectedIssue.errorCode,
        contentJson: '',
      };
    },
  );
  protected readonly createArticleEditorDescription = computed(() => {
    const selectedIssue = this.selectedIssueForArticleAction();
    if (!selectedIssue) {
      return '';
    }

    return `Create and map article for ${selectedIssue.errorCode}`;
  });
  protected readonly createArticleEditorError = computed(
    () => this.mappingActionError() || this.createArticleError(),
  );
  protected readonly existingArticleOptions = computed(() =>
    this.existingArticles()
      .filter((article) => article.status === SupportArticleStatus.Published)
      .map((article) => ({
        id: article.id,
        title: article.title,
        summary: article.summary,
        status: article.status,
        modifiedAt: article.modifiedAt,
      })),
  );
  protected readonly trackExistingArticleOption = (
    index: number,
    option: ExistingArticleOption,
  ) => {
    void index;
    return option.id;
  };

  ngOnInit(): void {
    this.loadTrendingIssues();
  }

  refresh(): void {
    this.loadTrendingIssues();
  }

  protected refreshTrendingAnalysis(): void {
    this.telemetryContextService.setOperationContext('Support.Trending.Analyze', 'support');
    this.telemetryContextService.recordAction('submit', 'Analyzed Support Trending Issues');
    this.analyzingTrending.set(true);
    this.analysisError.set(null);
    this.analysisResult.set(null);

    this.trendingErrorsService.analyzeTrending().subscribe({
      next: (result) => {
        this.analysisResult.set(result);
        this.analyzingTrending.set(false);
        this.loadTrendingIssues();
      },
      error: (error: { error?: { title?: string; description?: string } }) => {
        const errorMsg =
          error.error?.title || error.error?.description || 'Failed to analyze trending data';
        this.analysisError.set(errorMsg);
        this.analyzingTrending.set(false);
      },
    });
  }

  private loadTrendingIssues(): void {
    this.telemetryContextService.setOperationContext('Support.Trending.Load', 'support');
    this.loading.set(true);
    this.error.set(null);

    this.trendingErrorsService.getTrending().subscribe({
      next: (issues: TrendingIssueDto[]) => {
        const normalizedIssues = issues.map((issue) => ({
          ...issue,
          linkedArticles:
            issue.linkedArticles && issue.linkedArticles.length > 0
              ? issue.linkedArticles
              : issue.articleSlug
                ? [
                    {
                      id: issue.articleId ?? 0,
                      title: issue.articleTitle ?? issue.description,
                      slug: issue.articleSlug,
                    },
                  ]
                : [],
        }));
        this.trendingIssues.set(normalizedIssues);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        console.error('Failed to load trending issues:', error);
        this.error.set('Failed to load trending issues');
        this.trendingIssues.set([]);
        this.loading.set(false);
      },
    });
  }

  protected openCreateArticleModal(issue: TrendingIssueDto): void {
    if (!this.isAdmin()) {
      return;
    }

    this.selectedIssueForArticleAction.set(issue);
    this.createArticleError.set(null);
    this.mappingActionError.set(null);
    this.showCreateArticleModal.set(true);
  }

  protected closeCreateArticleModal(): void {
    this.showCreateArticleModal.set(false);
    this.selectedIssueForArticleAction.set(null);
  }

  protected saveCreatedArticle(request: SupportArticleEditorSubmitRequest): void {
    if (!this.isAdmin()) {
      return;
    }

    const selectedIssue = this.selectedIssueForArticleAction();
    if (!selectedIssue) {
      return;
    }

    this.telemetryContextService.setOperationContext('Support.Article.Create', 'support');
    this.telemetryContextService.recordAction('save', 'Created Support Article');
    const createRequest: SupportArticleCreateRequest = {
      title: request.title,
      summary: request.summary,
      contentJson: request.contentJson,
    };

    this.creatingArticle.set(true);
    this.createArticleError.set(null);

    this.supportArticleService.create(createRequest).subscribe({
      next: (article) => {
        this.creatingArticle.set(false);
        this.linkArticleToIssue(
          selectedIssue,
          article.id,
          request.description ?? selectedIssue.description ?? selectedIssue.errorCode,
          () => {
            this.closeCreateArticleModal();
          },
        );
      },
      error: (error: unknown) => {
        console.error('Failed to create article:', error);
        this.createArticleError.set(this.getErrorMessage(error, 'Failed to create article.'));
        this.creatingArticle.set(false);
      },
    });
  }

  protected openAddExistingArticleModal(issue: TrendingIssueDto): void {
    if (!this.isAdmin()) {
      return;
    }

    this.selectedIssueForArticleAction.set(issue);
    this.selectedExistingArticleOption.set(null);
    this.mappingDescription.set(issue.description || issue.errorCode);
    this.mappingActionError.set(null);
    this.showAddExistingArticleModal.set(true);
    this.loadExistingArticles();
  }

  protected closeAddExistingArticleModal(): void {
    this.showAddExistingArticleModal.set(false);
    this.selectedIssueForArticleAction.set(null);
    this.selectedExistingArticleOption.set(null);
    this.mappingDescription.set('');
  }

  protected selectExistingArticle(article: ExistingArticleOption): void {
    this.selectedExistingArticleOption.set(article);
  }

  protected linkSelectedExistingArticle(): void {
    if (!this.isAdmin()) {
      return;
    }

    this.telemetryContextService.setOperationContext('Support.Article.Link', 'support');
    this.telemetryContextService.recordAction('submit', 'Linked Support Article');
    const selectedIssue = this.selectedIssueForArticleAction();
    const selectedArticle = this.selectedExistingArticleOption();
    if (!selectedIssue || !selectedArticle) {
      this.mappingActionError.set('Select an article before linking.');
      return;
    }
    const description = this.resolveDescription(this.mappingDescription());
    if (!description) {
      this.mappingActionError.set('Description is required.');
      return;
    }
    this.linkArticleToIssue(selectedIssue, selectedArticle.id, description, () => {
      this.closeAddExistingArticleModal();
    });
  }

  protected canSubmitExistingArticleLink(): boolean {
    return (
      !!this.selectedExistingArticleOption() && !!this.resolveDescription(this.mappingDescription())
    );
  }

  protected onMappingDescriptionInput(event: Event): void {
    const nextValue = (event.target as HTMLInputElement).value;
    this.mappingDescription.set(nextValue);
  }

  private resolveDescription(value: string): string | null {
    const normalized = value.trim();
    return normalized.length > 0 ? normalized : null;
  }

  private loadExistingArticles(): void {
    this.existingArticlesLoading.set(true);
    this.supportArticleService.getAll().subscribe({
      next: (articles) => {
        this.existingArticles.set(articles);
        this.existingArticlesLoading.set(false);
      },
      error: (error: unknown) => {
        console.error('Failed to load existing articles:', error);
        this.mappingActionError.set(
          this.getErrorMessage(error, 'Failed to load existing articles.'),
        );
        this.existingArticlesLoading.set(false);
      },
    });
  }

  private linkArticleToIssue(
    issue: TrendingIssueDto,
    articleId: number,
    description: string,
    onSuccess: () => void,
  ): void {
    if (!this.isAdmin()) {
      return;
    }

    this.mappingActionLoading.set(true);
    this.mappingActionError.set(null);

    this.errorCodeLookupService.getAllMappings().subscribe({
      next: (mappings) => {
        const existingMapping = mappings.find(
          (mapping) =>
            mapping.errorCode.toLowerCase() === issue.errorCode.toLowerCase() &&
            mapping.articleId === articleId,
        );
        if (existingMapping) {
          const request: ErrorCodeMappingUpdateRequest = {
            errorCode: issue.errorCode,
            articleId,
            description,
          };
          this.errorCodeLookupService.updateMapping(existingMapping.id, request).subscribe({
            next: () => this.handleLinkSuccess(onSuccess),
            error: (error: unknown) => this.handleLinkFailure(error),
          });
          return;
        }

        const request: ErrorCodeMappingCreateRequest = {
          errorCode: issue.errorCode,
          articleId,
          description,
        };
        this.errorCodeLookupService.createMapping(request).subscribe({
          next: () => this.handleLinkSuccess(onSuccess),
          error: (error: unknown) => this.handleLinkFailure(error),
        });
      },
      error: (error: unknown) => this.handleLinkFailure(error),
    });
  }

  private handleLinkSuccess(onSuccess: () => void): void {
    this.mappingActionLoading.set(false);
    onSuccess();
    this.loadTrendingIssues();
  }

  private handleLinkFailure(error: unknown): void {
    console.error('Failed to link article mapping:', error);
    this.mappingActionError.set(
      this.getErrorMessage(error, 'Failed to link article to error code.'),
    );
    this.mappingActionLoading.set(false);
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

  protected formatDateTime(value: string | number): string {
    return new Date(value).toLocaleString();
  }

  protected formatPercentChange(percentChange: number): string {
    return `${percentChange >= 0 ? '+' : ''}${percentChange}%`;
  }

  protected getLinkedArticleTitleExcerpt(title: string): string {
    return title.length > 50 ? `${title.slice(0, 50)}...` : title;
  }

  protected getRecentErrorMessagePreview(message: string): string {
    return message.length > 200 ? `${message.slice(0, 200)}...` : message;
  }

  protected getStatusDisplay(status: SupportArticleStatus): string {
    switch (status) {
      case SupportArticleStatus.Published:
        return 'Published';
      case SupportArticleStatus.Archived:
        return 'Archived';
      default:
        return 'Unknown';
    }
  }

  protected toggleIssueExpanded(issueErrorCode: string): void {
    this.expandedIssueCards.update((currentIssues) => {
      const nextIssues = new Set(currentIssues);
      if (nextIssues.has(issueErrorCode)) {
        nextIssues.delete(issueErrorCode);
      } else {
        nextIssues.add(issueErrorCode);
      }
      return nextIssues;
    });
  }

  protected isIssueExpanded(issueErrorCode: string): boolean {
    return this.expandedIssueCards().has(issueErrorCode);
  }

  protected toggleIssueRecentErrors(issueErrorCode: string): void {
    this.expandedRecentErrorMenus.update((currentIssues) => {
      const nextIssues = new Set(currentIssues);
      if (nextIssues.has(issueErrorCode)) {
        nextIssues.delete(issueErrorCode);
      } else {
        nextIssues.add(issueErrorCode);
      }
      return nextIssues;
    });
  }

  protected toggleIssueRecentErrorsFromEvent(event: MouseEvent, issueErrorCode: string): void {
    event.preventDefault();
    event.stopPropagation();
    this.toggleIssueRecentErrors(issueErrorCode);
  }

  protected isIssueRecentErrorsExpanded(issueErrorCode: string): boolean {
    return this.expandedRecentErrorMenus().has(issueErrorCode);
  }

  protected closeLinkedArticleModal(): void {
    this.showLinkedArticleModal.set(false);
    this.loadingLinkedArticle.set(false);
    this.linkedArticleError.set(null);
    this.linkedArticle.set(null);
    this.linkedArticleContent.set(null);
  }

  protected openLinkedArticle(slug: string): void {
    this.showLinkedArticleModal.set(true);
    this.loadingLinkedArticle.set(true);
    this.linkedArticleError.set(null);
    this.linkedArticle.set(null);
    this.linkedArticleContent.set(null);
    this.supportArticleService.getBySlug(slug).subscribe({
      next: (article) => {
        this.linkedArticle.set(article);
        try {
          this.linkedArticleContent.set(JSON.parse(article.contentJson) as object);
        } catch {
          this.linkedArticleContent.set(null);
        }
        this.loadingLinkedArticle.set(false);
      },
      error: (error: unknown) => {
        this.linkedArticleError.set(this.getErrorMessage(error, 'Failed to load article.'));
        this.loadingLinkedArticle.set(false);
      },
    });
  }
}
