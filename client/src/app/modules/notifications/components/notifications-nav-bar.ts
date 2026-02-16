import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-notifications-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-nav-bar
      [pageTitle]="showAllNotifications() ? 'All Notifications' : 'My Notifications'"
      [showFeedback]="false"
      [showHelp]="false">
      <app-nav-bar-item-internal-link [routerLink]="'/notifications'">
        My Notifications
      </app-nav-bar-item-internal-link>
      @if (isAdmin()) {
        <app-nav-bar-item-internal-link [routerLink]="'/notifications/admin'">
          Admin
        </app-nav-bar-item-internal-link>
        <app-nav-bar-item-internal-link [routerLink]="'/notifications/entra-users'">
          Entra Users
        </app-nav-bar-item-internal-link>
      }
      <ng-content />
    </app-nav-bar>
  `,
})
export class NotificationsNavBar {
  /** Whether the user has admin claims */
  readonly isAdmin = input.required<boolean>();

  /** Whether to show all notifications (admin view) */
  readonly showAllNotifications = input.required<boolean>();
}
