import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-support-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-nav-bar
      pageTitle="Support Center"
      [showFeedback]="false"
      [showHelp]="false"
      (helpRequested)="helpRequested.emit()">
      <app-nav-bar-item-internal-link [routerLink]="'/support'" title="Home">
        Home
      </app-nav-bar-item-internal-link>

      @if (isAdmin()) {
        <app-nav-bar-item-internal-link
          [routerLink]="'/support/admin/mappings'"
          title="Error Code Mappings">
          Error Code Mappings
        </app-nav-bar-item-internal-link>
        <app-nav-bar-item-internal-link
          [routerLink]="'/support/admin'"
          title="App Health Dashboard">
          App Health Dashboard
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
})
export class SupportNavBar {
  readonly isAdmin = input<boolean>(false);
  readonly helpRequested = output<void>();
}
