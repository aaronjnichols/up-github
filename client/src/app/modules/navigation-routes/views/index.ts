import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { Icon, IconCode } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Observable } from 'rxjs';
import { NavigationRoutesService } from '../services/navigation-routes.service';
import { NavigationRouteManagementViewModel } from '../viewmodels';

@Component({
  selector: 'app-navigation-routes',
  imports: [NavBar, PageComponent, Button, Modal, ReactiveFormsModule, InputText, Checkbox, Icon],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar [pageTitle]="'Navigation Routes'" [showFeedback]="false" />
      </ng-template>

      <div class="sticky top-0 z-10 bg-base-100 px-4">
        <div class="card bg-base-100 shadow">
          <div class="card-body p-4">
            <input
              type="text"
              class="input-bordered input w-full"
              [value]="filterText()"
              (input)="filterText.set($any($event.target).value)"
              placeholder="Filter routes by name, code, or description..." />
          </div>
        </div>
      </div>

      <div class="flex flex-col gap-4 p-4">
        @for (route of filteredRoutes(); track route.id) {
          <div class="card border border-base-300 bg-base-100 shadow-xl">
            <div class="card-body p-4">
              <div class="flex items-start justify-between">
                <div class="flex items-center gap-3">
                  @if (route.iconCode) {
                    <app-icon [iconCode]="getIconCode(route.iconCode)" class="text-primary" />
                  }
                  <div>
                    <h2 class="card-title text-primary">
                      {{ route.name }}
                      @if (route.isBeta) {
                        <span class="badge badge-sm badge-primary">Beta</span>
                      }
                      @if (!route.isEnabled) {
                        <span class="badge badge-sm badge-warning">Disabled</span>
                      }
                    </h2>
                    @if (route.description) {
                      <p class="text-sm opacity-70">{{ route.description }}</p>
                    }
                  </div>
                </div>
                <div class="flex gap-1">
                  <button
                    class="btn btn-circle btn-ghost btn-sm"
                    (click)="editRoute(route)"
                    title="Edit Route">
                    <app-icon iconCode="edit" />
                  </button>
                  <button
                    class="btn btn-circle text-error btn-ghost btn-sm"
                    (click)="confirmDelete(route)"
                    title="Delete Route">
                    <app-icon iconCode="delete" />
                  </button>
                </div>
              </div>

              <div class="mt-2 flex flex-col gap-1">
                <div>
                  <span class="text-xs font-semibold opacity-70">Route Code:</span>
                  <span class="ml-2 text-sm">{{ route.routeCode }}</span>
                </div>
                <div>
                  <span class="text-xs font-semibold opacity-70">Security Groups:</span>
                  <span class="ml-2 text-sm">{{ route.securityGroups }}</span>
                </div>
                @if (route.externalURI) {
                  <div>
                    <span class="text-xs font-semibold opacity-70">External URI:</span>
                    <a
                      [href]="route.externalURI"
                      target="_blank"
                      class="ml-2 link text-sm link-primary">
                      {{ route.externalURI }}
                    </a>
                  </div>
                }
              </div>

              <div class="mt-2 flex items-center gap-4 text-xs">
                <div class="flex items-center gap-1">
                  <app-icon
                    [iconCode]="route.openInNewTab ? 'check_circle' : 'cancel'"
                    [class]="route.openInNewTab ? 'text-success' : 'text-error'" />
                  <span>Open in New Tab</span>
                </div>
                <div class="flex items-center gap-1">
                  <app-icon
                    [iconCode]="route.isEnabled ? 'check_circle' : 'cancel'"
                    [class]="route.isEnabled ? 'text-success' : 'text-error'" />
                  <span>Enabled</span>
                </div>
              </div>
            </div>
          </div>
        } @empty {
          <div class="p-8 text-center opacity-50">
            <p>No navigation routes found. Click the button below to add one.</p>
          </div>
        }
      </div>

      <app-button
        [fab]="true"
        icon="add"
        text="Add Route"
        color="Primary"
        (click)="showAddModal.set(true)" />

      <app-modal
        [(visible)]="showAddModal"
        [title]="selectedRouteId() ? 'Edit Navigation Route' : 'Add New Navigation Route'"
        (closed)="resetForm()">
        <form [formGroup]="routeForm" (ngSubmit)="onSubmit()" class="flex flex-col gap-4">
          <div class="grid grid-cols-1 gap-4 md:grid-cols-2">
            <app-input-text
              label="Name"
              formControlName="name"
              placeholder="Enter route name"
              class="md:col-span-2" />

            <app-input-text
              label="Description"
              formControlName="description"
              placeholder="Enter description (optional)"
              class="md:col-span-2" />

            <app-input-text
              label="Route Code"
              formControlName="routeCode"
              placeholder="e.g., roles, projects" />

            <app-input-text
              label="Icon Code"
              formControlName="iconCode"
              placeholder="e.g., dashboard, settings" />

            <app-input-text
              label="External URI"
              formControlName="externalURI"
              placeholder="https://example.com (optional)"
              class="md:col-span-2" />

            <app-input-text
              label="Security Group(s) (separated by | character)"
              formControlName="securityGroups"
              placeholder="e.g., Domain Users"
              class="md:col-span-2" />
          </div>

          <div class="flex flex-wrap gap-4">
            <app-checkbox
              label="Open in New Tab"
              [checked]="routeForm.get('openInNewTab')?.value ?? false"
              (checkedChange)="routeForm.patchValue({ openInNewTab: $event })" />

            <app-checkbox
              label="Enabled"
              [checked]="routeForm.get('isEnabled')?.value ?? false"
              (checkedChange)="routeForm.patchValue({ isEnabled: $event })" />

            <app-checkbox
              label="Beta"
              [checked]="routeForm.get('isBeta')?.value ?? false"
              (checkedChange)="routeForm.patchValue({ isBeta: $event })" />
          </div>

          <div class="mt-4 flex justify-end gap-2">
            <app-button text="Cancel" color="Ghost" (click)="showAddModal.set(false)" />
            <app-button
              type="submit"
              [text]="selectedRouteId() ? 'Update Route' : 'Create Route'"
              color="Primary"
              [disabled]="routeForm.invalid || isSubmitting()" />
          </div>
        </form>
      </app-modal>

      <app-modal [(visible)]="showDeleteModal" title="Confirm Delete">
        <div class="flex flex-col gap-4">
          <p>
            Are you sure you want to delete the route <strong>{{ routeToDelete()?.name }}</strong
            >?
          </p>
          <p class="text-sm opacity-70">This action cannot be undone.</p>
          <div class="flex justify-end gap-2">
            <app-button text="Cancel" color="Ghost" (click)="showDeleteModal.set(false)" />
            <app-button
              text="Delete"
              color="Error"
              [loading]="isDeleting()"
              (click)="deleteRoute()" />
          </div>
        </div>
      </app-modal>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavigationRoutesIndex implements OnInit {
  private readonly navigationRoutesService = inject(NavigationRoutesService);
  private readonly fb = inject(FormBuilder);

  routes = signal<NavigationRouteManagementViewModel[]>([]);
  filterText = signal('');

  filteredRoutes = computed(() => {
    const filter = this.filterText().toLowerCase().trim();
    if (!filter) {
      return this.routes();
    }
    return this.routes().filter(
      (route) =>
        route.name.toLowerCase().includes(filter) ||
        route.routeCode.toLowerCase().includes(filter) ||
        (route.description && route.description.toLowerCase().includes(filter)),
    );
  });

  showAddModal = signal(false);
  isSubmitting = signal(false);
  selectedRouteId = signal<number | null>(null);

  showDeleteModal = signal(false);
  isDeleting = signal(false);
  routeToDelete = signal<NavigationRouteManagementViewModel | null>(null);

  routeForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(500)]],
    routeCode: ['', [Validators.required, Validators.maxLength(100)]],
    iconCode: ['', [Validators.maxLength(50)]],
    externalURI: ['', [Validators.maxLength(200)]],
    securityGroups: ['', [Validators.required, Validators.maxLength(500)]],
    openInNewTab: [false],
    isEnabled: [true],
    isBeta: [false],
  });

  ngOnInit() {
    this.loadRoutes();
  }

  loadRoutes() {
    this.navigationRoutesService.getNavigationRoutes().subscribe((routes) => {
      const sortedRoutes = routes.sort((a, b) => a.name.localeCompare(b.name));
      this.routes.set(sortedRoutes);
    });
  }

  getIconCode(iconCode: string): IconCode {
    return iconCode as IconCode;
  }

  editRoute(route: NavigationRouteManagementViewModel) {
    this.selectedRouteId.set(route.id);
    this.routeForm.patchValue({
      name: route.name,
      description: route.description,
      routeCode: route.routeCode,
      iconCode: route.iconCode,
      externalURI: route.externalURI,
      securityGroups: route.securityGroups,
      openInNewTab: route.openInNewTab,
      isEnabled: route.isEnabled,
      isBeta: route.isBeta,
    });
    this.showAddModal.set(true);
  }

  resetForm() {
    this.selectedRouteId.set(null);
    this.routeForm.reset({
      name: '',
      description: '',
      routeCode: '',
      iconCode: '',
      externalURI: '',
      securityGroups: '',
      openInNewTab: false,
      isEnabled: true,
      isBeta: false,
    });
  }

  onSubmit() {
    if (this.routeForm.valid) {
      this.isSubmitting.set(true);
      const formValue = this.routeForm.value;
      const submission = {
        name: formValue.name!,
        description: formValue.description!,
        routeCode: formValue.routeCode!,
        iconCode: formValue.iconCode!,
        externalURI: formValue.externalURI!,
        securityGroups: formValue.securityGroups!,
        openInNewTab: formValue.openInNewTab!,
        isEnabled: formValue.isEnabled!,
        isBeta: formValue.isBeta!,
      };

      const request: Observable<unknown> = this.selectedRouteId()
        ? this.navigationRoutesService.updateNavigationRoute(this.selectedRouteId()!, submission)
        : this.navigationRoutesService.addNavigationRoute(submission);

      request.subscribe({
        next: () => {
          this.isSubmitting.set(false);
          this.showAddModal.set(false);
          this.loadRoutes();
        },
        error: (err: unknown) => {
          this.isSubmitting.set(false);
          console.error('Error saving route:', err);
        },
      });
    }
  }

  confirmDelete(route: NavigationRouteManagementViewModel) {
    this.routeToDelete.set(route);
    this.showDeleteModal.set(true);
  }

  deleteRoute() {
    const route = this.routeToDelete();
    if (route) {
      this.isDeleting.set(true);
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
  }
}
