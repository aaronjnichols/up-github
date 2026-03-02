import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { SupportArticleListDto } from '../../models/support-article.model';

export type SupportArticleTitleCellRendererParams = ICellRendererParams<
  SupportArticleListDto,
  string
> & {
  onSelect?: (articleId: number) => void;
};

@Component({
  selector: 'app-support-article-title-cell-renderer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-1">
      @if (isSelectable()) {
        <button
          type="button"
          class="cursor-pointer text-left hover:text-primary"
          (click)="select()">
          <div class="font-medium">{{ title() }}</div>
        </button>
      } @else {
        <div class="font-medium">{{ title() }}</div>
      }
    </div>
  `,
})
export class SupportArticleTitleCellRenderer implements ICellRendererAngularComp {
  protected readonly title = signal('');
  protected readonly isSelectable = signal(false);

  private articleId: number | null = null;
  private onSelectCallback: ((articleId: number) => void) | undefined;

  agInit(params: SupportArticleTitleCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: SupportArticleTitleCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected select(): void {
    if (this.articleId !== null && this.onSelectCallback) {
      this.onSelectCallback(this.articleId);
    }
  }

  private updateState(params: SupportArticleTitleCellRendererParams): void {
    this.articleId = params.data?.id ?? null;
    this.onSelectCallback = params.onSelect;
    this.title.set(params.data?.title ?? '');
    this.isSelectable.set(Boolean(params.onSelect && this.articleId !== null));
  }
}
