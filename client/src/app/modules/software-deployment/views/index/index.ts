import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { Store } from '../../services/store';

@Component({
  selector: 'app-software-deployment-index',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, Icon, NavBar, PageComponent, ReactiveFormsModule],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar pageTitle="Software Deployment" />
      </ng-template>

      <div class="container mx-auto space-y-8 p-6">
        <div class="grid grid-cols-1 gap-8 lg:grid-cols-2">
          <div class="card border border-base-200 bg-base-100 shadow-xl">
            <div class="card-body">
              <h2 class="mb-4 card-title flex items-center gap-2">
                <app-icon iconCode="inventory_2" />
                Step 1: Select Application
              </h2>

              @if (!store.selectedPackage()) {
                <div class="form-control">
                  <input
                    type="text"
                    [formControl]="packageSearchControl"
                    placeholder="Search for an application..."
                    class="input-bordered input w-full" />
                </div>

                <div class="mt-4 max-h-64 overflow-y-auto rounded-lg border border-base-200">
                  @if (store.isSearchingPackages()) {
                    <div class="flex justify-center p-4">
                      <span class="loading loading-spinner"></span>
                    </div>
                  } @else if (store.searchPackages().length > 0) {
                    <div class="menu w-full p-0">
                      @for (pkg of store.searchPackages(); track pkg.id) {
                        <li>
                          <button
                            (click)="store.selectPackage(pkg)"
                            class="flex flex-col items-start gap-0 py-3">
                            <span class="font-bold">{{ pkg.name }}</span>
                            <span class="text-xs opacity-70"
                              >{{ pkg.publisher }} - v{{ pkg.latestVersion }}</span
                            >
                          </button>
                        </li>
                      }
                    </div>
                  } @else if (packageSearchControl.value) {
                    <div class="p-4 text-center text-sm opacity-50">No applications found.</div>
                  } @else {
                    <div class="p-4 text-center text-sm text-wrap opacity-50">
                      Type to search for an application (e.g. "VS Code", "Chrome").
                    </div>
                  }
                </div>
              } @else {
                <div
                  class="flex items-center justify-between rounded-xl border border-primary/20 bg-primary/10 p-4">
                  <div class="flex flex-col">
                    <span class="text-xs font-bold text-primary/60 uppercase"
                      >Selected Application</span
                    >
                    <span class="text-lg font-bold">{{ store.selectedPackage()?.name }}</span>
                    <span class="text-sm opacity-70"
                      >{{ store.selectedPackage()?.publisher }} - v{{
                        store.selectedPackage()?.latestVersion
                      }}</span
                    >
                  </div>
                  <button
                    (click)="store.selectPackage(null)"
                    class="btn btn-circle btn-ghost btn-sm"
                    title="Search again">
                    <app-icon iconCode="close" />
                  </button>
                </div>
              }
            </div>
          </div>

          <div class="card border border-base-200 bg-base-100 shadow-xl">
            <div class="card-body">
              <h2 class="mb-4 card-title flex items-center gap-2">
                <app-icon iconCode="laptop" />
                Step 2: Select Computer
              </h2>

              @if (!store.selectedComputer()) {
                <div class="form-control">
                  <input
                    type="text"
                    [formControl]="computerSearchControl"
                    placeholder="Search for a computer..."
                    class="input-bordered input w-full" />
                </div>

                <div class="mt-4 max-h-64 overflow-y-auto rounded-lg border border-base-200">
                  @if (store.isSearchingComputers()) {
                    <div class="flex justify-center p-4">
                      <span class="loading loading-spinner"></span>
                    </div>
                  } @else if (store.searchComputers().length > 0) {
                    <div class="menu w-full p-0">
                      @for (device of store.searchComputers(); track device.id) {
                        <li>
                          <button
                            (click)="store.selectComputer(device)"
                            class="flex flex-col items-start gap-0 py-3">
                            <span class="font-bold">{{ device.name }}</span>
                            <span class="text-xs opacity-70">{{
                              device.osFullName || 'Unknown OS'
                            }}</span>
                            @if (device.currentUser) {
                              <span class="text-xs opacity-70">User: {{ device.currentUser }}</span>
                            }
                          </button>
                        </li>
                      }
                    </div>
                  } @else if (computerSearchControl.value) {
                    <div class="p-4 text-center text-sm opacity-50">No computers found.</div>
                  } @else {
                    <div class="p-4 text-center text-sm text-wrap opacity-50">
                      Type to search for a computer name.
                    </div>
                  }
                </div>
              } @else {
                <div
                  class="flex items-center justify-between rounded-xl border border-secondary/20 bg-secondary/10 p-4">
                  <div class="flex flex-col">
                    <span class="text-xs font-bold text-secondary/60 uppercase"
                      >Target Computer</span
                    >
                    <span class="text-lg font-bold">{{ store.selectedComputer()?.name }}</span>
                    <span class="text-sm opacity-70">{{
                      store.selectedComputer()?.osFullName
                    }}</span>
                    @if (store.selectedComputer()?.currentUser; as user) {
                      <span class="text-xs opacity-60">Current User: {{ user }}</span>
                    }
                  </div>
                  <button
                    (click)="store.selectComputer(null)"
                    class="btn btn-circle btn-ghost btn-sm"
                    title="Search again">
                    <app-icon iconCode="close" />
                  </button>
                </div>
              }
            </div>
          </div>
        </div>

        <div class="flex flex-col items-center gap-6 border-y border-base-200 py-10">
          <div class="flex flex-col items-center gap-4">
            <button
              (click)="onDeploy()"
              [disabled]="
                !store.selectedPackage() || !store.selectedComputer() || store.isDeploying()
              "
              class="btn px-12 shadow-lg btn-lg btn-primary">
              @if (store.isDeploying()) {
                <span class="loading loading-spinner"></span>
                Deploying...
              } @else {
                <app-icon iconCode="rocket_launch" />
                Deploy Software Now
              }
            </button>

            @if (store.deploymentError(); as error) {
              <div class="alert max-w-md alert-error shadow-xl">
                <app-icon iconCode="error" />
                <span>{{ error }}</span>
              </div>
            }
          </div>
        </div>

        <div class="card border border-base-200 bg-base-100 shadow-xl">
          <div class="card-body">
            <h2 class="mb-6 card-title flex items-center gap-2">
              <app-icon iconCode="history" />
              Recent Deployment History
            </h2>

            @if (store.isLoadingDeployments()) {
              <div class="flex justify-center p-12">
                <span class="loading loading-lg loading-spinner text-primary"></span>
              </div>
            } @else if (store.deployments().length === 0) {
              <div
                class="flex flex-col items-center rounded-xl border border-dashed border-base-300 bg-base-200/20 p-16 text-center opacity-40">
                <app-icon iconCode="history" class="mb-4 text-6xl!" />
                <p class="text-xl">No deployment activity found in the last week.</p>
              </div>
            } @else {
              <div class="overflow-x-auto">
                <table class="table w-full table-zebra">
                  <thead>
                    <tr>
                      <th>Application</th>
                      <th>Computer</th>
                      <th>Deployment Date</th>
                      <th>Requested By</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (deployment of store.deployments(); track deployment.id) {
                      <tr>
                        <td>
                          <div class="font-bold">{{ deployment.packageName }}</div>
                          <div class="text-xs opacity-50">
                            Version {{ deployment.packageVersion }}
                          </div>
                        </td>
                        <td>{{ deployment.computerName }}</td>
                        <td>
                          <div class="text-sm">
                            {{ formatDate(deployment.deploymentDateUtc || deployment.createdUtc) }}
                          </div>
                          @if (deployment.errorMessage) {
                            <div class="mt-1 flex items-center gap-1 text-xs text-error">
                              <app-icon iconCode="error" class="h-3 w-3" />
                              {{ deployment.errorMessage }}
                            </div>
                          }
                        </td>
                        <td>
                          <div class="flex items-center gap-2">
                            <div class="placeholder avatar">
                              <div
                                class="h-6 w-6 rounded-full bg-neutral text-center text-neutral-content">
                                <span class="text-[10px]">{{
                                  deployment.createdBy.substring(0, 2).toUpperCase()
                                }}</span>
                              </div>
                            </div>
                            <span class="text-sm">{{ deployment.createdBy }}</span>
                          </div>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </div>
        </div>
      </div>
    </app-page>
  `,
})
export class DeploymentIndexView implements OnInit {
  protected readonly store = inject(Store);

  protected readonly packageSearchControl = new FormControl('');
  protected readonly computerSearchControl = new FormControl('');

  constructor() {
    this.packageSearchControl.valueChanges
      .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((value) => {
        this.store.performPackageSearch(value || '');
      });

    this.computerSearchControl.valueChanges
      .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((value) => {
        this.store.performComputerSearch(value || '');
      });
  }

  ngOnInit(): void {
    this.store.loadDeploymentHistory();
  }

  protected onDeploy(): void {
    this.store.deploy();
    this.packageSearchControl.setValue('', { emitEvent: false });
    this.computerSearchControl.setValue('', { emitEvent: false });
  }

  protected formatDate(unixMs: number): string {
    return new Date(unixMs).toLocaleString();
  }

  protected getStatusClass(status: string): string {
    const base = 'badge badge-sm uppercase font-bold px-3 py-2 ';
    const s = status?.toLowerCase() || '';
    if (s.includes('success') || s.includes('deployed') || s.includes('completed'))
      return base + 'badge-success';
    if (s.includes('failed') || s.includes('error')) return base + 'badge-error';
    if (s.includes('pending') || s.includes('scheduled') || s.includes('queued'))
      return base + 'badge-warning';
    return base + 'badge-ghost';
  }
}
