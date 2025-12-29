import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import { Icon, IconCode } from 'app/components/icon/icon';
import { NavigationRouteManagementViewModel } from '../../viewmodels';

@Component({
  selector: 'app-navigation-route-list',
  imports: [Card, Icon],
  template: `
    <section id="routes-section">
      <div class="mb-6 flex items-center justify-between">
        <div class="flex items-center gap-2">
          <div class="rounded-lg bg-primary/10 p-2 text-primary">
            <app-icon iconCode="navigation" />
          </div>
          <h2 class="text-xl font-bold">Navigation Routes</h2>
          <span class="badge badge-outline opacity-50">{{ filteredRoutes().length }}</span>
        </div>
      </div>

      <div class="grid grid-cols-1 gap-6 xl:grid-cols-2">
        @for (route of filteredRoutes(); track route.id) {
          <app-card
            [hoverable]="false"
            [classes]="
              'group relative overflow-hidden transition-all duration-300 hover:border-primary/20 hover:shadow-xl'
            ">
            <div
              class="absolute -top-12 -right-12 h-32 w-32 rounded-full bg-primary/5 blur-3xl transition-all group-hover:bg-primary/10"></div>

            <div class="relative flex items-start justify-between">
              <div class="flex items-center gap-4">
                <div
                  class="flex h-12 w-12 items-center justify-center rounded-xl bg-gradient-to-br from-base-200 to-base-300 text-base-content/70 shadow-inner transition-all duration-300 group-hover:from-primary/20 group-hover:to-primary/5 group-hover:text-primary group-hover:shadow-primary/20">
                  @if (route.iconCode) {
                    <app-icon [iconCode]="getIconCode(route.iconCode)" />
                  } @else {
                    <app-icon iconCode="link" />
                  }
                </div>
                <div>
                  <h3 class="flex items-center gap-2 text-lg font-bold tracking-tight">
                    {{ route.name }}
                    @if (route.isBeta) {
                      <span
                        class="badge border-0 bg-gradient-to-r from-primary to-secondary badge-sm text-[10px] font-bold text-primary-content uppercase shadow-sm badge-primary"
                        >Beta</span
                      >
                    }
                    @if (!route.isEnabled) {
                      <span
                        class="badge border-0 badge-sm text-[10px] font-bold uppercase shadow-sm badge-warning"
                        >Disabled</span
                      >
                    }
                  </h3>
                  @if (route.description) {
                    <p class="line-clamp-1 text-sm opacity-60">{{ route.description }}</p>
                  }
                </div>
              </div>
              <div
                class="flex gap-1 opacity-0 transition-opacity duration-200 group-hover:opacity-100">
                <button
                  class="btn btn-circle btn-ghost btn-sm hover:bg-base-content/10"
                  (click)="edit.emit(route)"
                  title="Edit Route">
                  <app-icon iconCode="edit" class="text-lg" />
                </button>
                <button
                  class="btn btn-circle text-error btn-ghost btn-sm hover:bg-error/10"
                  (click)="delete.emit(route)"
                  title="Delete Route">
                  <app-icon iconCode="delete" class="text-lg" />
                </button>
              </div>
            </div>

            <div class="mt-4 grid grid-cols-2 gap-4 text-sm">
              <div class="space-y-1.5">
                <p class="text-[10px] font-bold tracking-wider uppercase opacity-40">Route Code</p>
                <code
                  class="inline-block rounded-md border border-base-content/5 bg-base-200/50 px-2 py-1 font-mono text-xs font-medium text-primary">
                  {{ route.routeCode }}
                </code>
              </div>
              <div class="space-y-1.5">
                <p class="text-[10px] font-bold tracking-wider uppercase opacity-40">
                  Linked Module
                </p>
                @if (route.moduleCode) {
                  <span
                    class="badge gap-1 badge-ghost border-base-content/10 bg-base-100 font-medium">
                    <div class="h-1.5 w-1.5 rounded-full bg-success"></div>
                    {{ getModuleName(route.moduleCode) }}
                  </span>
                } @else {
                  <span class="text-xs italic opacity-40">Global</span>
                }
              </div>
            </div>

            @if (route.externalURI) {
              <div
                class="mt-4 flex items-center gap-2 overflow-hidden rounded-lg bg-base-200/30 p-2 transition-colors hover:bg-base-200/50">
                <app-icon iconCode="open_in_new" class="text-xs opacity-40" />
                <a
                  [href]="route.externalURI"
                  target="_blank"
                  class="hover:text-primary-focus link truncate text-xs font-medium link-primary">
                  {{ route.externalURI }}
                </a>
              </div>
            }
          </app-card>
        } @empty {
          <div
            class="col-span-full rounded-3xl border-2 border-dashed border-base-300 py-12 text-center opacity-40">
            <app-icon iconCode="search_off" class="mb-2 text-4xl" />
            <p>No routes found matching your criteria.</p>
          </div>
        }
      </div>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavigationRouteListComponent {
  routes = input.required<NavigationRouteManagementViewModel[]>();
  filterText = input('');
  moduleNameMap = input.required<Map<string, string>>();

  edit = output<NavigationRouteManagementViewModel>();
  delete = output<NavigationRouteManagementViewModel>();

  protected readonly filteredRoutes = computed(() => {
    const filter = this.filterText().toLowerCase().trim();
    if (!filter) return this.routes();
    return this.routes().filter(
      (r) =>
        r.name.toLowerCase().includes(filter) ||
        r.routeCode.toLowerCase().includes(filter) ||
        (r.description && r.description.toLowerCase().includes(filter)),
    );
  });

  getModuleName(moduleCode: string): string {
    return this.moduleNameMap().get(moduleCode) ?? moduleCode;
  }

  getIconCode(iconCode: string): IconCode {
    return iconCode as IconCode;
  }
}
