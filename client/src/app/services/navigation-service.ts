import { inject, Injectable, signal } from '@angular/core';
import { map, Observable, of } from 'rxjs';
import { CurrentUserService } from './current-user/current-user-service';
import { UserNavItemViewModel } from './current-user/viewmodels/user-nav-items-viewmodel';

@Injectable({
  providedIn: 'root',
})
export class NavigationService {
  private readonly currentUserService = inject(CurrentUserService);
  navItems = signal<UserNavItemViewModel[]>([]);
  navItemPairs: Map<string, string> = new Map<string, string>();

  constructor() {
    this.navItemPairs.set('agent', '/agent');
    this.navItemPairs.set('argos', '/argos');
    this.navItemPairs.set('cert', '/cert');
    this.navItemPairs.set('change', '/change');
    this.navItemPairs.set('demo', '/demo');
    this.navItemPairs.set('em', '/em');
    this.navItemPairs.set('empdir', '/empdir');
    this.navItemPairs.set('forecast', '/forecast');
    this.navItemPairs.set('locator', '/locator');
    this.navItemPairs.set('mapper', '/mapper');
    this.navItemPairs.set('pto', '/pto');
    this.navItemPairs.set('pto2', '/pto2');
    this.navItemPairs.set('purchases', '/purchases');
    this.navItemPairs.set('review', '/review');
    this.navItemPairs.set('summary', '/summary');
    this.navItemPairs.set('timesheet', '/timesheet');
    this.navItemPairs.set('vendors', '/vendors');
    this.navItemPairs.set('vision', '/vision');
    this.navItemPairs.set('new-projects', '/new-projects');
  }

  getNavItems(): Observable<UserNavItemViewModel[]> {
    if (this.navItems().length > 0) {
      return of(this.navItems());
    }
    return this.currentUserService.getUserNav().pipe(
      map((nav) => {
        this.navItems.set(nav.navItems);
        return nav.navItems;
      }),
    );
  }

  lookUpURL(routeCode: string): string {
    return this.navItems().find((x) => x.code === routeCode)!.address;
  }

  lookUpRoute(routeCode: string): string {
    return this.navItemPairs.get(routeCode)!;
  }
}
