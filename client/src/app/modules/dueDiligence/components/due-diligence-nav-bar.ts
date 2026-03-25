import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-due-diligence-nav-bar',
  imports: [NavBar, NavBarItemInternalLink, RouterLink],
  template: `
    <app-nav-bar pageTitle="Due Diligence">
      <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/new']">
        New Request
      </app-nav-bar-item-internal-link>
      <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/history']">
        Request History
      </app-nav-bar-item-internal-link>
      <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/admin']">
        Admin
      </app-nav-bar-item-internal-link>
      @if (requestId()) {
        <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/requests', requestId()]">
          Request #{{ requestId() }}
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceNavBar {
  readonly requestId = input<number | null>(null);
}
