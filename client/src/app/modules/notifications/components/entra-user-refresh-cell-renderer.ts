import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Icon } from 'app/components/icon/icon';
import { EntraUserViewModel } from 'app/services/notifications/notification.viewmodel';

export type EntraUserRefreshCellRendererParams = ICellRendererParams<EntraUserViewModel> & {
  isRefreshing: (id: number) => boolean;
  onRefresh: (user: EntraUserViewModel) => void;
};

@Component({
  selector: 'app-entra-user-refresh-cell-renderer',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      class="btn btn-circle btn-ghost btn-sm"
      title="Sync from Entra"
      [disabled]="isRefreshing()"
      (click)="onRefresh()">
      @if (isRefreshing()) {
        <span class="loading loading-sm loading-spinner"></span>
      } @else {
        <app-icon iconCode="sync" [size]="20" />
      }
    </button>
  `,
})
export class EntraUserRefreshCellRenderer implements ICellRendererAngularComp {
  protected readonly isRefreshing = signal(false);
  private onRefreshCallback: ((user: EntraUserViewModel) => void) | undefined;
  private user: EntraUserViewModel | null = null;

  agInit(params: EntraUserRefreshCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: EntraUserRefreshCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected onRefresh(): void {
    if (this.onRefreshCallback && this.user) {
      this.onRefreshCallback(this.user);
    }
  }

  private updateState(params: EntraUserRefreshCellRendererParams): void {
    this.user = params.data ?? null;
    this.onRefreshCallback = params.onRefresh;
    this.isRefreshing.set(this.user ? params.isRefreshing(this.user.id) : false);
  }
}
