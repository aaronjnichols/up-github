import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { Observable } from 'rxjs';
import { NavigationRouteListComponent } from '../components/route-list/route-list';
import { NavigationRouteModalComponent } from '../components/route-modal/route-modal';
import { ModuleSecurityListComponent } from '../components/security-list/security-list';
import { ModuleSecurityModalComponent } from '../components/security-modal/security-modal';
import {
  AvailableModule,
  ModuleSecurityGroupSubmission,
  ModuleSecurityGroupViewModel,
  ModuleSecurityService,
} from '../services/module-security.service';
import { NavigationRoutesService } from '../services/navigation-routes.service';
import { NavigationRouteManagementViewModel, NavigationRouteSubmission } from '../viewmodels';

@Component({
  selector: 'app-navigation-routes',
  imports: [
    Button,
    Modal,
    NavBar,
    PageComponent,
    NavigationRouteListComponent,
    ModuleSecurityListComponent,
    NavigationRouteModalComponent,
    ModuleSecurityModalComponent,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar pageTitle="Module Management">
          <app-button
            icon="add"
            text="New Route"
            color="Primary"
            size="Small"
            (click)="openRouteModal()" />
          <app-button
            icon="security"
            text="New Security Group"
            color="Secondary"
            size="Small"
            (click)="openGroupModal()" />
        </app-nav-bar>
      </ng-template>

      <div class="flex h-full flex-col">
        <div
          class="sticky top-0 z-10 border-b border-base-300 bg-base-100/80 px-6 py-4 backdrop-blur-md">
          <div class="max-w-xl">
            <input
              type="text"
              class="input-bordered input w-full bg-base-200/50 transition-all duration-200 focus:bg-base-100 focus:shadow-sm"
              [value]="filterText()"
              (input)="filterText.set($any($event.target).value)"
              placeholder="Search routes, modules, or security groups..." />
          </div>
        </div>

        <div class="flex flex-1 flex-col space-y-12 overflow-y-auto p-6">
          <app-navigation-route-list
            [routes]="routes()"
            [filterText]="filterText()"
            [moduleNameMap]="moduleNameMap"
            (edit)="editRoute($event)"
            (delete)="confirmDeleteRoute($event)" />

          <app-module-security-list
            [securityGroups]="securityGroups()"
            [filterText]="filterText()"
            [moduleNameMap]="moduleNameMap"
            (edit)="editGroup($event)"
            (delete)="confirmDeleteGroup($event)" />
        </div>
      </div>

      <app-navigation-route-modal
        [(visible)]="showRouteModal"
        [route]="selectedRoute()"
        [availableModules]="availableModules()"
        [securityGroups]="securityGroups()"
        [isSubmitting]="isSubmitting()"
        (save)="onRouteSubmit($event)"
        (addGroup)="openGroupModalFromRoute($event)"
        (editGroup)="editGroup($event)"
        (deleteGroup)="confirmDeleteGroup($event)" />

      <app-module-security-modal
        [(visible)]="showGroupModal"
        [group]="selectedGroup()"
        [availableModules]="availableModules()"
        [isSubmitting]="isSubmitting()"
        [preselectedModuleCode]="preselectedModuleCode()"
        (save)="onGroupSubmit($event)" />

      <app-modal [(visible)]="showDeleteModal" [title]="'Confirm Delete'">
        <div class="flex flex-col gap-4">
          @if (itemToDeleteType() === 'route') {
            <p>
              Are you sure you want to delete the route <strong>{{ routeToDelete()?.name }}</strong
              >?
            </p>
          } @else {
            <p>
              Are you sure you want to delete the security group for
              <strong>{{ groupToDelete()?.moduleCode }} - {{ groupToDelete()?.roleType }}</strong
              >?
            </p>
          }
          <p class="text-sm opacity-70">This action cannot be undone.</p>
          <div class="flex justify-end gap-2">
            <app-button text="Cancel" color="Ghost" (click)="showDeleteModal.set(false)" />
            <app-button
              text="Delete"
              color="Error"
              [loading]="isDeleting()"
              (click)="deleteItem()" />
          </div>
        </div>
      </app-modal>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavigationRoutesIndex implements OnInit {
  private readonly navigationRoutesService = inject(NavigationRoutesService);
  private readonly moduleSecurityService = inject(ModuleSecurityService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  readonly filterText = signal('');

  readonly routes = signal<NavigationRouteManagementViewModel[]>([]);
  readonly securityGroups = signal<ModuleSecurityGroupViewModel[]>([]);
  readonly availableModules = signal<AvailableModule[]>([]);

  readonly showRouteModal = signal(false);
  readonly showGroupModal = signal(false);
  readonly showDeleteModal = signal(false);
  readonly isSubmitting = signal(false);
  readonly isDeleting = signal(false);

  readonly selectedRoute = signal<NavigationRouteManagementViewModel | null>(null);
  readonly selectedGroup = signal<ModuleSecurityGroupViewModel | null>(null);
  readonly preselectedModuleCode = signal<string | null>(null);

  readonly itemToDeleteType = signal<'route' | 'group'>('route');
  readonly routeToDelete = signal<NavigationRouteManagementViewModel | null>(null);
  readonly groupToDelete = signal<ModuleSecurityGroupViewModel | null>(null);

  readonly moduleNameMap = new Map<string, string>();

  ngOnInit() {
    this.telemetryContextService.recordAction('submit', 'Loaded Navigation Routes Management View');
    this.loadRoutes();
    this.loadSecurityGroups();
    this.loadModules();
  }

  loadRoutes() {
    this.telemetryContextService.recordAction('submit', 'Loaded Navigation Routes');
    this.navigationRoutesService.getNavigationRoutes().subscribe((routes) => {
      this.routes.set(routes.sort((a, b) => a.name.localeCompare(b.name)));
    });
  }

  loadSecurityGroups() {
    this.telemetryContextService.recordAction('submit', 'Loaded Module Security Groups');
    this.moduleSecurityService.getModuleSecurityGroups().subscribe((groups) => {
      this.securityGroups.set(groups.sort((a, b) => a.moduleCode.localeCompare(b.moduleCode)));
    });
  }

  loadModules() {
    this.telemetryContextService.recordAction('submit', 'Loaded Available Navigation Modules');
    this.moduleSecurityService.getAvailableModules().subscribe((modules) => {
      this.availableModules.set(modules);
      modules.forEach((m) => this.moduleNameMap.set(m.moduleCode, m.name));
    });
  }

  openRouteModal() {
    this.selectedRoute.set(null);
    this.showRouteModal.set(true);
  }

  editRoute(route: NavigationRouteManagementViewModel) {
    this.selectedRoute.set(route);
    this.showRouteModal.set(true);
  }

  onRouteSubmit(submission: NavigationRouteSubmission) {
    this.telemetryContextService.setOperationContext(
      this.selectedRoute() ? 'NavigationRoutes.Route.Update' : 'NavigationRoutes.Route.Create',
      'navigation-routes',
    );
    this.telemetryContextService.recordAction(
      'save',
      this.selectedRoute() ? 'Updated Navigation Route' : 'Created Navigation Route',
    );
    this.isSubmitting.set(true);
    const request = (
      this.selectedRoute()
        ? this.navigationRoutesService.updateNavigationRoute(this.selectedRoute()!.id, submission)
        : this.navigationRoutesService.addNavigationRoute(submission)
    ) as Observable<void>;

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.showRouteModal.set(false);
        this.loadRoutes();
      },
      error: (err: unknown) => {
        this.isSubmitting.set(false);
        console.error('Error saving route:', err);
      },
    });
  }

  openGroupModal() {
    this.selectedGroup.set(null);
    this.preselectedModuleCode.set(null);
    this.showGroupModal.set(true);
  }

  openGroupModalFromRoute(moduleCode: string) {
    this.selectedGroup.set(null);
    this.preselectedModuleCode.set(moduleCode);
    this.showGroupModal.set(true);
  }

  editGroup(group: ModuleSecurityGroupViewModel) {
    this.selectedGroup.set(group);
    this.preselectedModuleCode.set(null);
    this.showGroupModal.set(true);
  }

  onGroupSubmit(submission: ModuleSecurityGroupSubmission) {
    this.telemetryContextService.setOperationContext(
      this.selectedGroup()
        ? 'NavigationRoutes.SecurityGroup.Update'
        : 'NavigationRoutes.SecurityGroup.Create',
      'navigation-routes',
    );
    this.telemetryContextService.recordAction(
      'save',
      this.selectedGroup() ? 'Updated Module Security Group' : 'Created Module Security Group',
    );
    this.isSubmitting.set(true);
    const request = (
      this.selectedGroup()
        ? this.moduleSecurityService.updateModuleSecurityGroup(this.selectedGroup()!.id, submission)
        : this.moduleSecurityService.createModuleSecurityGroup(submission)
    ) as Observable<void>;

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.showGroupModal.set(false);
        this.loadSecurityGroups();
      },
      error: (err: unknown) => {
        this.isSubmitting.set(false);
        console.error('Error saving security group:', err);
      },
    });
  }

  confirmDeleteRoute(route: NavigationRouteManagementViewModel) {
    this.itemToDeleteType.set('route');
    this.routeToDelete.set(route);
    this.showDeleteModal.set(true);
  }

  confirmDeleteGroup(group: ModuleSecurityGroupViewModel) {
    this.itemToDeleteType.set('group');
    this.groupToDelete.set(group);
    this.showDeleteModal.set(true);
  }

  deleteItem() {
    this.isDeleting.set(true);
    if (this.itemToDeleteType() === 'route') {
      this.telemetryContextService.setOperationContext(
        'NavigationRoutes.Route.Delete',
        'navigation-routes',
      );
      this.telemetryContextService.recordAction('submit', 'Deleted Navigation Route');
      const route = this.routeToDelete();
      if (route) {
        this.navigationRoutesService.removeNavigationRoute(route.id).subscribe({
          next: () => {
            this.isDeleting.set(false);
            this.showDeleteModal.set(false);
            this.loadRoutes();
          },
          error: (err: unknown) => {
            this.isDeleting.set(false);
            console.error('Error deleting route:', err);
          },
        });
      }
    } else {
      this.telemetryContextService.setOperationContext(
        'NavigationRoutes.SecurityGroup.Delete',
        'navigation-routes',
      );
      this.telemetryContextService.recordAction('submit', 'Deleted Module Security Group');
      const group = this.groupToDelete();
      if (group) {
        this.moduleSecurityService.deleteModuleSecurityGroup(group.id).subscribe({
          next: () => {
            this.isDeleting.set(false);
            this.showDeleteModal.set(false);
            this.loadSecurityGroups();
          },
          error: (err: unknown) => {
            this.isDeleting.set(false);
            console.error('Error deleting security group:', err);
          },
        });
      }
    }
  }
}
