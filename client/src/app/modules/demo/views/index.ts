import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { ButtonCellRenderer } from 'app/components/button/button-cell-renderer';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DateRangePicker } from 'app/components/date-range-picker/date-range-picker';
import { DateTimeSelect } from 'app/components/date-time-select/date-time-select';
import { DrawerItem } from 'app/components/drawer-item/drawer-item';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { TextArea } from 'app/components/textarea/textarea';
import { Highlight, HighlightModule } from 'ngx-highlightjs';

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
    FormsModule,
    Highlight,
    HighlightModule,
    InputText,
    Modal,
    NavBar,
    PageComponent,
    ReactiveFormsModule,
    Table,
    TextArea,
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

      <div class="space-y-12">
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
          <p class="text-sm mb-4">Loading Buttons</p>
          <div class="flex flex-col gap-y-4">
            <app-button
              color="Primary"
              [text]="intervalBoolean() ? 'Saving' : 'Save'"
              [loading]="intervalBoolean()"
              [disabled]="intervalBoolean()"
            />
            <div class="flex flex-wrap gap-4">
              <app-button text="Add Item" color="Primary" icon="add" [loading]="true" />
              <app-button text="Delete" color="Error" icon="delete" [loading]="true" />
              <app-button text="Save" color="Success" icon="save" [loading]="true" />
              <app-button text="Edit" color="Info" icon="edit" [loading]="true" />
            </div>
            <div class="flex flex-wrap gap-4">
              <app-button text="Default" color="Default" [loading]="true" />
              <app-button text="Neutral" color="Neutral" [loading]="true" />
              <app-button text="Primary" color="Primary" [loading]="true" />
              <app-button text="Secondary" color="Secondary" [loading]="true" />
              <app-button text="Accent" color="Accent" [loading]="true" />
              <app-button text="Info" color="Info" [loading]="true" />
              <app-button text="Success" color="Success" [loading]="true" />
              <app-button text="Warning" color="Warning" [loading]="true" />
              <app-button text="Error" color="Error" [loading]="true" />
            </div>
          </div>
          <details class="mt-4">
            <summary
              class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
            >
              View Code
            </summary>
            <pre
              class="m-0 rounded-lg overflow-x-auto mt-2"
            ><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonLoadingCode" language="xml"></code></pre>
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
          <div class="flex gap-8">
            <form [formGroup]="checkboxForm" class="space-y-3">
              <app-checkbox
                name="option1"
                id="checkbox1"
                [formControl]="checkboxForm.controls.option1"
                label="Option 1"
              />
              <app-checkbox
                name="option2"
                id="checkbox2"
                [formControl]="checkboxForm.controls.option2"
                label="Option 2"
              />
              <app-checkbox
                name="option3"
                id="checkbox3"
                [formControl]="checkboxForm.controls.option3"
                label="Option 3"
              />
            </form>
          </div>
          <details class="mt-4">
            <summary
              class="cursor-pointer select-none font-semibold p-2 bg-base-200 rounded-lg mb-2"
            >
              View Code
            </summary>
            <pre class="m-0 rounded-lg overflow-x-auto mt-2 flex gap-4">
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="checkboxCodeHtml" language="xml"></code>
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="checkboxCodeTs" language="typescript"></code>
              </pre>
          </details>
        </section>

        <section class="card bg-base-100 shadow-xl p-6">
          <h2 class="text-2xl font-bold mb-4">Input Text Component</h2>
          <p class="text-sm mb-4">Text input field</p>
          <form [formGroup]="inputForm" class="flex flex-col w-64 gap-y-4">
            <app-input-text
              name="username"
              id="username"
              label="Username"
              [formControl]="inputForm.controls.username"
            />
            <app-input-text
              name="email"
              id="email"
              label="Email"
              [formControl]="inputForm.controls.email"
              emailError="Enter a valid email please"
            />
            <app-input-text [formControl]="inputForm.controls.fullName" label="Full Name" />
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
          <h2 class="text-2xl font-bold mb-4">Textarea Component</h2>
          <p class="text-sm mb-4">Multi-line text input field</p>
          <form [formGroup]="textareaForm" class="max-w-md space-y-3">
            <app-textarea
              name="comments"
              id="comments"
              label="Comments (Required)"
              placeholder="Enter required comments..."
              [formControl]="textareaForm.controls.comments"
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
            ><code class="block p-4 text-sm leading-relaxed" [highlight]="textareaCode" language="xml"></code></pre>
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
                [showText]="true"
                description="Navigate to the homepage"
              />
              <app-drawer-item
                href="/settings"
                text="Settings"
                iconCode="settings"
                routeCode="settings"
                title="Go to Settings"
                [showText]="true"
                description="Adjust your preferences"
              />
              <app-drawer-item
                href="/profile"
                text="Profile"
                iconCode="person"
                routeCode="profile"
                title="Go to Profile"
                [showText]="true"
                description="View and edit your profile"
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

        <section class="card bg-base-100 shadow-xl p-6">
          <h2 class="text-2xl font-bold mb-4">Atwell Colors</h2>
          <p class="text-sm mb-6">Color swatches with CSS class names</p>

          <div class="space-y-8">
            <div>
              <h3 class="font-semibold mb-4 text-lg">Primary Colors</h3>
              <div class="grid grid-cols-3 gap-4">
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-red w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-red</span>
                </div>
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-blue w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-blue</span>
                </div>
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-gray w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-gray</span>
                </div>
              </div>
            </div>

            <div>
              <h3 class="font-semibold mb-4 text-lg">Secondary Colors</h3>
              <div class="grid grid-cols-3 gap-4">
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-dark-blue w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-dark-blue</span>
                </div>
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-light-blue w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-light-blue</span>
                </div>
                <div class="flex flex-col items-center">
                  <div class="bg-atwell-yellow w-32 h-32 rounded-lg shadow mb-2"></div>
                  <span class="text-xs text-center font-mono">bg-atwell-yellow</span>
                </div>
              </div>
            </div>
          </div>
        </section>
      </div>
    </app-page>
  `,
})
export default class Demo implements OnInit, OnDestroy {
  private intervalId: number | null = null;

  ngOnInit(): void {
    this.intervalId = setInterval(() => {
      this.intervalBoolean.update((value) => !value);
    }, 5000);
  }

  ngOnDestroy(): void {
    if (this.intervalId) {
      clearInterval(this.intervalId);
    }
  }

  protected readonly intervalBoolean = signal(false);

  protected readonly checkboxChecked = signal(false);
  protected readonly checkboxForm = new FormGroup({
    option1: new FormControl(false),
    option2: new FormControl(true),
    option3: new FormControl({ value: false, disabled: true }),
  });
  protected readonly checkboxNgModelChecked = signal(false);
  protected readonly checkboxNgModelDisabled = signal(false);
  protected checkboxNgModelToggleChecked(): void {
    this.checkboxNgModelChecked.update((value) => !value);
  }
  protected checkboxNgModelToggleDisabled(): void {
    this.checkboxNgModelDisabled.update((value) => !value);
  }

  protected toggleCheckboxOption3Enabled(): void {
    const control = this.checkboxForm.controls.option3;
    if (control.disabled) {
      control.enable();
    } else {
      control.disable();
    }
  }

  protected toggleCheckboxOption3Checked(): void {
    const control = this.checkboxForm.controls.option3;
    control.setValue(!control.value);
  }

  protected readonly inputForm = new FormGroup({
    username: new FormControl(''),
    email: new FormControl('', [Validators.required, Validators.email]),
    fullName: new FormControl(''),
  });
  protected readonly inputTextModel = signal('');
  protected readonly textareaForm = new FormGroup({
    description: new FormControl(''),
    comments: new FormControl('', [Validators.required]),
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

  protected readonly buttonLoadingCode = `<div class="flex flex-wrap gap-4">
  <app-button text="Add Item" color="Primary" icon="add" [loading]="true" />
  <app-button text="Delete" color="Error" icon="delete" [loading]="true" />
  <app-button text="Save" color="Success" icon="save" [loading]="true" />
  <app-button text="Edit" color="Info" icon="edit" [loading]="true" />
