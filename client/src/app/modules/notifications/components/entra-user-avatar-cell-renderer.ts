import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Avatar } from 'app/components/avatar/avatar';
import { EntraUserViewModel } from 'app/services/notifications/notification.viewmodel';
import { resolvePhotoUrl } from 'app/utils/photo-utils';
import { environment } from 'environments/environment';

@Component({
  selector: 'app-entra-user-avatar-cell-renderer',
  imports: [Avatar],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[style.position]': "'absolute'",
    '[style.inset]': "'0'",
    '[style.display]': "'flex'",
    '[style.align-items]': "'center'",
    '[style.justify-content]': "'center'",
  },
  template: `
    @if (user(); as currentUser) {
      <app-avatar [photoUrl]="photoUrl()" [displayName]="currentUser.displayName" [size]="32" />
    }
  `,
})
export class EntraUserAvatarCellRenderer implements ICellRendererAngularComp {
  protected readonly user = signal<EntraUserViewModel | null>(null);
  protected readonly photoUrl = computed(() => {
    const user = this.user();
    if (!user) return undefined;
    if (user.photoUrl) {
      return resolvePhotoUrl(user.photoUrl);
    }
    return `${environment.apiUrl}/task-tracker/users/${user.entraId}/photo`;
  });

  agInit(params: ICellRendererParams<EntraUserViewModel>): void {
    this.user.set(params.data ?? null);
  }

  refresh(params: ICellRendererParams<EntraUserViewModel>): boolean {
    this.user.set(params.data ?? null);
    return true;
  }
}
