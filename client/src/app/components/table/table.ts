import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { AgGridAngular } from 'ag-grid-angular';
import {
  ColDef,
  colorSchemeDark,
  GridApi,
  GridOptions,
  GridReadyEvent,
  themeQuartz,
} from 'ag-grid-enterprise';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

@Component({
  selector: 'app-table',
  host: {
    class: 'block',
    '[class.h-full]': 'fullScreen()',
  },
  imports: [AgGridAngular],
  changeDetection: ChangeDetectionStrategy.OnPush,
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
      [tooltipShowMode]="tooltipShowMode()"
      [tooltipShowDelay]="500"
      [pinnedBottomRowData]="pinnedData()"
      (gridReady)="gridReady($event)"
      (modelUpdated)="modelUpdated()"
      (filterChanged)="modelUpdated()"
      [gridOptions]="gridOptions()" />
  `,
})
export class Table<T> {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  public api!: GridApi;
  themeQuartz = themeQuartz;
  themeQuartzDark = themeQuartz.withPart(colorSchemeDark);

  classes = input<string>();
  columnDefs = input.required<ColDef<T>[]>();
  defaultColumnDefs = input<ColDef<T>>();
  enableCellTextSelection = input<boolean>(true);
  fullScreen = input<boolean>(false);
  gridOptions = input<GridOptions>();
  rowData = input.required<T[]>();
  pinnedData = input<T[]>([]);
  tooltipShowMode = input<'standard' | 'whenTruncated'>('standard');

  displayedRowsChanged = output<T[]>();
  gridReadyEvent = output<GridReadyEvent>();

  defaultColumnDef = signal({ resizable: true, sortable: true, filter: true, flex: 1 });
  theme = signal(this.themeQuartz);

  defaultColDef = computed(() => {
    const defs = this.defaultColumnDefs();
    return defs
      ? { ...defs, resizable: true, sortable: true, filter: true, flex: 1 }
      : { resizable: true, sortable: true, filter: true, flex: 1 };
  });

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

  private themeObserver = effect(() => {
    const selectedTheme = this.themeSwitcher.selectedTheme();
    this.applySiteTheme(selectedTheme);
  });

  gridReady(event: GridReadyEvent) {
    this.api = event.api;
    this.gridReadyEvent.emit(event);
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
    if (t === 'dark') {
      this.theme.set(this.themeQuartzDark);
    } else {
      this.theme.set(this.themeQuartz);
    }
  }
}