</div>
<div class="flex flex-wrap gap-4">
  <app-button text="Default" color="Default" [loading]="true" />
  <app-button text="Neutral" color="Neutral" [loading]="true" />
  <app-button text="Primary" color="Primary" [loading]="true" />
  <app-button text="Secondary" color="Secondary" [loading]="true" />
  <app-button text="Accent" color="Accent" [loading]="true" />
  <app-button text="Info" color="Info" [loading]="true" />
  <app-button text="Success" color="Success" [loading]="true" />
  <app-button text="Warning" color="Warning" [loading]="true" />
  <app-button text="Error" color="Error" [loading]="true" />
</div>`;

  protected readonly buttonDisabledCode = `<app-button text="Disabled Button" color="Primary" [disabled]="true" />`;

  protected readonly checkboxCodeHtml = `<div class="flex gap-8">
  <form [formGroup]="checkboxForm" class="space-y-3">
    <app-checkbox
      name="option1"
      id="checkbox1"
      [formControl]="checkboxForm.controls.option1"
      label="Option 1"
    />
    <app-checkbox
      name="option2"
      id="checkbox2"
      [formControl]="checkboxForm.controls.option2"
      label="Option 2"
    />
    <app-checkbox
      name="option3"
      id="checkbox3"
      [formControl]="checkboxForm.controls.option3"
      label="Option 3"
    />
  </form>
  <div class="flex flex-col gap-2">
    <app-button
      text="Toggle Option 3 Enabled"
      (click)="toggleCheckboxOption3Enabled()"
    />
    <app-button
      text="Toggle Option 3 Checked"
      (click)="toggleCheckboxOption3Checked()"
    />
  </div>
