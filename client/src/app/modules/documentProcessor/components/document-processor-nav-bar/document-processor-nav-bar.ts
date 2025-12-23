import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-document-processor-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  template: `
    <app-nav-bar pageTitle="Document Search" [showFeedback]="false" [showHelp]="false">
      <app-nav-bar-item-internal-link [routerLink]="'/document-processor'">
        Home
      </app-nav-bar-item-internal-link>
      @if (isAdmin()) {
        <app-nav-bar-item-internal-link [routerLink]="'/document-processor/admin'">
          Admin
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentProcessorNavBar {
  isAdmin = input.required<boolean>();
}
