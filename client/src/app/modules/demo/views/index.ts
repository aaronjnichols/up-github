import { DatePipe, DOCUMENT, JsonPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { type JSONContent } from '@tiptap/core';
import { ColDef } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { ButtonCellRenderer } from 'app/components/button/button-cell-renderer';
import { Card, type CardType } from 'app/components/card/card';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { ClipboardButton } from 'app/components/clipboard-button/clipboard-button';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { DateRangePicker } from 'app/components/date-range-picker/date-range-picker';
import { DateTimeSelect } from 'app/components/date-time-select/date-time-select';
import { DetailItem } from 'app/components/detail-item/detail-item';
import { DrawerItem } from 'app/components/drawer-item/drawer-item';
import { DropDown } from 'app/components/dropdown/dropdown';
import { FileInput } from 'app/components/file-input/file-input';
import { Icon, type IconCode } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { PdfViewer } from 'app/components/pdf-viewer/pdf-viewer';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { Table } from 'app/components/table/table';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { Highlight, HighlightModule } from 'ngx-highlightjs';
import {
  buildBreakingErrorMockDefinition,
  type BreakingErrorMockKind,
  type BreakingErrorMockResultBase,
} from './breaking-error-mocks';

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

type DemoGroupItem = {
  id: string;
  shortTitle: string;
  title: string;
};

type DemoGroup = {
  description: string;
  iconCode: IconCode;
  id: string;
  items: DemoGroupItem[];
  label: string;
  title: string;
};

function escapePdfText(value: string) {
  return value.replace(/\\/g, '\\\\').replace(/\(/g, '\\(').replace(/\)/g, '\\)');
}

function normalizeSearch(value: string) {
  return value.trim().toLowerCase();
}

function createDemoPdfUrl() {
  const content = [
    'BT',
    '/F1 24 Tf',
    '72 720 Td',
    `(${escapePdfText('Atwell PDF Viewer Demo')}) Tj`,
    '0 -36 Td',
    '/F1 14 Tf',
    `(${escapePdfText('Use the controls to zoom, pan, and move between pages.')}) Tj`,
    '0 -24 Td',
    `(${escapePdfText('This document is generated locally for the component showcase.')}) Tj`,
    'ET',
  ].join('\n');
  const objects = [
    '<< /Type /Catalog /Pages 2 0 R >>',
    '<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
    '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>',
    `<< /Length ${content.length} >>\nstream\n${content}\nendstream`,
    '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>',
  ];
  const offsets = [0];
  let pdf = '%PDF-1.4\n';

  for (const [index, object] of objects.entries()) {
    offsets.push(pdf.length);
    pdf += `${index + 1} 0 obj\n${object}\nendobj\n`;
  }

  const startXref = pdf.length;
  pdf += `xref
0 ${objects.length + 1}
0000000000 65535 f
`;

  for (const offset of offsets.slice(1)) {
    pdf += `${offset.toString().padStart(10, '0')} 00000 n \n`;
  }

  pdf += `trailer
<< /Size ${objects.length + 1} /Root 1 0 R >>
startxref
${startXref}
%%EOF`;

  return URL.createObjectURL(new Blob([pdf], { type: 'application/pdf' }));
}

@Component({
  selector: 'app-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Button,
    Card,
    Checkbox,
    ClipboardButton,
    DatePipe,
    DatePicker,
    DateRangePicker,
    DateTimeSelect,
    DetailItem,
    DrawerItem,
    DropDown,
    FileInput,
    FormsModule,
    Highlight,
    HighlightModule,
    Icon,
    InputText,
    JsonPipe,
    Modal,
    NavBar,
    PageComponent,
    PdfViewer,
    ReactiveFormsModule,
    RichTextEditor,
    Table,
    TextArea,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          pageTitle="Component Showcase"
          [showFeedback]="false"
          [showHelp]="false"></app-nav-bar>
      </ng-template>

      <div class="space-y-10 pt-6 pb-16">
        <div class="grid gap-10 xl:grid-cols-[18rem_minmax(0,1fr)]">
          <aside
            [class.hidden]="!hasVisibleResults() && !hasActiveSearch()"
            class="hidden xl:sticky xl:top-6 xl:block xl:self-start">
            <div class="space-y-6">
              <div class="rounded-2xl border border-base-300 bg-base-100 p-5 shadow-lg">
                <div class="space-y-4">
                  <label
                    for="demo-search"
                    class="text-[11px] font-semibold tracking-[0.3em] uppercase opacity-60">
                    Filter Demos
                  </label>
                  <div class="relative">
                    <app-icon
                      iconCode="search"
                      class="pointer-events-none absolute top-1/2 left-4 -translate-y-1/2 text-lg opacity-50" />
                    <input
                      id="demo-search"
                      type="search"
                      [formControl]="demoSearchControl"
                      placeholder="Search buttons, tables..."
                      class="h-11 w-full rounded-xl border border-base-300 bg-base-100 pr-10 pl-11 text-sm transition outline-none focus:border-primary" />
                    @if (hasActiveSearch()) {
                      <button
                        type="button"
                        (click)="clearSearch()"
                        class="absolute top-1/2 right-2 flex h-7 w-7 -translate-y-1/2 items-center justify-center rounded-full bg-base-200 transition hover:bg-base-300">
                        <app-icon iconCode="close" class="text-xs"></app-icon>
                      </button>
                    }
                  </div>
                  @if (hasActiveSearch()) {
                    <p class="text-[11px] leading-relaxed opacity-60">
                      Showing {{ demoEntryCount() }} demos in {{ demoGroupCount() }} groups.
                    </p>
                  }
                </div>
              </div>

              <div class="rounded-2xl border border-base-300 bg-base-100 p-5 shadow-lg">
                <p class="text-[11px] font-semibold tracking-[0.32em] uppercase opacity-50">
                  Quick Index
                </p>
                <div class="mt-5 space-y-5">
                  @for (group of filteredDemoGroups(); track group.id) {
                    <div class="space-y-3">
                      <button
                        type="button"
                        (click)="scrollToSection(group.id)"
                        class="flex items-center justify-between rounded-xl border border-base-300 px-3 py-3 transition hover:border-primary hover:text-primary">
                        <span class="flex items-center gap-3 text-sm font-semibold">
                          <app-icon [iconCode]="group.iconCode" class="text-lg"></app-icon>
                          {{ group.title }}
                        </span>
                        <span
                          class="rounded-full bg-base-200 px-2 py-1 text-[11px] tracking-[0.24em] uppercase">
                          {{ group.items.length }}
                        </span>
                      </button>
                      <div class="flex flex-wrap gap-2">
                        @for (item of group.items; track item.id) {
                          <button
                            type="button"
                            (click)="scrollToSection(item.id)"
                            class="rounded-full bg-base-200 px-3 py-1.5 text-[11px] font-medium transition hover:bg-primary hover:text-primary-content">
                            {{ item.shortTitle }}
                          </button>
                        }
                      </div>
                    </div>
                  }
                </div>
              </div>
            </div>
          </aside>

          @if (!hasVisibleResults()) {
            <div
              class="rounded-2xl border border-dashed border-base-300 bg-base-100 p-10 text-center shadow-sm">
              <div class="mx-auto flex max-w-md flex-col items-center gap-4">
                <div
                  class="flex h-14 w-14 items-center justify-center rounded-full bg-base-200 text-primary">
                  <app-icon iconCode="search_off" class="text-2xl"></app-icon>
                </div>
                <h2 class="font-serif text-3xl font-semibold">No matching demos</h2>
                <p class="text-sm leading-6 opacity-70">
                  Try a broader keyword or clear the filter to bring the full component catalog
                  back.
                </p>
                <button
                  type="button"
                  (click)="clearSearch()"
                  class="rounded-full bg-primary px-5 py-3 text-sm font-semibold text-primary-content transition hover:opacity-90">
                  Clear Filter
                </button>
              </div>
            </div>
          }

          <div class="space-y-12">
            <section
              id="actions-feedback"
              [class.hidden]="!isGroupVisible('actions-feedback')"
              class="scroll-mt-32 rounded-2xl border border-base-300 bg-base-100 p-6">
              <div class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
                <div class="space-y-3">
                  <div
                    class="inline-flex items-center gap-2 rounded-full bg-base-200 px-4 py-2 text-[11px] font-semibold tracking-[0.32em] uppercase">
                    <app-icon iconCode="ads_click" class="text-lg text-primary" />
                    Actions & Feedback
                  </div>
                  <h2 class="font-serif text-3xl font-semibold tracking-tight">
                    Primary interactions, overlays, and user responses
                  </h2>
                  <p class="max-w-3xl text-sm leading-7 opacity-70">
                    The gallery below covers the components used when users click, confirm, submit,
                    dismiss, or need fast feedback.
                  </p>
                </div>
                <p class="max-w-sm text-sm leading-6 opacity-70">
                  Buttons, modal flows, notifications, and clipboard actions.
                </p>
              </div>
            </section>

            <section id="buttons" [class.hidden]="!isDemoVisible('buttons')" class="scroll-mt-32">
              <app-card title="Button Component">
                <p class="mb-4 text-sm">Buttons with different colors and styles</p>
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
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonColorCode" language="xml"></code></pre>
                </details>
                <div class="divider"></div>
                <p class="mb-4 text-sm">Buttons with icons</p>
                <div class="flex flex-wrap gap-4">
                  <app-button text="Add Item" color="Primary" icon="add" />
                  <app-button text="Delete" color="Error" icon="delete" />
                  <app-button text="Save" color="Success" icon="save" />
                  <app-button text="Edit" color="Info" icon="edit" />
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonIconCode" language="xml"></code></pre>
                </details>
                <div class="divider"></div>
                <p class="mb-4 text-sm">Loading Buttons</p>
                <div class="flex flex-col gap-y-4">
                  <app-button
                    color="Primary"
                    [text]="intervalBoolean() ? 'Saving' : 'Save'"
                    [loading]="intervalBoolean()"
                    [disabled]="intervalBoolean()" />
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
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonLoadingCode" language="xml"></code></pre>
                </details>
                <div class="divider"></div>
                <p class="mb-4 text-sm">Disabled button</p>
                <div class="flex flex-wrap gap-4">
                  <app-button text="Disabled Button" color="Primary" [disabled]="true" />
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="buttonDisabledCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="navigation-structure"
              [class.hidden]="!isGroupVisible('navigation-structure')"
              class="scroll-mt-32 rounded-2xl border border-base-300 bg-base-100 p-6">
              <div class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
                <div class="space-y-3">
                  <div
                    class="inline-flex items-center gap-2 rounded-full bg-base-200 px-4 py-2 text-[11px] font-semibold tracking-[0.32em] uppercase">
                    <app-icon iconCode="category" class="text-lg text-primary" />
                    Navigation & Structure
                  </div>
                  <h2 class="font-serif text-3xl font-semibold tracking-tight">
                    Layout framing, wayfinding, and visual markers
                  </h2>
                  <p class="max-w-3xl text-sm leading-7 opacity-70">
                    These demos cover the building blocks that shape screens and help users orient
                    themselves inside the application shell.
                  </p>
                </div>
                <p class="max-w-sm text-sm leading-6 opacity-70">
                  Cards, drawer items, icons, and detail display patterns.
                </p>
              </div>
            </section>

            <section id="cards" [class.hidden]="!isDemoVisible('cards')" class="scroll-mt-32">
              <app-card title="Card Component">
                <p class="mb-4 text-sm">CardType visual variants</p>
                <div class="grid gap-4 md:grid-cols-3">
                  @for (cardType of cardTypes(); track cardType) {
                    <app-card [title]="cardTypeTitle(cardType)" [type]="cardType" classes="h-full">
                      <p class="text-sm">
                        The current type is <span class="font-semibold">{{ cardType }}</span
                        >.
                      </p>
                      <p class="text-sm">
                        Use this variant to match different layout and emphasis needs.
                      </p>
                    </app-card>
                  }
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="cardTypeCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="inputs-pickers"
              [class.hidden]="!isGroupVisible('inputs-pickers')"
              class="scroll-mt-32 rounded-2xl border border-base-300 bg-base-100 p-6">
              <div class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
                <div class="space-y-3">
                  <div
                    class="inline-flex items-center gap-2 rounded-full bg-base-200 px-4 py-2 text-[11px] font-semibold tracking-[0.32em] uppercase">
                    <app-icon iconCode="tune" class="text-lg text-primary" />
                    Inputs & Pickers
                  </div>
                  <h2 class="font-serif text-3xl font-semibold tracking-tight">
                    Form controls collected into a single scanning lane
                  </h2>
                  <p class="max-w-3xl text-sm leading-7 opacity-70">
                    Text entry, date selection, filtering, uploads, and multi-select flows are
                    grouped so you can compare input patterns quickly.
                  </p>
                </div>
                <p class="max-w-sm text-sm leading-6 opacity-70">
                  Checkboxes, fields, textareas, pickers, dropdowns, and file uploads.
                </p>
              </div>
            </section>

            <section
              id="checkboxes"
              [class.hidden]="!isDemoVisible('checkboxes')"
              class="scroll-mt-32">
              <app-card title="Checkbox Component">
                <p class="mb-4 text-sm">Checkbox form controls</p>
                <div class="flex gap-8">
                  <form [formGroup]="checkboxForm" class="space-y-3">
                    <app-checkbox
                      name="option1"
                      id="checkbox1"
                      [formControl]="checkboxForm.controls.option1"
                      label="Option 1" />
                    <app-checkbox
                      name="option2"
                      id="checkbox2"
                      [formControl]="checkboxForm.controls.option2"
                      label="Option 2" />
                    <app-checkbox
                      name="option3"
                      id="checkbox3"
                      [formControl]="checkboxForm.controls.option3"
                      label="Option 3" />
                  </form>
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre class="m-0 mt-2 flex gap-4 overflow-x-auto rounded-lg">
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="checkboxCodeHtml" language="xml"></code>
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="checkboxCodeTs" language="typescript"></code>
              </pre>
                </details>
              </app-card>
            </section>

            <section id="inputs" [class.hidden]="!isDemoVisible('inputs')" class="scroll-mt-32">
              <app-card title="Input Text Component">
                <p class="mb-4 text-sm">Text input field</p>
                <form [formGroup]="inputForm" class="flex w-64 flex-col gap-y-4">
                  <app-input-text
                    name="username"
                    id="username"
                    label="Username"
                    [formControl]="inputForm.controls.username" />
                  <app-input-text
                    name="email"
                    id="email"
                    label="Email"
                    [formControl]="inputForm.controls.email"
                    emailError="Enter a valid email please" />
                  <app-input-text [formControl]="inputForm.controls.fullName" label="Full Name" />
                </form>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="inputTextCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="textareas"
              [class.hidden]="!isDemoVisible('textareas')"
              class="scroll-mt-32">
              <app-card title="Textarea Component">
                <p class="mb-4 text-sm">Multi-line text input field</p>
                <form [formGroup]="textareaForm" class="max-w-md space-y-3">
                  <app-textarea
                    name="comments"
                    id="comments"
                    label="Comments (Required)"
                    placeholder="Enter required comments..."
                    [formControl]="textareaForm.controls.comments" />
                </form>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="textareaCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="date-range"
              [class.hidden]="!isDemoVisible('date-range')"
              class="scroll-mt-32">
              <app-card title="Date Range Picker Component">
                <p class="mb-4 text-sm">Select a date range with calendar</p>
                <div class="max-w-md">
                  <app-date-range-picker
                    placeholder="Select Date Range"
                    (dateRangeSelected)="onDateRangeSelected($event)" />
                  @if (selectedDateRange()) {
                    <p class="mt-3 text-sm">
                      Selected: {{ selectedDateRange()!.startDate | date: 'short' }} -
                      {{ selectedDateRange()!.endDate | date: 'short' }}
                    </p>
                  }
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="dateRangePickerCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="date-time"
              [class.hidden]="!isDemoVisible('date-time')"
              class="scroll-mt-32">
              <app-card title="Date Time Select Component">
                <p class="mb-4 text-sm">Select start and end date/time</p>
                <div class="max-w-md">
                  <app-date-time-select
                    (datesChanged)="onDatesChanged($event)"></app-date-time-select>
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="dateTimeSelectCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="dropdowns"
              [class.hidden]="!isDemoVisible('dropdowns')"
              class="scroll-mt-32">
              <app-card title="Dropdown Component">
                <p class="mb-4 text-sm">Searchable dropdown with virtual scrolling</p>
                <div class="max-w-md">
                  <app-dropdown
                    [items]="dropdownItems"
                    [selectedItem]="selectedDropdownItem()"
                    [clearable]="true"
                    placeholder="Select an item"
                    (selectionChange)="onDropdownChange($event)"
                    (cleared)="onDropdownCleared()">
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
                <div class="divider"></div>
                <p class="mb-4 text-sm">Multi-select dropdown with checkboxes</p>
                <div class="max-w-md">
                  <app-dropdown
                    [items]="dropdownItems"
                    [selectedItem]="selectedDropdownItems()"
                    [multiple]="true"
                    [itemSize]="72"
                    [clearable]="true"
                    placeholder="Select one or more items"
                    (selectionChange)="onMultiDropdownChange($event)"
                    (cleared)="onMultiDropdownCleared()">
                    <ng-template #selected let-items>
                      @if (items.length === 1) {
                        <span>{{ items[0].name }}</span>
                      } @else {
                        <span>{{ items.length }} selected</span>
                      }
                    </ng-template>
                    <ng-template #item let-item let-selected="selected">
                      <div class="px-4 py-3">
                        <div class="font-medium">{{ item.name }}</div>
                        <div class="text-sm opacity-70">{{ item.description }}</div>
                      </div>
                    </ng-template>
                  </app-dropdown>
                  @if (selectedDropdownItems().length > 0) {
                    <p class="mt-3 text-sm">Selected: {{ selectedDropdownItemsLabel() }}</p>
                  }
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="dropdownCode" language="xml"></code></pre>
                </details>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Multi-Select Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="dropdownMultiCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section id="modals" [class.hidden]="!isDemoVisible('modals')" class="scroll-mt-32">
              <app-card title="Modal Component">
                <p class="mb-4 text-sm">Dialog modal with overlay</p>
                <app-button text="Open Modal" color="Primary" (click)="modalVisible.set(true)" />
                <app-modal [(visible)]="modalVisible" title="Demo Modal">
                  <div class="space-y-4">
                    <p>This is a modal dialog with customizable content.</p>
                    <app-dropdown
                      [items]="dropdownItems"
                      placeholder="Select an item inside modal"
                      (selectionChange)="onDropdownChange($event)">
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
                    <p>Click outside or press ESC to close.</p>
                  </div>
                  <ng-template #footer>
                    <div class="flex justify-end gap-2">
                      <app-button text="Close" color="Neutral" (click)="modalVisible.set(false)" />
                      <app-button
                        text="Confirm"
                        color="Primary"
                        (click)="modalVisible.set(false)" />
                    </div>
                  </ng-template>
                </app-modal>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="modalCode" language="xml"></code></pre>
                </details>
                <div class="divider"></div>
                <p class="mb-4 text-sm">Modal with form and submit button in footer</p>
                <app-button
                  text="Open Form Modal"
                  color="Primary"
                  (click)="modalFormVisible.set(true)" />
                <app-modal [(visible)]="modalFormVisible" title="Form Example">
                  <form
                    id="demoModalForm"
                    #myForm="ngForm"
                    [formGroup]="modalFormGroup"
                    (ngSubmit)="onFormSubmit()"
                    class="space-y-4">
                    <app-input-text
                      name="firstName"
                      id="firstName"
                      label="First Name"
                      [formControl]="modalFormGroup.controls.firstName" />
                    <app-input-text
                      name="email"
                      id="modalEmail"
                      label="Email"
                      [formControl]="modalFormGroup.controls.email"
                      emailError="Enter a valid email please" />
                  </form>
                  <ng-template #footer>
                    <div class="flex justify-end gap-2">
                      <app-button
                        text="Cancel"
                        color="Neutral"
                        (click)="modalFormVisible.set(false)" />
                      <app-button
                        text="Submit"
                        color="Primary"
                        type="submit"
                        form="demoModalForm" />
                    </div>
                  </ng-template>
                </app-modal>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre class="m-0 mt-2 flex gap-4 overflow-x-auto rounded-lg">
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="modalFormCode" language="xml"></code>
                <code class="block p-4 text-sm leading-relaxed w-1/2" [highlight]="modalFormCodeTs" language="typescript"></code>
              </pre>
                </details>
              </app-card>
            </section>

            <section
              id="data-documents"
              [class.hidden]="!isGroupVisible('data-documents')"
              class="scroll-mt-32 rounded-2xl border border-base-300 bg-base-100 p-6">
              <div class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
                <div class="space-y-3">
                  <div
                    class="inline-flex items-center gap-2 rounded-full bg-base-200 px-4 py-2 text-[11px] font-semibold tracking-[0.32em] uppercase">
                    <app-icon iconCode="table_view" class="text-lg text-primary" />
                    Data & Documents
                  </div>
                  <h2 class="font-serif text-3xl font-semibold tracking-tight">
                    Heavy-content demos grouped for side-by-side evaluation
                  </h2>
                  <p class="max-w-3xl text-sm leading-7 opacity-70">
                    When you need information-dense surfaces, document previews, or content
                    authoring, this cluster gives them more obvious separation from simple controls.
                  </p>
                </div>
                <p class="max-w-sm text-sm leading-6 opacity-70">
                  Tables, PDF viewing, and rich text editing surfaces.
                </p>
              </div>
            </section>

            <section id="tables" [class.hidden]="!isDemoVisible('tables')" class="scroll-mt-32">
              <app-card title="Table Component">
                <p class="mb-4 text-sm">Data grid with sorting, filtering, and pagination</p>
                <app-table [rowData]="tableData" [columnDefs]="columnDefs" />
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="tableCode" language="typescript"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="drawer-items"
              [class.hidden]="!isDemoVisible('drawer-items')"
              class="scroll-mt-32">
              <app-card title="Drawer Item Component">
                <p class="mb-4 text-sm">Navigation drawer items</p>
                <div class="max-w-md rounded-lg bg-base-200 p-4">
                  <ul>
                    <app-drawer-item
                      href="/home"
                      text="Home"
                      iconCode="home"
                      routeCode="home"
                      title="Go to Home"
                      [showText]="true"
                      description="Navigate to the homepage" />
                    <app-drawer-item
                      href="/settings"
                      text="Settings"
                      iconCode="settings"
                      routeCode="settings"
                      title="Go to Settings"
                      [showText]="true"
                      description="Adjust your preferences" />
                    <app-drawer-item
                      href="/profile"
                      text="Profile"
                      iconCode="person"
                      routeCode="profile"
                      title="Go to Profile"
                      [showText]="true"
                      description="View and edit your profile" />
                  </ul>
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="drawerItemCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="date-picker"
              [class.hidden]="!isDemoVisible('date-picker')"
              class="scroll-mt-32">
              <app-card title="Date Picker Component">
                <p class="mb-4 text-sm">Simple native date picker</p>
                <div class="max-w-xs">
                  <app-date-picker id="demo-date-picker" [(value)]="datePickerValue" />
                  <p class="mt-2 text-sm">Selected: {{ datePickerValue() }}</p>
                </div>
              </app-card>
            </section>

            <section
              id="file-inputs"
              [class.hidden]="!isDemoVisible('file-inputs')"
              class="scroll-mt-32">
              <app-card title="File Input Component">
                <p class="mb-4 text-sm">Custom styled file input</p>
                <div class="max-w-md">
                  <app-file-input (fileSelected)="onFilesSelected($event)" />
                  <ul class="mt-2 text-sm">
                    @for (file of selectedFiles(); track file.name) {
                      <li>{{ file.name }}</li>
                    }
                  </ul>
                </div>
              </app-card>
            </section>

            <section
              id="clipboard"
              [class.hidden]="!isDemoVisible('clipboard')"
              class="scroll-mt-32">
              <app-card title="Clipboard Button Component">
                <p class="mb-4 text-sm">Button that copies text to clipboard</p>
                <div class="flex items-center gap-4">
                  <span class="rounded bg-base-200 px-2 py-1 font-mono">Text to copy</span>
                  <app-clipboard-button text="Copy" textToCopy="Text to copy" />
                </div>
              </app-card>
            </section>

            <section
              id="pdf-viewer"
              [class.hidden]="!isDemoVisible('pdf-viewer')"
              class="scroll-mt-32">
              <app-card title="PDF Viewer Component">
                <p class="mb-4 text-sm">PDF document viewer with paging, zoom, and drag-to-pan</p>
                <div
                  class="h-[42rem] overflow-hidden rounded-lg border border-base-300 bg-base-100 p-4">
                  <app-pdf-viewer [url]="demoPdfUrl" />
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="pdfViewerCode" language="typescript"></code></pre>
                </details>
              </app-card>
            </section>

            <section id="icons" [class.hidden]="!isDemoVisible('icons')" class="scroll-mt-32">
              <app-card title="Icon Component">
                <p class="mb-4 text-sm">Material symbols and app-specific icons</p>
                <div class="flex flex-wrap gap-8">
                  <div class="flex flex-col items-center gap-1">
                    <app-icon iconCode="home" class="text-3xl" />
                    <span class="text-xs">home</span>
                  </div>
                  <div class="flex flex-col items-center gap-1">
                    <app-icon iconCode="search" class="text-3xl text-primary" />
                    <span class="text-xs">search</span>
                  </div>
                  <div class="flex flex-col items-center gap-1">
                    <app-icon iconCode="settings" class="text-3xl text-secondary" />
                    <span class="text-xs">settings</span>
                  </div>
                  <div class="flex flex-col items-center gap-1">
                    <app-icon iconCode="adp" class="h-8 w-8" />
                    <span class="text-xs">adp</span>
                  </div>
                  <div class="flex flex-col items-center gap-1">
                    <app-icon iconCode="vision" class="h-8 w-8" />
                    <span class="text-xs">vision</span>
                  </div>
                </div>
              </app-card>
            </section>

            <section
              id="detail-items"
              [class.hidden]="!isDemoVisible('detail-items')"
              class="scroll-mt-32">
              <app-card title="Detail Item Component">
                <p class="mb-4 text-sm">Key-value pair display</p>
                <dl class="grid grid-cols-2 gap-4">
                  <app-detail-item itemTitle="Status" itemValue="Active" />
                  <app-detail-item itemTitle="Last Updated" itemValue="2025-12-26" />
                  <app-detail-item itemTitle="Created By" itemValue="John Doe" />
                  <app-detail-item itemTitle="Priority" itemValue="High" />
                </dl>
              </app-card>
            </section>

            <section
              id="design-tokens"
              [class.hidden]="!isGroupVisible('design-tokens')"
              class="scroll-mt-32 rounded-2xl border border-base-300 bg-base-100 p-6">
              <div class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
                <div class="space-y-3">
                  <div
                    class="inline-flex items-center gap-2 rounded-full bg-base-200 px-4 py-2 text-[11px] font-semibold tracking-[0.32em] uppercase">
                    <app-icon iconCode="palette" class="text-lg text-primary" />
                    Design Tokens
                  </div>
                  <h2 class="font-serif text-3xl font-semibold tracking-tight">
                    Visual references separated from interactive demos
                  </h2>
                  <p class="max-w-3xl text-sm leading-7 opacity-70">
                    Color treatments and brand swatches are easier to compare when they are gathered
                    into their own lane instead of mixed into component behavior examples.
                  </p>
                </div>
                <p class="max-w-sm text-sm leading-6 opacity-70">
                  Text utility colors and Atwell brand swatches.
                </p>
              </div>
            </section>

            <section
              id="text-colors"
              [class.hidden]="!isDemoVisible('text-colors')"
              class="scroll-mt-32">
              <app-card>
                <h2 class="mb-4 text-2xl font-bold">Text Colors</h2>
                <p class="mb-4 text-sm">Text displayed in different colors</p>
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
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="textColorsCode" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section id="toasts" [class.hidden]="!isDemoVisible('toasts')" class="scroll-mt-32">
              <app-card>
                <h2 class="mb-4 text-2xl font-bold">Toast Notifications</h2>
                <p class="mb-4 text-sm">
                  Non-intrusive notifications that appear in the bottom-right corner.
                </p>
                <div class="flex flex-wrap gap-4">
                  <app-button
                    text="Success Toast"
                    color="Success"
                    (click)="
                      toastService.success('Success', 'Operation completed successfully!')
                    " />
                  <app-button
                    text="Error Toast"
                    color="Error"
                    (click)="toastService.error('Error', 'Something went wrong.')" />
                  <app-button
                    text="Warning Toast"
                    color="Warning"
                    (click)="toastService.warning('Warning', 'Please check your inputs.')" />
                  <app-button
                    text="Info Toast"
                    color="Info"
                    (click)="toastService.info('Information', 'Your session will expire soon.')" />
                  <app-button
                    text="Custom Duration (10s)"
                    color="Neutral"
                    (click)="
                      toastService.info('Long Toast', 'This will stay for 10 seconds.', {
                        duration: 10000,
                      })
                    " />
                  <app-button
                    text="Dismiss All"
                    color="Error"
                    classes="btn-outline"
                    (click)="toastService.dismissAll()" />
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="toastCode" language="typescript"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="breaking-error-alerts"
              [class.hidden]="!isDemoVisible('breaking-error-alerts')"
              class="scroll-mt-32">
              <app-card>
                <h2 class="mb-4 text-2xl font-bold">Breaking Error Alert Mocks</h2>
                <p class="mb-4 text-sm">
                  Triggers mock production-style errors through the breaking error logging pipeline.
                </p>
                <div class="flex flex-wrap gap-4">
                  <app-button
                    text="Mock Frontend Breaking Error"
                    color="Warning"
                    (click)="triggerFrontendBreakingErrorMock()" />
                  <app-button
                    text="Mock Backend 500 Error"
                    color="Error"
                    (click)="triggerBackendBreakingErrorMock()" />
                </div>
                @if (breakingErrorMockResult(); as result) {
                  <div class="mt-4 rounded-lg border border-base-300 bg-base-200 p-4 text-sm">
                    <p class="font-semibold">
                      Last mock: {{ result.kind }} ({{ result.errorCode }})
                    </p>
                    <p class="mt-1">
                      Category: {{ result.category }} |
                      @if (result.status) {
                        Status: {{ result.status }} |
                      }
                      PostStatus: {{ result.responseStatus }} | Notification:
                      {{ result.notificationExpectation }} | TimestampUtc: {{ result.timestampUtc }}
                    </p>
                    <p class="mt-1">PostedToLogs: {{ result.posted ? 'yes' : 'no' }}</p>
                    <p class="mt-1">Scenario: {{ result.testScenario }}</p>
                    <p class="mt-1 break-all">{{ result.message }}</p>
                  </div>
                }
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="breakingErrorAlertCode" language="typescript"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="rich-text-editor"
              [class.hidden]="!isDemoVisible('rich-text-editor')"
              class="scroll-mt-32">
              <app-card title="Rich Text Editor Component">
                <p class="mb-4 text-sm">Full-featured rich text editor with toolbar</p>
                <div class="space-y-6">
                  <app-rich-text-editor
                    [formControl]="richTextForm.controls.content"
                    label="Rich Text Editor"
                    placeholder="Start typing something amazing..."
                    [minHeight]="200" />

                  <details class="rounded-lg bg-base-200 p-4">
                    <summary class="cursor-pointer font-semibold select-none">JSON Output</summary>
                    <pre
                      class="mt-4 overflow-x-auto text-xs"><code>{{ richTextValue() | json }}</code></pre>
                  </details>
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre class="m-0 mt-2 flex gap-4 overflow-x-auto rounded-lg">
                <code class="block w-1/2 p-4 text-sm leading-relaxed" [highlight]="richTextCodeHtml" language="xml"></code>
                <code class="block w-1/2 p-4 text-sm leading-relaxed" [highlight]="richTextCodeTs" language="typescript"></code>
              </pre>
                </details>
              </app-card>
            </section>

            <section
              id="rich-text-read-only"
              [class.hidden]="!isDemoVisible('rich-text-editor')"
              class="scroll-mt-32">
              <app-card>
                <p class="mb-4 text-sm">Editor with read-only mode enabled</p>
                <div class="space-y-6">
                  <app-rich-text-editor
                    [value]="richTextValue()"
                    [readOnly]="true"
                    [minHeight]="150" />
                </div>
                <details class="mt-4">
                  <summary
                    class="mb-2 cursor-pointer rounded-lg bg-base-200 p-2 font-semibold select-none">
                    View Code
                  </summary>
                  <pre
                    class="m-0 mt-2 overflow-x-auto rounded-lg"><code class="block p-4 text-sm leading-relaxed" [highlight]="richTextReadOnlyCodeHtml" language="xml"></code></pre>
                </details>
              </app-card>
            </section>

            <section
              id="atwell-colors"
              [class.hidden]="!isDemoVisible('atwell-colors')"
              class="scroll-mt-32">
              <app-card>
                <h2 class="mb-4 text-2xl font-bold">Atwell Colors</h2>
                <p class="mb-6 text-sm">Color swatches with CSS class names</p>

                <div class="space-y-8">
                  <div>
                    <h3 class="mb-4 text-lg font-semibold">Primary Colors</h3>
                    <div class="grid grid-cols-3 gap-4">
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-red shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-red</span>
                      </div>
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-blue shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-blue</span>
                      </div>
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-gray shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-gray</span>
                      </div>
                    </div>
                  </div>

                  <div>
                    <h3 class="mb-4 text-lg font-semibold">Secondary Colors</h3>
                    <div class="grid grid-cols-3 gap-4">
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-dark-blue shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-dark-blue</span>
                      </div>
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-light-blue shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-light-blue</span>
                      </div>
                      <div class="flex flex-col items-center">
                        <div class="mb-2 h-32 w-32 rounded-lg bg-atwell-yellow shadow"></div>
                        <span class="text-center font-mono text-xs">bg-atwell-yellow</span>
                      </div>
                    </div>
                  </div>
                </div>
              </app-card>
            </section>
          </div>
        </div>
      </div>
    </app-page>
  `,
})
export default class Demo implements OnInit, OnDestroy {
  private readonly document = inject(DOCUMENT);
  private readonly telemetryContextService = inject(TelemetryContextService);
  protected readonly toastService = inject(ToastService);
  private intervalId: number | null = null;

  ngOnInit(): void {
    const hash = this.document.defaultView?.location.hash.replace('#', '');
    if (hash) {
      this.document.defaultView?.requestAnimationFrame(() => this.scrollToSection(hash, false));
    }

    this.intervalId = setInterval(() => {
      this.intervalBoolean.update((value) => !value);
    }, 5000);
  }

  ngOnDestroy(): void {
    if (this.intervalId) {
      clearInterval(this.intervalId);
    }

    URL.revokeObjectURL(this.demoPdfUrl);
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
  protected readonly richTextForm = new FormGroup({
    content: new FormControl<JSONContent | null>(null),
  });
  protected readonly richTextValue = toSignal(this.richTextForm.controls.content.valueChanges, {
    initialValue: this.richTextForm.controls.content.value,
  });
  protected readonly modalVisible = signal(false);
  protected readonly modalFormVisible = signal(false);
  protected readonly modalFormGroup = new FormGroup({
    firstName: new FormControl('', [Validators.required]),
    email: new FormControl('', [Validators.required, Validators.email]),
  });
  protected readonly demoSearchControl = new FormControl('', { nonNullable: true });
  protected readonly datePickerValue = signal('');
  protected readonly demoPdfUrl = createDemoPdfUrl();
  protected readonly selectedFiles = signal<File[]>([]);
  protected readonly selectedDateRange = signal<{ startDate: Date; endDate: Date } | null>(null);
  protected readonly breakingErrorMockResult = signal<
    | (BreakingErrorMockResultBase & {
        posted: boolean;
        responseStatus: number;
      })
    | null
  >(null);

  protected onFilesSelected(files: File[]) {
    this.selectedFiles.set(files);
  }

  protected async triggerFrontendBreakingErrorMock(): Promise<void> {
    await this.triggerBreakingErrorMock('frontend');
  }

  protected async triggerBackendBreakingErrorMock(): Promise<void> {
    await this.triggerBreakingErrorMock('backend');
  }

  private async triggerBreakingErrorMock(kind: BreakingErrorMockKind): Promise<void> {
    const mockDefinition = buildBreakingErrorMockDefinition(kind, Date.now());
    const postResult = await this.postBreakingLog(mockDefinition.request);
    this.breakingErrorMockResult.set({
      ...mockDefinition.result,
      posted: postResult.ok,
      responseStatus: postResult.status,
    });
    const displayName = kind === 'frontend' ? 'Frontend runtime' : 'Backend HTTP 500';
    if (postResult.ok) {
      this.toastService.success(
        'Breaking Error Posted',
        `${displayName} mock posted to /logs (status ${postResult.status}).`,
      );
      return;
    }

    this.toastService.error(
      'Breaking Error Post Failed',
      `${displayName} mock failed to post to /logs (status ${postResult.status}).`,
    );
  }

  private async postBreakingLog(input: {
    category: 'http' | 'runtime';
    data: Record<string, unknown>;
    message: string;
    operationName: string;
    query: Record<string, string>;
    source: string;
    timestampUtc: number;
  }): Promise<{ ok: boolean; status: number }> {
    this.telemetryContextService.setOperationContext(input.operationName, 'demo');
    this.telemetryContextService.recordAction('click', `Triggered ${input.operationName}`, {
      operationName: input.operationName,
    });
    const snapshot = this.telemetryContextService.getSnapshot();
    const queryString = new URLSearchParams(input.query).toString();
    const payload = {
      data: {
        breadcrumbs: this.telemetryContextService.getBreadcrumbs(),
        category: input.category,
        displayName: snapshot.displayName,
        environmentName: environment.environmentName ?? 'production',
        feature: snapshot.feature,
        isBreaking: true,
        normalizedRoute: snapshot.normalizedRoute,
        operationName: snapshot.operationName,
        sessionId: snapshot.sessionId,
        source: input.source,
        timestampUtc: input.timestampUtc,
        traceId: snapshot.traceId,
        userId: snapshot.userId,
        ...input.data,
      },
      level: 'error',
      message: input.message,
    };

    try {
      const response = await fetch(`${environment.apiUrl}/logs?${queryString}`, {
        body: JSON.stringify(payload),
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
        },
        method: 'POST',
      });
      return {
        ok: response.ok,
        status: response.status,
      };
    } catch {
      return {
        ok: false,
        status: 0,
      };
    }
  }

  protected clearSearch(): void {
    this.demoSearchControl.setValue('');
  }

  protected scrollToSection(sectionId: string, updateHash = true): void {
    const section = this.document.getElementById(sectionId);
    if (!section) {
      return;
    }

    section.scrollIntoView({ behavior: 'smooth', block: 'start' });

    if (!updateHash) {
      return;
    }

    const defaultView = this.document.defaultView;
    if (!defaultView) {
      return;
    }

    const url = `${defaultView.location.pathname}${defaultView.location.search}#${sectionId}`;
    defaultView.history.replaceState(defaultView.history.state, '', url);
  }

  protected isGroupVisible(groupId: string): boolean {
    return this.visibleGroupIds().has(groupId);
  }

  protected isDemoVisible(sectionId: string): boolean {
    return this.visibleDemoIds().has(sectionId);
  }

  protected readonly selectedDropdownItem = signal<DropdownItem | null>(null);
  protected readonly selectedDropdownItems = signal<DropdownItem[]>([]);
  protected readonly demoGroups = signal<DemoGroup[]>([
    {
      description: 'Buttons, modal flows, toast notifications, and clipboard actions.',
      iconCode: 'ads_click',
      id: 'actions-feedback',
      items: [
        { id: 'buttons', shortTitle: 'Buttons', title: 'Button Component' },
        { id: 'modals', shortTitle: 'Modals', title: 'Modal Component' },
        { id: 'toasts', shortTitle: 'Toasts', title: 'Toast Notifications' },
        {
          id: 'breaking-error-alerts',
          shortTitle: 'Error Mocks',
          title: 'Breaking Error Alert Mocks',
        },
        { id: 'clipboard', shortTitle: 'Clipboard', title: 'Clipboard Button Component' },
      ],
      label: 'Actions',
      title: 'Actions & Feedback',
    },
    {
      description: 'Checkboxes, text fields, pickers, dropdowns, and upload controls.',
      iconCode: 'tune',
      id: 'inputs-pickers',
      items: [
        { id: 'checkboxes', shortTitle: 'Checkboxes', title: 'Checkbox Component' },
        { id: 'inputs', shortTitle: 'Inputs', title: 'Input Text Component' },
        { id: 'textareas', shortTitle: 'Textarea', title: 'Textarea Component' },
        { id: 'date-range', shortTitle: 'Date Range', title: 'Date Range Picker Component' },
        { id: 'date-time', shortTitle: 'Date Time', title: 'Date Time Select Component' },
        { id: 'dropdowns', shortTitle: 'Dropdowns', title: 'Dropdown Component' },
        { id: 'date-picker', shortTitle: 'Date Picker', title: 'Date Picker Component' },
        { id: 'file-inputs', shortTitle: 'File Input', title: 'File Input Component' },
      ],
      label: 'Inputs',
      title: 'Inputs & Pickers',
    },
    {
      description: 'Cards, drawer items, iconography, and detail rows.',
      iconCode: 'category',
      id: 'navigation-structure',
      items: [
        { id: 'cards', shortTitle: 'Cards', title: 'Card Component' },
        { id: 'drawer-items', shortTitle: 'Drawer', title: 'Drawer Item Component' },
        { id: 'icons', shortTitle: 'Icons', title: 'Icon Component' },
        { id: 'detail-items', shortTitle: 'Details', title: 'Detail Item Component' },
      ],
      label: 'Structure',
      title: 'Navigation & Structure',
    },
    {
      description: 'Grid layouts, PDF previews, and editing surfaces.',
      iconCode: 'table_view',
      id: 'data-documents',
      items: [
        { id: 'tables', shortTitle: 'Table', title: 'Table Component' },
        { id: 'pdf-viewer', shortTitle: 'PDF', title: 'PDF Viewer Component' },
        { id: 'rich-text-editor', shortTitle: 'Editor', title: 'Rich Text Editor Component' },
      ],
      label: 'Data',
      title: 'Data & Documents',
    },
    {
      description: 'Text utility colors and Atwell brand swatches.',
      iconCode: 'palette',
      id: 'design-tokens',
      items: [
        { id: 'text-colors', shortTitle: 'Text', title: 'Text Colors' },
        { id: 'atwell-colors', shortTitle: 'Swatches', title: 'Atwell Colors' },
      ],
      label: 'Tokens',
      title: 'Design Tokens',
    },
  ]);
  protected readonly demoSearchQuery = toSignal(this.demoSearchControl.valueChanges, {
    initialValue: this.demoSearchControl.value,
  });
  protected readonly normalizedDemoSearchQuery = computed(() =>
    normalizeSearch(this.demoSearchQuery()),
  );
  protected readonly filteredDemoGroups = computed(() => {
    const query = this.normalizedDemoSearchQuery();

    if (!query) {
      return this.demoGroups();
    }

    return this.demoGroups().flatMap((group) => {
      const groupSearchBlob = normalizeSearch(
        [group.label, group.title, group.description].join(' '),
      );
      const matchingItems = group.items.filter((item) =>
        normalizeSearch([item.shortTitle, item.title, item.id].join(' ')).includes(query),
      );

      if (groupSearchBlob.includes(query)) {
        return [group];
      }

      if (matchingItems.length === 0) {
        return [];
      }

      return [{ ...group, items: matchingItems }];
    });
  });
  protected readonly visibleGroupIds = computed(
    () => new Set(this.filteredDemoGroups().map((group) => group.id)),
  );
  protected readonly visibleDemoIds = computed(
    () => new Set(this.filteredDemoGroups().flatMap((group) => group.items.map((item) => item.id))),
  );
  protected readonly demoEntryCount = computed(() =>
    this.filteredDemoGroups().reduce((count, group) => count + group.items.length, 0),
  );
  protected readonly demoGroupCount = computed(() => this.filteredDemoGroups().length);
  protected readonly hasActiveSearch = computed(() => this.normalizedDemoSearchQuery().length > 0);
  protected readonly hasVisibleResults = computed(() => this.filteredDemoGroups().length > 0);
  protected readonly cardTypes = signal<CardType[]>(['default', 'ghost', 'outlined']);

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

  protected readonly cardTypeCode = `<div class="grid gap-4 md:grid-cols-3">
  @for (cardType of cardTypes(); track cardType) {
    <app-card [title]="cardTypeTitle(cardType)" [type]="cardType" classes="h-full">
      <p class="text-sm">The current type is <span class="font-semibold">{{ cardType }}</span>.</p>
      <p class="text-sm">Use this variant to match different layout and emphasis needs.</p>
    </app-card>
  }
</div>

// In component class:
protected readonly cardTypes = signal<CardType[]>(['default', 'ghost', 'outlined']);

protected cardTypeTitle(type: CardType): string {
  return type.charAt(0).toUpperCase() + type.slice(1);
}`;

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

  protected readonly richTextCodeHtml = `<app-rich-text-editor
  [formControl]="richTextForm.controls.content"
  label="Rich Text Editor"
  placeholder="Start typing something amazing..."
  [minHeight]="200"
/>`;

  protected readonly richTextCodeTs = `protected readonly richTextForm = new FormGroup({
  content: new FormControl<JSONContent | null>(null),
});

protected readonly richTextValue = toSignal(
  this.richTextForm.controls.content.valueChanges,
  { initialValue: this.richTextForm.controls.content.value }
);`;

  protected readonly pdfViewerCode = `protected readonly demoPdfUrl = createDemoPdfUrl();

<div class="h-[42rem] overflow-hidden rounded-lg border border-base-300 bg-base-100 p-4">
  <app-pdf-viewer [url]="demoPdfUrl" />
</div>`;

  protected readonly richTextReadOnlyCodeHtml = `<app-rich-text-editor
  [value]="richTextValue()"
  [readOnly]="true"
  [minHeight]="150"
/>`;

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
  [selectedItem]="selectedDropdownItem()"
  [clearable]="true"
  placeholder="Select an item"
  (selectionChange)="onDropdownChange($event)"
  (cleared)="onDropdownCleared()"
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
  // ... more options
  { id: 40, name: 'Option 40', description: 'Fortieth option description' },
];

onDropdownChange(item: DropdownItem) {
  this.selectedDropdownItem.set(item);
}

onDropdownCleared() {
  this.selectedDropdownItem.set(null);
}`;

  protected readonly dropdownMultiCode = `<app-dropdown
  [items]="dropdownItems"
  [selectedItem]="selectedDropdownItems()"
  [multiple]="true"
  [itemSize]="72"
  [clearable]="true"
  placeholder="Select one or more items"
  (selectionChange)="onMultiDropdownChange($event)"
  (cleared)="onMultiDropdownCleared()"
>
  <ng-template #selected let-items>
    @if (items.length === 1) {
      <span>{{ items[0].name }}</span>
    } @else {
      <span>{{ items.length }} selected</span>
    }
  </ng-template>
  <ng-template #item let-item let-selected="selected">
    <div class="px-4 py-3">
      <div class="font-medium">{{ item.name }}</div>
      <div class="text-sm opacity-70">{{ item.description }}</div>
    </div>
  </ng-template>
</app-dropdown>
@if (selectedDropdownItems().length > 0) {
  <p class="mt-3 text-sm">Selected: {{ selectedDropdownItemsLabel() }}</p>
}

// In component class:
selectedDropdownItems = signal<DropdownItem[]>([]);

onMultiDropdownChange(items: DropdownItem | DropdownItem[]) {
  this.selectedDropdownItems.set(Array.isArray(items) ? items : [items]);
}

onMultiDropdownCleared() {
  this.selectedDropdownItems.set([]);
}

selectedDropdownItemsLabel() {
  return this.selectedDropdownItems().map((item) => item.name).join(', ');
}`;

  protected readonly modalCode = `<app-button text="Open Modal" color="Primary" (click)="modalVisible.set(true)" />
<app-modal [(visible)]="modalVisible" title="Demo Modal">
  <div class="space-y-4">
    <p>This is a modal dialog with customizable content.</p>
    <app-dropdown
      [items]="dropdownItems"
      placeholder="Select an item inside modal"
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
    <p>Click outside or press ESC to close.</p>
  </div>
  <ng-template #footer>
    <div class="flex justify-end gap-2">
      <app-button text="Close" color="Neutral" (click)="modalVisible.set(false)" />
      <app-button text="Confirm" color="Primary" (click)="modalVisible.set(false)" />
    </div>
  </ng-template>
</app-modal>

// In component class:
modalVisible = signal(false);`;

  protected readonly modalFormCode = `<app-button text="Open Form Modal" color="Primary" (click)="modalFormVisible.set(true)" />
<app-modal [(visible)]="modalFormVisible" title="Form Example">
  <form id="demoModalForm" #myForm="ngForm" [formGroup]="modalFormGroup" (ngSubmit)="onFormSubmit()" class="space-y-4">
    <app-input-text
      name="firstName"
      id="firstName"
      label="First Name"
      [formControl]="modalFormGroup.controls.firstName" />
    <app-input-text
      name="email"
      id="modalEmail"
      label="Email"
      [formControl]="modalFormGroup.controls.email"
      emailError="Enter a valid email please" />
  </form>
  <ng-template #footer>
    </div>
  </ng-template>
</app-modal>`;

  protected readonly modalFormCodeTs = `// In component class:
protected readonly modalFormVisible = signal(false);
protected readonly modalFormGroup = new FormGroup({
  firstName: new FormControl('', [Validators.required]),
  email: new FormControl('', [Validators.required, Validators.email]),
});

onFormSubmit(): void {
  if (this.modalFormGroup.valid) {
    console.log('Form submitted:', this.modalFormGroup.value);
    this.modalFormVisible.set(false);
    this.modalFormGroup.reset();
  }
}`;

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

  protected readonly toastCode = `// Inject the service
private readonly toastService = inject(ToastService);

// Trigger toasts
this.toastService.success('Success', 'Operation completed successfully!');
this.toastService.error('Error', 'Something went wrong.');
this.toastService.warning('Warning', 'Please check your inputs.');
this.toastService.info('Information', 'Your session will expire soon.');

// With custom duration
this.toastService.info('Long Toast', 'This will stay for 10 seconds.', {
  duration: 10000
});

// Dismiss all
this.toastService.dismissAll();`;

  protected readonly breakingErrorAlertCode = `import { buildBreakingErrorMockDefinition } from './breaking-error-mocks';

async triggerFrontendBreakingErrorMock(): Promise<void> {
  await this.triggerBreakingErrorMock('frontend');
}

async triggerBackendBreakingErrorMock(): Promise<void> {
  await this.triggerBreakingErrorMock('backend');
}

private async triggerBreakingErrorMock(kind: 'frontend' | 'backend'): Promise<void> {
  const mockDefinition = buildBreakingErrorMockDefinition(kind, Date.now());
  const postResult = await this.postBreakingLog(mockDefinition.request);
  this.breakingErrorMockResult.set({
    ...mockDefinition.result,
    posted: postResult.ok,
    responseStatus: postResult.status,
  });
  const displayName = kind === 'frontend' ? 'Frontend runtime' : 'Backend HTTP 500';
  if (postResult.ok) {
    this.toastService.success('Breaking Error Posted', \`\${displayName} mock posted to /logs (status \${postResult.status}).\`);
  } else {
    this.toastService.error('Breaking Error Post Failed', \`\${displayName} mock failed to post to /logs (status \${postResult.status}).\`);
  }
}`;

  protected readonly dropdownItems: DropdownItem[] = [
    { id: 1, name: 'Option 1', description: 'First option description' },
    { id: 2, name: 'Option 2', description: 'Second option description' },
    { id: 3, name: 'Option 3', description: 'Third option description' },
    { id: 4, name: 'Option 4', description: 'Fourth option description' },
    { id: 5, name: 'Option 5', description: 'Fifth option description' },
    { id: 6, name: 'Option 6', description: 'Sixth option description' },
    { id: 7, name: 'Option 7', description: 'Seventh option description' },
    { id: 8, name: 'Option 8', description: 'Eighth option description' },
    { id: 9, name: 'Option 9', description: 'Ninth option description' },
    { id: 10, name: 'Option 10', description: 'Tenth option description' },
    { id: 11, name: 'Option 11', description: 'Eleventh option description' },
    { id: 12, name: 'Option 12', description: 'Twelfth option description' },
    { id: 13, name: 'Option 13', description: 'Thirteenth option description' },
    { id: 14, name: 'Option 14', description: 'Fourteenth option description' },
    { id: 15, name: 'Option 15', description: 'Fifteenth option description' },
    { id: 16, name: 'Option 16', description: 'Sixteenth option description' },
    { id: 17, name: 'Option 17', description: 'Seventeenth option description' },
    { id: 18, name: 'Option 18', description: 'Eighteenth option description' },
    { id: 19, name: 'Option 19', description: 'Nineteenth option description' },
    { id: 20, name: 'Option 20', description: 'Twentieth option description' },
    { id: 21, name: 'Option 21', description: 'Twenty-first option description' },
    { id: 22, name: 'Option 22', description: 'Twenty-second option description' },
    { id: 23, name: 'Option 23', description: 'Twenty-third option description' },
    { id: 24, name: 'Option 24', description: 'Twenty-fourth option description' },
    { id: 25, name: 'Option 25', description: 'Twenty-fifth option description' },
    { id: 26, name: 'Option 26', description: 'Twenty-sixth option description' },
    { id: 27, name: 'Option 27', description: 'Twenty-seventh option description' },
    { id: 28, name: 'Option 28', description: 'Twenty-eighth option description' },
    { id: 29, name: 'Option 29', description: 'Twenty-ninth option description' },
    { id: 30, name: 'Option 30', description: 'Thirtieth option description' },
    { id: 31, name: 'Option 31', description: 'Thirty-first option description' },
    { id: 32, name: 'Option 32', description: 'Thirty-second option description' },
    { id: 33, name: 'Option 33', description: 'Thirty-third option description' },
    { id: 34, name: 'Option 34', description: 'Thirty-fourth option description' },
    { id: 35, name: 'Option 35', description: 'Thirty-fifth option description' },
    { id: 36, name: 'Option 36', description: 'Thirty-sixth option description' },
    { id: 37, name: 'Option 37', description: 'Thirty-seventh option description' },
    { id: 38, name: 'Option 38', description: 'Thirty-eighth option description' },
    { id: 39, name: 'Option 39', description: 'Thirty-ninth option description' },
    { id: 40, name: 'Option 40', description: 'Fortieth option description' },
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

  protected cardTypeTitle(type: CardType): string {
    return type.charAt(0).toUpperCase() + type.slice(1);
  }

  onDateRangeSelected(event: { startDate: Date; endDate: Date }) {
    this.selectedDateRange.set(event);
  }

  onDatesChanged(event: { start: number; end: number; startTime: string; endTime: string }) {
    console.log('Dates changed:', event);
  }

  onDropdownChange(item: DropdownItem) {
    this.selectedDropdownItem.set(item);
  }

  onDropdownCleared() {
    this.selectedDropdownItem.set(null);
  }

  onMultiDropdownChange(items: DropdownItem | DropdownItem[]) {
    this.selectedDropdownItems.set(Array.isArray(items) ? items : [items]);
  }

  onMultiDropdownCleared() {
    this.selectedDropdownItems.set([]);
  }

  selectedDropdownItemsLabel() {
    return this.selectedDropdownItems()
      .map((item) => item.name)
      .join(', ');
  }

  onFormSubmit(): void {
    if (this.modalFormGroup.valid) {
      console.log('Form submitted:', this.modalFormGroup.value);
      this.modalFormVisible.set(false);
      this.modalFormGroup.reset();
    }
  }
}
