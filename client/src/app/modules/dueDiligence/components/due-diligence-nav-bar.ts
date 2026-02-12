import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-due-diligence-nav-bar',
  imports: [Button, NavBar, NavBarItemInternalLink, RouterLink],
  template: `
    <app-nav-bar pageTitle="Due Diligence">
      <app-nav-bar-item-internal-link [routerLink]="['/due-diligence']">
        Home
      </app-nav-bar-item-internal-link>
      <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/admin']">
        Admin
      </app-nav-bar-item-internal-link>

      @if (showRefresh()) {
        <app-button
          icon="refresh"
          text="Refresh"
          color="Secondary"
          size="Small"
          [loading]="isLoading()"
          (click)="refresh.emit()" />
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceNavBar {
  readonly isLoading = input(false);
  readonly showRefresh = input(true);
  readonly refresh = output();
}
