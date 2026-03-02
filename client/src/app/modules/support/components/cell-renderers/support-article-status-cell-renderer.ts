import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { SupportArticleStatus } from '../../models/support-article.model';

@Component({
  selector: 'app-support-article-status-cell-renderer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <span class="badge" [class]="badgeClass()">{{ statusText() }}</span> `,
})
export class SupportArticleStatusCellRenderer implements ICellRendererAngularComp {
  protected readonly statusText = signal('Unknown');
  protected readonly badgeClass = signal('badge-outline');

  agInit(params: ICellRendererParams<unknown, SupportArticleStatus>): void {
    this.updateState(params.value);
  }

  refresh(params: ICellRendererParams<unknown, SupportArticleStatus>): boolean {
    this.updateState(params.value);
    return true;
  }

  private updateState(status: SupportArticleStatus | null | undefined): void {
    switch (status) {
      case SupportArticleStatus.Published:
        this.statusText.set('Published');
        this.badgeClass.set('badge-success');
        return;
      case SupportArticleStatus.Archived:
        this.statusText.set('Archived');
        this.badgeClass.set('badge-outline');
        return;
      default:
        this.statusText.set('Unknown');
        this.badgeClass.set('badge-outline');
    }
  }
}
