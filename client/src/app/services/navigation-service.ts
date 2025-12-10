import { computed, inject, Injectable, Signal, signal } from '@angular/core';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { map, Observable, of } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class NavigationService {
  private readonly currentUserService = inject(CurrentUserService);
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
    return this.currentUserService.getUserNav().pipe(
      map((nav) => {
        const cleanNavItems = nav.navItems.filter((item) => item.routeCode !== 'feedback');
        this.navItems.set(cleanNavItems);
        return cleanNavItems;
      }),
    );
  }

  lookUpURL(routeCode: string): string {
    return this.navItems().find((x) => x.routeCode === routeCode)!.externalURI;
  }

  lookUpRoute(routeCode: string): string {
    return this.navItemPairs().get(routeCode)!;
  }
}
