import { DatePipe } from '@angular/common';
import { Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ColDef } from 'ag-grid-community';
import { Highlight, HighlightModule } from 'ngx-highlightjs';
import { Button } from '../../components/button/button';
import { Checkbox } from '../../components/checkbox/checkbox';
import { DateRangePicker } from '../../components/date-range-picker/date-range-picker';
import { DateTimeSelect } from '../../components/date-time-select/date-time-select';
import { DrawerItem } from '../../components/drawer-item/drawer-item';
import { DropDown } from '../../components/dropdown/dropdown';
import { InputText } from '../../components/input-text/input-text';
import { Modal } from '../../components/modal/modal';
import { NavBar } from '../../components/nav-bar/nav-bar';
import { PageComponent } from '../../components/page/page';
import { Table } from '../../components/table/table';

type Person = {
  id: number;
  name: string;
  age: number;
  email: string;
};

type DropdownItem = {
  id: number;
  name: string;
  description: string;
};

@Component({
  selector: 'app-demo',
  imports: [
    Button,
    Checkbox,
    DatePipe,
    DateRangePicker,
    DateTimeSelect,
    DrawerItem,
    DropDown,
    Highlight,
    HighlightModule,
    InputText,
    Modal,
    NavBar,
    PageComponent,
    ReactiveFormsModule,
    Table,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          pageTitle="Component Showcase"
          [showFeedback]="false"
          [showHelp]="false"
        ></app-nav-bar>
      </ng-template>

      <div class="p-8 flex-1 overflow-y-auto">
        <div class="container mx-auto space-y-12">
          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Button Component</h2>
            <p class="text-sm mb-4">Buttons with different colors and styles</p>
            <div class="flex flex-wrap gap-4">
              <app-button text="Default" color="Default" />
              <app-button text="Neutral" color="Neutral" />
              <app-button text="Primary" color="Primary" />
              <app-button text="Secondary" color="Secondary" />
              <app-button text="Accent" color="Accent" />
              <app-button text="Info" color="Info" />
              <app-button text="Success" color="Success" />
              <app-button text="Warning" color="Warning" />
              <app-button text="Error" color="Error" />
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonColorCode" language="xml"></code></pre>
            </details>
            <div class="divider"></div>
            <p class="text-sm mb-4">Buttons with icons</p>
            <div class="flex flex-wrap gap-4">
              <app-button text="Add Item" color="Primary" icon="add" />
              <app-button text="Delete" color="Error" icon="delete" />
              <app-button text="Save" color="Success" icon="save" />
              <app-button text="Edit" color="Info" icon="edit" />
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonIconCode" language="xml"></code></pre>
            </details>
            <div class="divider"></div>
            <p class="text-sm mb-4">Disabled button</p>
            <div class="flex flex-wrap gap-4">
              <app-button text="Disabled Button" color="Primary" [disabled]="true" />
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonDisabledCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Checkbox Component</h2>
            <p class="text-sm mb-4">Checkbox form controls</p>
            <form [formGroup]="checkboxForm" class="space-y-3">
              <app-checkbox
                name="option1"
                id="checkbox1"
                formControlName="option1"
                label="Option 1"
              />
              <app-checkbox
                name="option2"
                id="checkbox2"
                formControlName="option2"
                label="Option 2"
              />
              <app-checkbox
                name="option3"
                id="checkbox3"
                formControlName="option3"
                label="Disabled Option"
                [disabled]="true"
              />
            </form>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="checkboxCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Input Text Component</h2>
            <p class="text-sm mb-4">Text input field</p>
            <form [formGroup]="inputForm" class="max-w-md space-y-3">
              <div>
                <label for="username" class="block mb-2">Username</label>
                <app-input-text name="username" id="username" formControlName="username" />
              </div>
              <div>
                <label for="email" class="block mb-2">Email</label>
                <app-input-text name="email" id="email" formControlName="email" />
              </div>
            </form>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="inputTextCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Date Range Picker Component</h2>
            <p class="text-sm mb-4">Select a date range with calendar</p>
            <div class="max-w-md">
              <app-date-range-picker
                placeholder="Select Date Range"
                (dateRangeSelected)="onDateRangeSelected($event)"
              />
              @if (selectedDateRange()) {
                <p class="mt-3 text-sm">
                  Selected: {{ selectedDateRange()!.startDate | date: 'short' }} -
                  {{ selectedDateRange()!.endDate | date: 'short' }}
                </p>
              }
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="dateRangePickerCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Date Time Select Component</h2>
            <p class="text-sm mb-4">Select start and end date/time</p>
            <div class="max-w-md">
              <app-date-time-select (datesChanged)="onDatesChanged($event)"></app-date-time-select>
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="dateTimeSelectCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Dropdown Component</h2>
            <p class="text-sm mb-4">Searchable dropdown with virtual scrolling</p>
            <div class="max-w-md">
              <app-dropdown
                [items]="dropdownItems"
                placeholder="Select an item"
                (selectionChange)="onDropdownChange($event)"
              >
                <ng-template #selected let-item>
                  <div class="font-medium">{{ item.name }}</div>
                </ng-template>
                <ng-template #item let-item let-selected="selected">
                  <div class="px-4 py-3">
                    <div class="font-medium">{{ item.name }}</div>
                    <div class="text-sm opacity-70">{{ item.description }}</div>
                  </div>
                </ng-template>
              </app-dropdown>
              @if (selectedDropdownItem()) {
                <p class="mt-3 text-sm">Selected: {{ selectedDropdownItem()!.name }}</p>
              }
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="dropdownCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Modal Component</h2>
            <p class="text-sm mb-4">Dialog modal with overlay</p>
            <app-button text="Open Modal" color="Primary" (click)="modalVisible.set(true)" />
            <app-modal [(visible)]="modalVisible" title="Demo Modal">
              <div class="space-y-4">
                <p>This is a modal dialog with customizable content.</p>
                <p>Click outside or press ESC to close.</p>
                <div class="flex justify-end gap-2 mt-4">
                  <app-button text="Close" color="Neutral" (click)="modalVisible.set(false)" />
                  <app-button text="Confirm" color="Primary" (click)="modalVisible.set(false)" />
                </div>
              </div>
            </app-modal>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="modalCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Table Component</h2>
            <p class="text-sm mb-4">Data grid with sorting, filtering, and pagination</p>
            <app-table [rowData]="tableData" [columnDefs]="columnDefs" />
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="tableCode" language="typescript"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Drawer Item Component</h2>
            <p class="text-sm mb-4">Navigation drawer items</p>
            <div class="bg-base-200 rounded-lg p-4 max-w-md">
              <ul>
                <app-drawer-item
                  href="/home"
                  text="Home"
                  iconCode="home"
                  routeCode="home"
                  title="Go to Home"
                />
                <app-drawer-item
                  href="/settings"
                  text="Settings"
                  iconCode="settings"
                  routeCode="settings"
                  title="Go to Settings"
                />
                <app-drawer-item
                  href="/profile"
                  text="Profile"
                  iconCode="person"
                  routeCode="profile"
                  title="Go to Profile"
                />
              </ul>
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="drawerItemCode" language="xml"></code></pre>
            </details>
          </section>

          <section class="card bg-base-100 shadow-xl p-6">
            <h2 class="text-2xl font-bold mb-4">Text Colors</h2>
            <p class="text-sm mb-4">Text displayed in different colors</p>
            <div class="space-y-2">
              <p class="text-base-content-100">Base Text 100</p>
              <p class="text-base-content-200">Base Text 200</p>
              <p class="text-base-content-300">Base Text 300</p>
              <p class="text-base-content-400">Base Text 400</p>
              <p class="text-base-content">Base Text</p>
              <p class="text-primary-100">Primary Text 100</p>
              <p class="text-primary-200">Primary Text 200</p>
              <p class="text-primary-300">Primary Text 300</p>
              <p class="text-primary-400">Primary Text 400</p>
              <p class="text-primary">Primary Text</p>
              <p class="text-primary-600">Primary Text 600</p>
              <p class="text-primary-700">Primary Text 700</p>
              <p class="text-primary-800">Primary Text 800</p>
              <p class="text-primary-900">Primary Text 900</p>
              <p class="text-secondary">Secondary Text</p>
              <p class="text-accent">Accent Text</p>
              <p class="text-info">Info Text</p>
              <p class="text-success">Success Text</p>
              <p class="text-warning">Warning Text</p>
              <p class="text-error">Error Text</p>
            </div>
            <details class="mt-4">
              <summary
                class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
              >
                View Code
              </summary>
              <pre
                class="m-0 rounded-lg overflow-x-auto mt-2"
              ><code class="block p-4 text-sm leading-relaxed" [highlight]="textColorsCode" language="xml"></code></pre>
            </details>
          </section>
        </div>
      </div>
    </app-page>
  `,
})
export default class Demo {
  protected readonly checkboxForm = new FormGroup({
    option1: new FormControl(false),
    option2: new FormControl(true),
    option3: new FormControl(false),
  });
  protected readonly inputForm = new FormGroup({
    username: new FormControl(''),
    email: new FormControl(''),
  });
  protected readonly modalVisible = signal(false);
  protected readonly selectedDateRange = signal<{ startDate: Date; endDate: Date } | null>(null);
  protected readonly selectedDropdownItem = signal<DropdownItem | null>(null);

  protected readonly buttonColorCode = `<app-button text="Default" color="Default" />
<app-button text="Neutral" color="Neutral" />
<app-button text="Primary" color="Primary" />
<app-button text="Secondary" color="Secondary" />
<app-button text="Accent" color="Accent" />
<app-button text="Info" color="Info" />
<app-button text="Success" color="Success" />
<app-button text="Warning" color="Warning" />
<app-button text="Error" color="Error" />`;

  protected readonly buttonIconCode = `<app-button text="Add Item" color="Primary" icon="add" />
<app-button text="Delete" color="Error" icon="delete" />
<app-button text="Save" color="Success" icon="save" />
<app-button text="Edit" color="Info" icon="edit" />`;

  protected readonly buttonDisabledCode = `<app-button text="Disabled Button" color="Primary" [disabled]="true" />`;

  protected readonly checkboxCode = `<form [formGroup]="checkboxForm" class="space-y-3">
  <app-checkbox
    name="option1"
    id="checkbox1"
    formControlName="option1"
    label="Option 1"
  />
  <app-checkbox
    name="option2"
    id="checkbox2"
    formControlName="option2"
    label="Option 2"
  />
  <app-checkbox
    name="option3"
    id="checkbox3"
    formControlName="option3"
    label="Disabled Option"
    [disabled]="true"
  />
</form>

// In component class:
checkboxForm = new FormGroup({
  option1: new FormControl(false),
  option2: new FormControl(true),
  option3: new FormControl(false),
});`;

  protected readonly inputTextCode = `<form [formGroup]="inputForm" class="max-w-md space-y-3">
  <div>
    <label for="username" class="block mb-2">Username</label>
    <app-input-text name="username" id="username" formControlName="username" />
  </div>
  <div>
    <label for="email" class="block mb-2">Email</label>
    <app-input-text name="email" id="email" formControlName="email" />
  </div>
</form>

// In component class:
inputForm = new FormGroup({
  username: new FormControl(''),
  email: new FormControl(''),
});`;

  protected readonly dateRangePickerCode = `<app-date-range-picker
  placeholder="Select Date Range"
  (dateRangeSelected)="onDateRangeSelected($event)"
/>
@if (selectedDateRange()) {
  <p class="mt-3 text-sm">
    Selected: {{ selectedDateRange()!.startDate | date: 'short' }} -
    {{ selectedDateRange()!.endDate | date: 'short' }}
  </p>
}

// In component class:
selectedDateRange = signal<{ startDate: Date; endDate: Date } | null>(null);

onDateRangeSelected(event: { startDate: Date; endDate: Date }) {
  this.selectedDateRange.set(event);
}`;

  protected readonly dateTimeSelectCode = `<app-date-time-select (datesChanged)="onDatesChanged($event)"></app-date-time-select>

// In component class:
onDatesChanged(event: { start: number; end: number; startTime: string; endTime: string }) {
  console.log('Dates changed:', event);
}`;

  protected readonly dropdownCode = `<app-dropdown
  [items]="dropdownItems"
  placeholder="Select an item"
  (selectionChange)="onDropdownChange($event)"
>
  <ng-template #selected let-item>
    <div class="font-medium">{{ item.name }}</div>
  </ng-template>
  <ng-template #item let-item let-selected="selected">
    <div class="px-4 py-3">
      <div class="font-medium">{{ item.name }}</div>
      <div class="text-sm opacity-70">{{ item.description }}</div>
    </div>
  </ng-template>
</app-dropdown>
@if (selectedDropdownItem()) {
  <p class="mt-3 text-sm">Selected: {{ selectedDropdownItem()!.name }}</p>
}

// In component class:
type DropdownItem = {
  id: number;
  name: string;
  description: string;
}

selectedDropdownItem = signal<DropdownItem | null>(null);

dropdownItems: DropdownItem[] = [
  { id: 1, name: 'Option 1', description: 'First option description' },
  { id: 2, name: 'Option 2', description: 'Second option description' },
  { id: 3, name: 'Option 3', description: 'Third option description' },
  { id: 4, name: 'Option 4', description: 'Fourth option description' },
  { id: 5, name: 'Option 5', description: 'Fifth option description' },
];

onDropdownChange(item: DropdownItem) {
  this.selectedDropdownItem.set(item);
}`;

  protected readonly modalCode = `<app-button text="Open Modal" color="Primary" (click)="modalVisible.set(true)" />
<app-modal [(visible)]="modalVisible" title="Demo Modal">
  <div class="space-y-4">
    <p>This is a modal dialog with customizable content.</p>
    <p>Click outside or press ESC to close.</p>
    <div class="flex justify-end gap-2 mt-4">
      <app-button text="Close" color="Neutral" (click)="modalVisible.set(false)" />
      <app-button text="Confirm" color="Primary" (click)="modalVisible.set(false)" />
    </div>
  </div>
</app-modal>

// In component class:
modalVisible = signal(false);`;

  protected readonly tableCode = `<app-table [rowData]="tableData" [columnDefs]="columnDefs" />

// In component class:
type Person = {
  id: number;
  name: string;
  age: number;
  email: string;
}

tableData: Person[] = [
  { id: 1, name: 'John Doe', age: 30, email: 'john@example.com' },
  { id: 2, name: 'Jane Smith', age: 25, email: 'jane@example.com' },
  { id: 3, name: 'Bob Johnson', age: 35, email: 'bob@example.com' },
  { id: 4, name: 'Alice Williams', age: 28, email: 'alice@example.com' },
  { id: 5, name: 'Charlie Brown', age: 32, email: 'charlie@example.com' },
];

columnDefs: ColDef<Person>[] = [
  { field: 'id', headerName: 'ID', width: 100 },
  { field: 'name', headerName: 'Name', flex: 1 },
  { field: 'age', headerName: 'Age', width: 100 },
  { field: 'email', headerName: 'Email', flex: 1 },
];`;

  protected readonly drawerItemCode = `<ul>
  <app-drawer-item
    href="/home"
    text="Home"
    iconCode="home"
    code="home"
    title="Go to Home"
  />
  <app-drawer-item
    href="/settings"
    text="Settings"
    iconCode="settings"
    code="settings"
    title="Go to Settings"
  />
  <app-drawer-item
    href="/profile"
    text="Profile"
    iconCode="person"
    code="profile"
    title="Go to Profile"
  />
</ul>`;

  protected readonly textColorsCode = `
    <p class="text-base-content-100">Base Text 100</p>
    <p class="text-base-content-200">Base Text 200</p>
    <p class="text-base-content-300">Base Text 300</p>
    <p class="text-base-content-400">Base Text 400</p>
    <p class="text-base-content">Base Text</p>
    <p class="text-primary-100">Primary Text 100</p>
    <p class="text-primary-200">Primary Text 200</p>
    <p class="text-primary-300">Primary Text 300</p>
    <p class="text-primary-400">Primary Text 400</p>
    <p class="text-primary">Primary Text</p>
    <p class="text-primary-600">Primary Text 600</p>
    <p class="text-primary-700">Primary Text 700</p>
    <p class="text-primary-800">Primary Text 800</p>
    <p class="text-primary-900">Primary Text 900</p>
    <p class="text-secondary">Secondary Text</p>
    <p class="text-accent">Accent Text</p>
    <p class="text-info">Info Text</p>
    <p class="text-success">Success Text</p>
    <p class="text-warning">Warning Text</p>
    <p class="text-error">Error Text</p>
   `;

  protected readonly dropdownItems: DropdownItem[] = [
    { id: 1, name: 'Option 1', description: 'First option description' },
    { id: 2, name: 'Option 2', description: 'Second option description' },
    { id: 3, name: 'Option 3', description: 'Third option description' },
    { id: 4, name: 'Option 4', description: 'Fourth option description' },
    { id: 5, name: 'Option 5', description: 'Fifth option description' },
  ];
  protected readonly tableData: Person[] = [
    { id: 1, name: 'John Doe', age: 30, email: 'john@example.com' },
    { id: 2, name: 'Jane Smith', age: 25, email: 'jane@example.com' },
    { id: 3, name: 'Bob Johnson', age: 35, email: 'bob@example.com' },
    { id: 4, name: 'Alice Williams', age: 28, email: 'alice@example.com' },
    { id: 5, name: 'Charlie Brown', age: 32, email: 'charlie@example.com' },
  ];
  protected readonly columnDefs: ColDef<Person>[] = [
    { field: 'id', headerName: 'ID', width: 100 },
    { field: 'name', headerName: 'Name', flex: 1 },
    { field: 'age', headerName: 'Age', width: 100 },
    { field: 'email', headerName: 'Email', flex: 1 },
  ];

  onDateRangeSelected(event: { startDate: Date; endDate: Date }) {
    this.selectedDateRange.set(event);
  }

  onDatesChanged(event: { start: number; end: number; startTime: string; endTime: string }) {
    console.log('Dates changed:', event);
  }

  onDropdownChange(item: DropdownItem) {
    this.selectedDropdownItem.set(item);
  }
}
