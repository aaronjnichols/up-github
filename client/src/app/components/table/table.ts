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
  AllEnterpriseModule,
  ColDef,
  colorSchemeDark,
  GridApi,
  GridOptions,
  GridReadyEvent,
  LicenseManager,
  ModuleRegistry,
  themeQuartz,
} from 'ag-grid-enterprise';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
ModuleRegistry.registerModules([AllEnterpriseModule]);
LicenseManager.setLicenseKey(
  'Using_this_{AG_Grid}_Enterprise_key_{AG-116893}_in_excess_of_the_licence_granted_is_not_permitted___Please_report_misuse_to_legal@ag-grid.com___For_help_with_changing_this_key_please_contact_info@ag-grid.com___{Atwell,_LLC}_is_granted_a_{Single_Application}_Developer_License_for_the_application_{Atwell_Unified_Platform}_only_for_{2}_Front-End_JavaScript_developers___All_Front-End_JavaScript_developers_working_on_{Atwell_Unified_Platform}_need_to_be_licensed___{Atwell_Unified_Platform}_has_not_been_granted_a_Deployment_License_Add-on___This_key_works_with_{AG_Grid}_Enterprise_versions_released_before_{29_December_2026}____[v3]_[01]_MTc5ODUwMjQwMDAwMA==d83d28e56964937df8098d13ad468bed',
);

@Component({
  selector: 'app-table',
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
      tooltipShowMode="whenTruncated"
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

  private api!: GridApi;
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
