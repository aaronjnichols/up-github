import { ScrollingModule } from '@angular/cdk/scrolling';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { PtoNavBar } from 'app/modules/pto/components/nav-bar/nav-bar';
import { PTOTables } from 'app/modules/pto/components/pto-tables/pto-tables';
import { PTOTourDriver } from 'app/modules/pto/components/pto-tour-driver/pto-tour-driver';
import { RequestDetails } from 'app/modules/pto/components/request-details/request-details';
import { ManageRequestForm } from 'app/modules/pto/forms/manage-request-form/manage-request-form';
import { NewEditRequestForm } from 'app/modules/pto/forms/new-edit-request-form/new-edit-request-form';
import { Store } from 'app/modules/pto/services/store';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

@Component({
  selector: 'app-index',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Button,
    DropDown,
    FormsModule,
    ManageRequestForm,
    Modal,
    NewEditRequestForm,
    PageComponent,
    PtoNavBar,
    PTOTables,
    PTOTourDriver,
    ReactiveFormsModule,
    RequestDetails,
    ScrollingModule,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-pto-nav-bar id="header" (startTour)="startTour()" />
      </ng-template>

      <div class="flex-auto overflow-auto px-4 py-6">
        <div class="flex items-center justify-between">
          <div class="flex gap-2" id="status-legend">
            <span class="legend-item bg-green-100 text-green-950">Above Target</span>
            <span class="legend-item border border-base-200 bg-white text-gray-950">At Target</span>
            <span class="legend-item bg-yellow-100 text-yellow-950">0% - 5% Below Target</span>
            <span class="legend-item bg-orange-300 text-orange-950">>5% Below Target</span>
          </div>

          @if (this.store.isSupervisor() || this.store.isAdmin()) {
            <div class="flex items-center gap-3">
              @if (store.employees()) {
                <app-dropdown
                  [items]="store.employees()"
                  [filterFn]="filterEmployee"
                  placeholder="Impersonate Employee"
                  [itemSize]="48"
                  (selectionChange)="employeeSelected($event)"
                  class="w-60">
                  <ng-template #selected let-item>
                    {{ item.firstName }} {{ item.lastName }}
                  </ng-template>
                  <ng-template #item let-item let-selected="selected" let-active="active">
                    <div class="px-4 py-3" [class.font-bold]="selected">
                      <div class="text-xs whitespace-nowrap">
                        {{ item.firstName }} {{ item.lastName }}
                      </div>
                    </div>
                  </ng-template>
                </app-dropdown>
              }

              <div id="downstream-toggle" class="flex flex-col items-center">
                <span>Include Indirect Team</span>
                <div class="flex items-center">
                  <div class="tabs rounded-md border">
                    <button
                      type="button"
                      class="tab rounded-l-md"
                      [class.tab-active]="!isDownstream()"
                      [class.bg-base-300]="!isDownstream()"
                      [class.bg-base-100]="isDownstream()"
                      (click)="loadDownstreamData()"
                      [disabled]="store.loading()">
                      <h3>No</h3>
                    </button>
                    <button
                      type="button"
                      class="tab rounded-r-md"
                      [class.tab-active]="isDownstream()"
                      [class.bg-base-300]="isDownstream()"
                      [class.bg-base-100]="!isDownstream()"
                      (click)="loadDownstreamData()"
                      [disabled]="store.loading()">
                      <h3>Yes</h3>
                    </button>
                  </div>
                </div>
              </div>
            </div>
          }
        </div>

        <app-pto-tables
          (requestDataSelected)="selectedRequestData.set($event)"
          (managementActionSelected)="selectedRequestToManageAction.set($event)"
          (requestFormVisible)="requestFormVisible.set($event)"
          (managementFormVisible)="managementFormVisible.set($event)"
          (requestDetailsVisible)="requestDetailsVisible.set($event)" />
      </div>

      <app-button
        color="Success"
        icon="add"
        text="New PTO Request"
        (click)="this.requestFormVisible.set(true)"
        (generatedButtonId)="newPTORequestButtonId.set($event)"
        [fab]="true" />

      <app-modal
        id="new-request-modal-container"
        [(visible)]="requestFormVisible"
        (closed)="selectedRequestData.set(null)"
        [title]="selectedRequestData() ? 'Edit PTO Request' : 'New PTO Request'">
        @if (requestFormVisible()) {
          <app-new-edit-request-form
            id="new-request-modal"
            [selectedRequestData]="selectedRequestData()"
            (dialogClosed)="requestFormVisible.set(false)"
            (newRequestAdded)="submittedFormData()"
            (requestRevised)="submittedFormData()" />
          @if (errorMessage()) {
            <p class="text-danger">{{ errorMessage() }}</p>
          }
        }
      </app-modal>

      <app-modal
        [(visible)]="managementFormVisible"
        (closed)="selectedRequestData.set(null)"
        [title]="
          selectedRequestToManageAction() === 'approve' ||
          selectedRequestToManageAction() === 'deny'
            ? 'Notes'
            : ''
        ">
        @if (managementFormVisible()) {
          <app-manage-request-form
            [selectedRequestData]="selectedRequestData()"
            [selectedRequestToManageAction]="selectedRequestToManageAction()"
            (dialogClosed)="managementFormVisible.set(false)" />
          @if (errorMessage()) {
            <p class="text-danger">{{ errorMessage() }}</p>
          }
        }
      </app-modal>

      <app-modal
        [(visible)]="requestDetailsVisible"
        (closed)="selectedRequestData.set(null)"
        title="Upcoming PTO event for {{ selectedRequestData()?.firstName }} {{
          selectedRequestData()?.lastName
        }}">
        @if (requestDetailsVisible()) {
          <app-request-details
            class=""
            [selectedRequestData]="selectedRequestData()"
            (dialogClosed)="requestDetailsVisible.set(false)" />
          @if (errorMessage()) {
            <p class="text-danger">{{ errorMessage() }}</p>
          }
        }
      </app-modal>

      <app-pto-tour-driver
        #tourDriver
        [formVisible]="requestFormVisible"
        [newPTORequestButtonId]="newPTORequestButtonId()" />
    </app-page>
  `,
})
export class Index implements OnInit {
  store = inject(Store);
  private readonly telemetryContextService = inject(TelemetryContextService);

  tourDriver = viewChild.required<PTOTourDriver>('tourDriver');

  currentDataSet = signal<'core' | 'downstream' | 'impCore' | 'impDownstream'>('core');
  errorMessage = signal('');
  loading = signal(false);
  newPTORequestButtonId = signal<string>('');
  managementFormVisible = signal(false);
  requestFormVisible = signal(false);
  requestDetailsVisible = signal(false);
  selected = signal<string>('');
  selectedEmployee = signal(null);
  selectedRequestData = signal<PTORequest | null>(null);
  selectedRequestToManageAction = signal<'approve' | 'deny' | 'delete' | 'null'>('null');
  submittedFormData = signal<PTOHistory | null>(null);

  isDownstream = computed(
    () => this.currentDataSet() === 'downstream' || this.currentDataSet() === 'impDownstream',
  );

  ngOnInit(): void {
    this.currentDataSet.set('core');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Home View');
    this.store.loadCoreData();
  }

  loadDownstreamData(): void {
    if (this.currentDataSet() == 'core') {
      this.telemetryContextService.recordAction('apply-filter', 'Enabled PTO Downstream View');
      this.store.loadDownstreamData(this.store.currentEmployee().employeeNumber, 'self');
      this.currentDataSet.set('downstream');
    } else if (this.currentDataSet() == 'downstream') {
      this.telemetryContextService.recordAction('apply-filter', 'Disabled PTO Downstream View');
      this.store.loadCoreData();
      this.currentDataSet.set('core');
    } else if (this.currentDataSet() == 'impCore') {
      this.telemetryContextService.recordAction(
        'apply-filter',
        'Enabled PTO Downstream View for Impersonated User',
      );
      this.store.loadDownstreamData(this.store.currentEmployee().employeeNumber, 'impersonate');
      this.currentDataSet.set('impDownstream');
    } else if (this.currentDataSet() == 'impDownstream') {
      this.telemetryContextService.recordAction(
        'apply-filter',
        'Disabled PTO Downstream View for Impersonated User',
      );
      this.store.impersonateCoreData(this.store.currentEmployee().employeeNumber);
      this.currentDataSet.set('impCore');
    }
  }

  filterEmployee(employee: PTOEmployee, filterText: string): boolean {
    return (
      employee.firstName.toLowerCase().includes(filterText.toLowerCase()) ||
      employee.lastName.toLowerCase().includes(filterText.toLowerCase())
    );
  }

  employeeSelected(employee: PTOEmployee) {
    this.telemetryContextService.recordAction('click', 'Selected PTO Employee to Impersonate');
    this.selected.set(employee.employeeNumber);
    this.store.resetDataTracking();
    this.store.impersonateCoreData(employee.employeeNumber);
    this.currentDataSet.set('impCore');
  }

  startTour(): void {
    this.tourDriver().startTour();
  }
}