</div>`;

  protected readonly checkboxCodeTs = `protected readonly checkboxForm = new FormGroup({
  option1: new FormControl(false),
  option2: new FormControl(true),
  option3: new FormControl({ value: false, disabled: true }),
});

protected toggleCheckboxOption3Enabled(): void {
  const control = this.checkboxForm.controls.option3;
  if (control.disabled) {
    control.enable();
  } else {
    control.disable();
  }
}

protected toggleCheckboxOption3Checked(): void {
  const control = this.checkboxForm.controls.option3;
  control.setValue(!control.value);
}`;

  protected readonly inputTextCode = `<form [formGroup]="inputForm" class="max-w-md space-y-3">
  <div>
    <app-input-text
      name="username"
      id="username"
      label="Username"
      [formControl]="inputForm.controls.username"
    />
  </div>
  <div>
    <app-input-text
      name="email"
      id="email"
      label="Email"
      [formControl]="inputForm.controls.email"
    />
  </div>
</form>

// In component class:
inputForm = new FormGroup({
    username: new FormControl(''),
    email: new FormControl('', [Validators.required, Validators.email]),
  });`;

  protected readonly textareaCode = `<form [formGroup]="textareaForm" class="max-w-md space-y-3">
  <div>
    <app-textarea
      name="description"
      id="description"
      label="Description"
      placeholder="Enter your description here..."
      [formControl]="textareaForm.controls.description"
    />
  </div>
  <div>
    <app-textarea
      name="comments"
      id="comments"
      label="Comments (Required)"
      placeholder="Enter required comments..."
      [formControl]="textareaForm.controls.comments"
    />
  </div>
</form>

// In component class:
textareaForm = new FormGroup({
  description: new FormControl(''),
  comments: new FormControl('', [Validators.required]),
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
    { field: 'name', headerName: 'Name' },
    { field: 'age', headerName: 'Age', width: 100 },
    { field: 'email', headerName: 'Email', flex: 1 },
    {
      cellRenderer: ButtonCellRenderer,
      cellRendererParams: {
        text: 'Edit',
        classes: 'btn-sm',
      },
      filter: false,
      resizable: false,
      sortable: false,
      maxWidth: 100,
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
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
