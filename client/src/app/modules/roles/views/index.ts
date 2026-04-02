import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { Observable } from 'rxjs';
import { RolesService } from '../services/roles.service';
import { RoleViewModel } from '../viewmodels';

@Component({
  selector: 'app-roles',
  imports: [
    NavBar,
    PageComponent,
    Button,
    Card,
    Modal,
    ReactiveFormsModule,
    InputText,
    Checkbox,
    Icon,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar [pageTitle]="'Roles'" />
      </ng-template>

      <div class="flex flex-col gap-4">
        @for (role of roles(); track role.id) {
          <app-card>
            <div class="flex items-start justify-between">
              <h2 class="card-title text-primary">{{ role.name }}</h2>
              <div class="flex gap-1">
                <button
                  class="btn btn-circle btn-ghost btn-sm"
                  (click)="editRole(role)"
                  title="Edit Role">
                  <app-icon iconCode="edit" />
                </button>
                <button
                  class="btn btn-circle text-error btn-ghost btn-sm"
                  (click)="confirmDelete(role)"
                  title="Delete Role">
                  <app-icon iconCode="delete" />
                </button>
              </div>
            </div>

            <div class="mt-2">
              <h3 class="mb-1 text-sm font-semibold opacity-70">Navigation Routes</h3>
              <div class="flex flex-wrap gap-3">
                @for (route of role.navigationRoutes; track route.id) {
                  <div class="badge gap-2 badge-ghost px-3 py-3">
                    {{ route.name }}
                    @if (route.isBeta) {
                      <span class="badge badge-xs opacity-80 badge-primary">Beta</span>
                    }
                  </div>
                } @empty {
                  <span class="text-xs italic opacity-50">No routes assigned</span>
                }
              </div>
            </div>
          </app-card>
        }
      </div>

      <app-button [fab]="true" icon="add" text="Add Role" color="Primary" (click)="addRole()" />

      <app-modal
        [(visible)]="showAddModal"
        [title]="selectedRoleId() ? 'Edit Role' : 'Add New Role'"
        (closed)="resetForm()">
        <form
          id="roleForm"
          #roleFormRef="ngForm"
          [formGroup]="roleForm"
          (ngSubmit)="onSubmit()"
          class="flex flex-col gap-4">
          <app-input-text label="Role Name" formControlName="name" placeholder="Enter role name" />

          <div class="flex flex-col gap-2">
            <span class="font-semibold">Navigation Routes</span>
            <div
              class="grid max-h-60 grid-cols-2 gap-2 overflow-y-auto rounded-md border border-base-300 bg-base-100 p-2">
              @for (route of navigationRoutes(); track route.id) {
                <div class="flex items-center gap-2">
                  <app-checkbox
                    [label]="route.name"
                    [checked]="isRouteSelected(route.id)"
                    (checkedChange)="toggleRoute(route.id)" />
                  @if (route.isBeta) {
                    <span class="badge badge-xs opacity-80 badge-primary">Beta</span>
                  }
                </div>
              }
            </div>
          </div>

          <ng-template #footer>
            <div class="flex justify-end gap-2">
              <app-button text="Cancel" color="Ghost" (click)="showAddModal.set(false)" />
              <app-button
                type="submit"
                form="roleForm"
                [text]="selectedRoleId() ? 'Update Role' : 'Create Role'"
                color="Primary"
                [disabled]="roleForm.invalid || isSubmitting()" />
            </div>
          </ng-template>
        </form>
      </app-modal>

      <app-modal [(visible)]="showDeleteModal" title="Confirm Delete">
        <div class="flex flex-col gap-4">
          <p>
            Are you sure you want to delete the role <strong>{{ roleToDelete()?.name }}</strong
            >?
          </p>
          <ng-template #footer>
            <div class="flex justify-end gap-2">
              <app-button text="Cancel" color="Ghost" (click)="showDeleteModal.set(false)" />
              <app-button
                text="Delete"
                color="Error"
                [loading]="isDeleting()"
                (click)="deleteRole()" />
            </div>
          </ng-template>
        </div>
      </app-modal>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RolesIndex implements OnInit {
  private readonly rolesService = inject(RolesService);
  private readonly fb = inject(FormBuilder);
  private readonly telemetryContextService = inject(TelemetryContextService);

  roles = signal<RoleViewModel[]>([]);
  navigationRoutes = signal<NavigationRouteViewModel[]>([]);
  showAddModal = signal(false);
  isSubmitting = signal(false);
  selectedRoleId = signal<number | null>(null);

  showDeleteModal = signal(false);
  isDeleting = signal(false);
  roleToDelete = signal<RoleViewModel | null>(null);

  roleForm = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(3)]],
    navigationRouteIds: [[] as number[]],
  });

  ngOnInit() {
    this.telemetryContextService.recordAction('submit', 'Loaded Roles Management View');
    this.loadRoles();
    this.loadNavigationRoutes();
  }

  loadRoles() {
    this.telemetryContextService.recordAction('submit', 'Loaded Roles');
    this.rolesService.getRoles().subscribe((roles) => {
      const sortedRoles = roles.sort((a, b) => a.name.localeCompare(b.name));
      sortedRoles.forEach((role) => {
        role.navigationRoutes.sort((a, b) => a.name.localeCompare(b.name));
      });
      this.roles.set(sortedRoles);
    });
  }

  loadNavigationRoutes() {
    this.telemetryContextService.recordAction('submit', 'Loaded Role Navigation Routes');
    this.rolesService.getNavigationRoutes().subscribe((routes) => {
      this.navigationRoutes.set(routes.sort((a, b) => a.name.localeCompare(b.name)));
    });
  }

  isRouteSelected(id: number): boolean {
    const selectedIds = this.roleForm.get('navigationRouteIds')?.value ?? [];
    return selectedIds.includes(id);
  }

  toggleRoute(id: number) {
    this.telemetryContextService.recordAction('apply-filter', 'Updated Role Route Selection');
    const control = this.roleForm.get('navigationRouteIds');
    const currentIds = control?.value ?? [];
    if (currentIds.includes(id)) {
      control?.setValue(currentIds.filter((i) => i !== id));
    } else {
      control?.setValue([...currentIds, id]);
    }
  }

  editRole(role: RoleViewModel) {
    this.selectedRoleId.set(role.id);
    this.roleForm.patchValue({
      name: role.name,
      navigationRouteIds: role.navigationRoutes.map((r) => r.id),
    });
    this.showAddModal.set(true);
  }

  resetForm() {
    this.selectedRoleId.set(null);
    this.roleForm.reset({
      name: '',
      navigationRouteIds: [],
    });
  }

  onSubmit() {
    if (this.roleForm.valid) {
      this.telemetryContextService.setOperationContext(
        this.selectedRoleId() ? 'Roles.Role.Update' : 'Roles.Role.Create',
        'roles',
      );
      this.telemetryContextService.recordAction(
        'save',
        this.selectedRoleId() ? 'Updated Role' : 'Created Role',
      );
      this.isSubmitting.set(true);
      const formValue = this.roleForm.value;
      const submission = {
        name: formValue.name!,
        navigationRouteIds: formValue.navigationRouteIds!,
      };

      const request: Observable<unknown> = this.selectedRoleId()
        ? this.rolesService.updateRole(this.selectedRoleId()!, submission)
        : this.rolesService.addRole(submission);

      request.subscribe({
        next: () => {
          this.isSubmitting.set(false);
          this.showAddModal.set(false);
          this.loadRoles();
        },
        error: (err: unknown) => {
          this.isSubmitting.set(false);
          console.error('Error saving role:', err);
        },
      });
    }
  }

  addRole() {
    this.showAddModal.set(true);
  }

  confirmDelete(role: RoleViewModel) {
    this.roleToDelete.set(role);
    this.showDeleteModal.set(true);
  }

  deleteRole() {
    const role = this.roleToDelete();
    if (role) {
      this.telemetryContextService.setOperationContext('Roles.Role.Delete', 'roles');
      this.telemetryContextService.recordAction('submit', 'Deleted Role');
      this.isDeleting.set(true);
      this.rolesService.removeRole(role.id).subscribe({
        next: () => {
          this.isDeleting.set(false);
          this.showDeleteModal.set(false);
          this.loadRoles();
        },
        error: (err: unknown) => {
          this.isDeleting.set(false);
          console.error('Error deleting role:', err);
        },
      });
    }
  }
}
