import { computed, inject, Injectable, Signal, signal } from '@angular/core';
import { CacheKeys, CacheService } from 'app/services/cache/cache-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { map, Observable, of } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class NavigationService {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly cacheService = inject(CacheService);
  navItems = signal<NavigationRouteViewModel[]>([]);

  navItemPairs: Signal<Map<string, string>> = computed(() => {
    const map = new Map<string, string>();
    for (const navItem of this.navItems()) {
      map.set(navItem.routeCode, `/${navItem.routeCode}`);
    }
    return map;
  });

  getNavItems(): Observable<NavigationRouteViewModel[]> {
    if (this.navItems().length > 0) {
      return of(this.navItems());
    }

    const cachedNavItems = this.cacheService.retrieve<NavigationRouteViewModel[]>(
      CacheKeys.NavbarItems,
    );
    if (cachedNavItems && cachedNavItems.length > 0) {
      this.navItems.set(cachedNavItems);
      this.refreshNavItemsInBackground();
      return of(cachedNavItems);
    }

    return this.currentUserService
      .getUserNav()
      .pipe(map((nav) => this.updateNavItems(nav.navItems)));
  }

  private updateNavItems(navItems: NavigationRouteViewModel[]): NavigationRouteViewModel[] {
    const cleanNavItems = navItems.filter((item) => item.routeCode !== 'feedback');
    this.navItems.set(cleanNavItems);
    this.cacheService.store(CacheKeys.NavbarItems, cleanNavItems);
    return cleanNavItems;
  }

  private refreshNavItemsInBackground(): void {
    this.currentUserService.getUserNav().subscribe((nav) => {
      this.updateNavItems(nav.navItems);
    });
  }

  lookUpURL(routeCode: string): string {
    return this.navItems().find((x) => x.routeCode === routeCode)!.externalURI;
  }

  lookUpRoute(routeCode: string): string {
    return this.navItemPairs().get(routeCode)!;
  }
}
