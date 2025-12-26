import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-nav-bar-item-internal-link',
  imports: [RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a
      class="flex px-2 py-1 font-semibold text-base-content opacity-60 hover:underline"
      [routerLink]="routerLink()"
      [routerLinkActive]="'opacity-100'"
      [routerLinkActiveOptions]="{ exact: true }"
      [attr.title]="title()">
      <ng-content />
    </a>
  `,
})
export class NavBarItemInternalLink {
  private readonly navBar = inject(NavBar, { optional: false, host: true });

  /* The route url */
  routerLink = input<string | unknown[] | null>(null);

  /* The text to use for the title attribute */
  title = input<string | null>(null);
}
