import { Component, inject, input } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-nav-bar-item-external-link',
  imports: [Icon],
  template: `
    <a
      class="flex text-base-content font-semibold opacity-60 hover:underline px-2 py-1"
      [href]="externalLink()"
      [attr.title]="title()"
      target="_blank"
      rel="noopener noreferrer"
    >
      <ng-content />
      <app-icon iconCode="open_in_new" [class]="'ml-1 !text-xs'" />
    </a>
  `,
})
export class NavBarItemExternalLink {
  private readonly navBar = inject(NavBar, { optional: false, host: true });

  /* The external url */
  externalLink = input<string>('');

  /* The text to use for the title attribute */
  title = input<string>('');
}
