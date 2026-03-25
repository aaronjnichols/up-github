import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { PageComponent } from 'app/components/page/page';
import { DueDiligenceNavBar } from 'app/modules/dueDiligence/components/due-diligence-nav-bar';
import { filter, map } from 'rxjs';

@Component({
  selector: 'app-due-diligence',
  imports: [DueDiligenceNavBar, PageComponent, RouterOutlet],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-due-diligence-nav-bar [requestId]="activeRequestId()" />
      </ng-template>

      <router-outlet />
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceIndex {
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly router = inject(Router);

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  protected readonly activeRequestId = computed(() => {
    this.currentUrl();

    let currentRoute: ActivatedRoute | null = this.activatedRoute;
    while (currentRoute?.firstChild) {
      currentRoute = currentRoute.firstChild;
    }

    const rawId = currentRoute?.snapshot.paramMap.get('id');
    return rawId ? Number(rawId) : null;
  });
}
