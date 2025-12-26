import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-pto-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-nav-bar
      [pageTitle]="'Employee PTO'"
      [showFeedback]="false"
      [showHelp]="true"
      (helpRequested)="startTour.emit()">
      <app-nav-bar-item-internal-link [routerLink]="'/pto'">
        Dashboard
      </app-nav-bar-item-internal-link>
      <app-nav-bar-item-internal-link [routerLink]="'/pto/calendar'">
        Calendar
      </app-nav-bar-item-internal-link>
    </app-nav-bar>
  `,
})
export class PtoNavBar {
  startTour = output();
}
