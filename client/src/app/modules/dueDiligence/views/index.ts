import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';

@Component({
  selector: 'app-due-diligence',
  imports: [Button, NavBar, NavBarItemInternalLink, PageComponent, RouterLink],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar pageTitle="Due Diligence">
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence']"
            >Home</app-nav-bar-item-internal-link
          >
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/admin']"
            >Admin</app-nav-bar-item-internal-link
          >
        </app-nav-bar>
      </ng-template>

      <div class="flex h-full flex-col gap-4 overflow-y-auto p-6">
        <div class="text-lg font-semibold">Welcome to DD</div>
        <div class="text-sm opacity-80">Use the Admin page to manage Due Diligence services.</div>
        <div>
          <a class="link" [routerLink]="['/due-diligence/admin']">Go to Admin</a>
        </div>
      </div>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceIndex {}
