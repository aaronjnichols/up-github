import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-esg-dashboard-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  template: `
    <app-nav-bar
      pageTitle="Corporate Sustainability Dashboard"
      [showFeedback]="true"
      [showHelp]="true"
      (helpRequested)="helpRequested.emit()">
      <app-nav-bar-item-internal-link [routerLink]="'/corporate-sustainability-dashboard'">
        Home
      </app-nav-bar-item-internal-link>
      @if (isAdmin()) {
        <app-nav-bar-item-internal-link [routerLink]="'/corporate-sustainability-dashboard/admin'">
          Admin
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EsgDashboardNavBar {
  isAdmin = input.required<boolean>();

  /** Emitted when the user selects the Help action from the dashboard navigation bar. */
  helpRequested = output<void>();
}
