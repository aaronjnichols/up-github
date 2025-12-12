import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { NavBarItemInternalLink } from '../../../components/nav-bar/internal-link/internal-link';
import { NavBar } from '../../../components/nav-bar/nav-bar';

@Component({
  selector: 'app-project-folder-creator-nav-bar',
  imports: [NavBar, NavBarItemInternalLink],
  template: `
    <app-nav-bar
      pageTitle="Project Folder Creator"
      [showHelp]="true"
      (helpRequested)="helpRequested.emit()"
    >
      <app-nav-bar-item-internal-link [routerLink]="'/project-folder-creator'">
        Home
      </app-nav-bar-item-internal-link>
      @if (isAdmin()) {
        <app-nav-bar-item-internal-link
          id="project-folder-creator-admin-nav-link"
          [routerLink]="'/project-folder-creator/admin'"
        >
          Admin
        </app-nav-bar-item-internal-link>
      }
    </app-nav-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectFolderCreatorNavBar {
  isAdmin = input.required<boolean>();

  helpRequested = output<void>();
}
