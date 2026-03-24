import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-title-research-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  template: `
    <app-nav-bar pageTitle="Title Research">
      <app-nav-bar-item-internal-link [routerLink]="['/title-research/new']">
        New Request
      </app-nav-bar-item-internal-link>
      <app-nav-bar-item-internal-link [routerLink]="['/title-research/history']">
        Request History
      </app-nav-bar-item-internal-link>
      @if (isAdmin()) {
        <app-nav-bar-item-internal-link [routerLink]="['/title-research/admin']">
          Admin
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchNavBar {
  readonly isAdmin = input(false);
}
