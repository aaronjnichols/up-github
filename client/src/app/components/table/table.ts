import { Component, computed, input, OnDestroy, OnInit, output, signal } from '@angular/core';
import { AgGridAngular } from 'ag-grid-angular';
import {
  AllCommunityModule,
  ColDef,
  colorSchemeDark,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ModuleRegistry,
  themeQuartz,
} from 'ag-grid-community';
import { PTOHistory } from '../../pto/viewmodels/pto-history';
import { PTORequest } from '../../pto/viewmodels/pto-request';
ModuleRegistry.registerModules([AllCommunityModule]);

@Component({
  selector: 'app-table',
  imports: [AgGridAngular],
  template: `
    <ag-grid-angular
      class="w-full"
      [class]="tableClasses()"
      [theme]="theme()"
      [rowData]="rowData()"
      [columnDefs]="columnDefs()"
      [defaultColDef]="defaultColDef()"
      [enableCellTextSelection]="enableCellTextSelection()"
      [pagination]="false"
      [tooltipInteraction]="true"
      tooltipShowMode="whenTruncated"
      [tooltipShowDelay]="500"
      [pinnedBottomRowData]="pinnedData()"
      (gridReady)="gridReady($event)"
      (modelUpdated)="modelUpdated()"
      (filterChanged)="modelUpdated()"
    />
  `,
})
export class Table<T> implements OnInit, OnDestroy {
  private api!: GridApi;
  themeQuartz = themeQuartz;
  themeQuartzDark = themeQuartz.withPart(colorSchemeDark);

  classes = input<string>();
  columnDefs = input.required<ColDef<T>[]>();
  defaultColumnDefs = input<ColDef<T>>();
  enableCellTextSelection = input<boolean>(false);
  fullScreen = input<boolean>(false);
  rowData = input.required<T[]>();
  pinnedData = input<T[]>([]);

  displayedRowsChanged = output<T[]>();

  defaultColumnDef = signal({ resizable: true, sortable: true, filter: true, flex: 1 });
  theme = signal(this.themeQuartz);

  defaultColDef = computed(() => {
    return this.defaultColumnDefs.length > 0
      ? this.defaultColumnDefs()
      : { resizable: true, sortable: true, filter: true, flex: 1 };
  });

  gridOptions: GridOptions<PTORequest | PTOHistory> = {
    getRowId: (params) => String(params.data.id),
  };

  tableClasses = computed(() => {
    let classes: string[] = [];
    if (this.classes() !== undefined) {
      classes.push(...this.classes()!.split(' '));
    }

    if (this.fullScreen() == true) {
      classes = classes.concat('h-full'.split(' '));
    } else if (this.rowData().length === 0) {
      classes = classes.concat('h-20'.split(' '));
    } else if (this.rowData().length > 0) {
      classes = classes.concat('h-65'.split(' '));
    }

    return classes.join(' ');
  });

  private themeObserver?: MutationObserver;

  ngOnInit() {
    const current = document.documentElement.getAttribute('data-theme') ?? 'corporate';
    this.applySiteTheme(current);

    this.themeObserver = new MutationObserver((mutations) => {
      for (const m of mutations) {
        if (m.type === 'attributes' && m.attributeName === 'data-theme') {
          const newTheme = document.documentElement.getAttribute('data-theme') ?? 'corporate';
          this.applySiteTheme(newTheme);
        }
      }
    });

    this.themeObserver.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });
  }

  ngOnDestroy(): void {
    this.themeObserver?.disconnect();
  }

  gridReady(event: GridReadyEvent) {
    this.api = event.api;
    this.emitDisplayedRows();
  }

  modelUpdated() {
    this.emitDisplayedRows();
  }

  private emitDisplayedRows() {
    if (!this.api || this.api.isDestroyed()) return;
    const displayed: T[] = [];
    this.api.forEachNodeAfterFilterAndSort((node) => {
      if (node.data) {
        displayed.push(node.data);
      }
    });
    if (this.displayedRowsChanged !== undefined) {
      this.displayedRowsChanged.emit(displayed);
    }
  }

  private applySiteTheme(siteTheme: string) {
    const t = (siteTheme ?? '').toLowerCase();
    if (t === 'business') {
      this.theme.set(this.themeQuartzDark);
    } else {
      this.theme.set(this.themeQuartz);
    }
  }
}
