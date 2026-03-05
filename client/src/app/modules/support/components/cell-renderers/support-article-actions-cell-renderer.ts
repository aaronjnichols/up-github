import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Icon } from 'app/components/icon/icon';
import { SupportArticleStatus } from '../../models/support-article.model';

export type SupportArticleActionsCellRendererParams = ICellRendererParams & {
  onView?: (slug: string) => void;
  onEdit: (id: number) => void;
  onArchive: (id: number) => void;
  onRestore: (id: number) => void;
  onDelete: (id: number) => void;
};

@Component({
  selector: 'app-support-article-actions-cell-renderer',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mt-1 flex items-center justify-center gap-2">
      @if (canView()) {
        <button
          type="button"
          class="btn btn-ghost btn-sm"
          title="View article"
          (click)="viewArticle()">
          <app-icon iconCode="visibility" />
        </button>
      }
      <button
        type="button"
        class="btn btn-ghost btn-sm"
        title="Edit article"
        (click)="editArticle()">
        <app-icon iconCode="edit" />
      </button>
      @if (canArchive()) {
        <button
          type="button"
          class="btn btn-ghost btn-sm"
          title="Archive article"
          (click)="archiveArticle()">
          <app-icon iconCode="archive" />
        </button>
      }
      @if (canRestore()) {
        <button
          type="button"
          class="btn btn-ghost btn-sm"
          title="Restore article"
          (click)="restoreArticle()">
          <app-icon iconCode="unarchive" />
        </button>
      }
      <button
        type="button"
        class="btn text-error btn-ghost btn-sm"
        title="Delete article"
        (click)="deleteArticle()">
        <app-icon iconCode="delete" />
      </button>
    </div>
  `,
})
export class SupportArticleActionsCellRenderer implements ICellRendererAngularComp {
  protected readonly canView = signal(false);
  protected readonly canArchive = signal(false);
  protected readonly canRestore = signal(false);

  private articleId: number | null = null;
  private articleSlug: string | null = null;
  private onViewCallback: ((slug: string) => void) | undefined;
  private onEditCallback: ((id: number) => void) | undefined;
  private onArchiveCallback: ((id: number) => void) | undefined;
  private onRestoreCallback: ((id: number) => void) | undefined;
  private onDeleteCallback: ((id: number) => void) | undefined;

  agInit(params: SupportArticleActionsCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: SupportArticleActionsCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected viewArticle(): void {
    if (this.articleSlug && this.onViewCallback) {
      this.onViewCallback(this.articleSlug);
    }
  }

  protected editArticle(): void {
    if (this.articleId !== null && this.onEditCallback) {
      this.onEditCallback(this.articleId);
    }
  }

  protected archiveArticle(): void {
    if (this.articleId !== null && this.onArchiveCallback) {
      this.onArchiveCallback(this.articleId);
    }
  }

  protected restoreArticle(): void {
    if (this.articleId !== null && this.onRestoreCallback) {
      this.onRestoreCallback(this.articleId);
    }
  }

  protected deleteArticle(): void {
    if (this.articleId !== null && this.onDeleteCallback) {
      this.onDeleteCallback(this.articleId);
    }
  }

  private updateState(params: SupportArticleActionsCellRendererParams): void {
    this.articleId = params.data?.id ?? null;
    this.articleSlug = params.data?.slug ?? null;
    this.onViewCallback = params.onView;
    this.onEditCallback = params.onEdit;
    this.onArchiveCallback = params.onArchive;
    this.onRestoreCallback = params.onRestore;
    this.onDeleteCallback = params.onDelete;
    this.canView.set(
      params.data?.status === SupportArticleStatus.Published &&
        Boolean(this.articleSlug) &&
        Boolean(this.onViewCallback),
    );
    this.canArchive.set(
      params.data?.status !== SupportArticleStatus.Archived &&
        this.articleId !== null &&
        Boolean(this.onArchiveCallback),
    );
    this.canRestore.set(
      params.data?.status === SupportArticleStatus.Archived &&
        this.articleId !== null &&
        Boolean(this.onRestoreCallback),
    );
  }
}
