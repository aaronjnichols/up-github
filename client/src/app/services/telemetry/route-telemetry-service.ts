import { inject, Injectable } from '@angular/core';
import { ActivatedRouteSnapshot, NavigationEnd, Router } from '@angular/router';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { filter } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class RouteTelemetryService {
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly router = inject(Router);
  private readonly telemetryContextService = inject(TelemetryContextService);

  private initialized = false;

  initialize(): void {
    if (this.initialized) {
      return;
    }

    this.initialized = true;
    this.syncCurrentRoute();
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe(() => this.syncCurrentRoute());
  }

  private normalizeRoute(snapshot: ActivatedRouteSnapshot): string | null {
    const segments: string[] = [];
    let current: ActivatedRouteSnapshot | null = snapshot;

    while (current) {
      const path = current.routeConfig?.path;
      if (path && path !== '**') {
        segments.push(path);
      }

      current = current.firstChild;
    }

    if (segments.length === 0) {
      return null;
    }

    return `/${segments.join('/')}`;
  }

  private syncCurrentRoute(): void {
    const normalizedRoute =
      this.normalizeRoute(this.router.routerState.snapshot.root) ?? window.location.pathname;

    this.telemetryContextService.setRouteContext(normalizedRoute);
    this.applicationInsightsService.trackPageView(normalizedRoute);
  }
}
