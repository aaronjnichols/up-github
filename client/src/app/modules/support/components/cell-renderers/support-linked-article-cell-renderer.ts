import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Icon } from 'app/components/icon/icon';
import { ErrorCodeMappingDto } from '../../models/error-code-mapping.model';

export type SupportLinkedArticleCellRendererParams = ICellRendererParams<ErrorCodeMappingDto> & {
  onView?: (articleSlug: string) => void;
};

@Component({
  selector: 'app-support-linked-article-cell-renderer',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (articleSlug()) {
      <button
        type="button"
        class="btn justify-start gap-1 px-2 btn-ghost btn-sm"
        [disabled]="!canView()"
        [title]="'Open article: ' + articleTitle()"
        (click)="viewArticle()">
        <app-icon iconCode="article_shortcut" />
        <span class="truncate">{{ articleTitleExcerpt() }}</span>
      </button>
    } @else {
      <span class="text-base-content/50">No article linked</span>
    }
  `,
})
export class SupportLinkedArticleCellRenderer implements ICellRendererAngularComp {
  protected readonly articleSlug = signal<string | null>(null);
  protected readonly articleTitle = signal('');
  protected readonly articleTitleExcerpt = signal('');
  protected readonly canView = signal(false);
  private onViewCallback: ((articleSlug: string) => void) | undefined;

  agInit(params: SupportLinkedArticleCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: SupportLinkedArticleCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected viewArticle(): void {
    const slug = this.articleSlug();
    if (slug && this.onViewCallback) {
      this.onViewCallback(slug);
    }
  }

  private updateState(params: SupportLinkedArticleCellRendererParams): void {
    const title = params.data?.articleTitle ?? '';
    this.articleSlug.set(params.data?.articleSlug ?? null);
    this.articleTitle.set(title);
    this.articleTitleExcerpt.set(title.length > 50 ? `${title.slice(0, 50)}...` : title);
    this.onViewCallback = params.onView;
    this.canView.set(Boolean(params.data?.articleSlug && params.onView));
  }
}
