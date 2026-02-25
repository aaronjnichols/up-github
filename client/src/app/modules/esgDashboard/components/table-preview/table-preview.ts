import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { ColDef, ValueFormatterParams } from 'ag-grid-community';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { Table } from 'app/components/table/table';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { TableColumnViewModel } from '../../../dataDashboards/viewmodels/table';

@Component({
  selector: 'app-table-preview',
  imports: [CommonModule, Table, RichTextEditor],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      [class]="wrapperClasses()"
      [style.background-color]="backgroundColorStyle()"
      [style.border-style]="showBorder() ? borderStyle() : 'none'"
      [style.border-color]="showBorder() ? borderColorStyle() : ''">
      <div class="flex h-full w-full flex-col">
        @if (hasContent()) {
          <app-rich-text-editor
            [value]="parsedContent()"
            [readOnly]="true"
            [showToolbarInReadonly]="false"
            [showFooter]="false"
            [noPadding]="true"
            [disableContrastHighlight]="true"
            [minHeight]="0"
            class="block max-w-none px-4 pt-4 text-left opacity-80" />
        }

        <div class="min-h-0 flex-auto">
          <app-table [rowData]="rowData()" [columnDefs]="columnDefs()" classes="w-full" />
        </div>
      </div>
    </div>
  `,
})
export class TablePreviewComponent {
  readonly content = input<string | JSONContent | null>(null);
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly metricId = input<number | null>(null);
  readonly columns = input<TableColumnViewModel[]>([]);
  readonly backgroundColor = input<string>('transparent');
  readonly borderStyle = input<string>('solid');
  readonly borderColor = input<string>('transparent');
  readonly showBorder = input<boolean>(true);
  private readonly metricColumnPrefix = 'metric:';
  private readonly fallbackColumns: TableColumnViewModel[] = [
    {
      id: 0,
      tableId: 0,
      propertyName: 'entryDateUtc',
      headerName: 'Entry Date',
      valueFormatter: 'date',
      displayOrder: 0,
      width: null,
      createdUtc: 0,
      createdBy: 'System',
      modifiedUtc: 0,
      modifiedBy: 'System',
    },
    {
      id: 0,
      tableId: 0,
      propertyName: 'value',
      headerName: 'Value',
      valueFormatter: null,
      displayOrder: 1,
      width: null,
      createdUtc: 0,
      createdBy: 'System',
      modifiedUtc: 0,
      modifiedBy: 'System',
    },
  ];

  protected readonly hasContent = computed(() => {
    const raw = this.content();
    return !!TiptapUtils.getPlainText(raw);
  });

  protected readonly parsedContent = computed((): JSONContent => {
    const raw = this.content();
    if (!raw) return { type: 'doc', content: [] };

    if (typeof raw === 'object') {
      return raw as JSONContent;
    }

    try {
      const parsed = JSON.parse(raw);
      if (typeof parsed === 'object' && parsed !== null) {
        return parsed as JSONContent;
      }
    } catch {
      return {
        type: 'doc',
        content: [
          {
            type: 'paragraph',
            content: [{ type: 'text', text: String(raw) }],
          },
        ],
      };
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: String(raw) }],
        },
      ],
    };
  });

  protected readonly filteredDataPoints = computed(() => {
    const metricId = this.metricId();
    const dataPoints = this.dataPoints();
    if (metricId === null) {
      return dataPoints;
    }
    return dataPoints.filter((dp) => dp.metricId === metricId);
  });

  protected readonly effectiveColumns = computed<TableColumnViewModel[]>(() => {
    const configuredColumns = (this.columns() || []).filter(
      (column) => !!column.propertyName && !!column.headerName,
    );
    if (configuredColumns.length > 0) {
      return configuredColumns;
    }
    return this.fallbackColumns;
  });

  protected readonly metricColumnPropertyNames = computed(() => {
    const propertyNames = new Set<string>();
    this.effectiveColumns().forEach((column) => {
      const metricId = this.getMetricIdFromPropertyName(column.propertyName);
      if (metricId !== null) {
        propertyNames.add(`${this.metricColumnPrefix}${metricId}`);
      }
    });
    return Array.from(propertyNames);
  });

  protected readonly rowData = computed<Record<string, unknown>[]>(() => {
    const metricColumnPropertyNames = this.metricColumnPropertyNames();
    if (metricColumnPropertyNames.length === 0) {
      return this.filteredDataPoints() as unknown as Record<string, unknown>[];
    }
    const selectedMetricIdSet = new Set(
      metricColumnPropertyNames
        .map((propertyName) => this.getMetricIdFromPropertyName(propertyName))
        .filter((metricId): metricId is number => metricId !== null),
    );
    const rowsByDate = new Map<number, Record<string, unknown>>();
    const numericAggregateByDate = new Map<number, { total: number; count: number }>();
    this.dataPoints()
      .filter((dataPoint) => selectedMetricIdSet.has(dataPoint.metricId))
      .forEach((dataPoint) => {
        const row = rowsByDate.get(dataPoint.entryDateUtc) ?? {
          entryDateUtc: dataPoint.entryDateUtc,
        };
        row[`${this.metricColumnPrefix}${dataPoint.metricId}`] = this.getDataPointValue(dataPoint);
        if (typeof dataPoint.numericValue === 'number') {
          const currentAggregate = numericAggregateByDate.get(dataPoint.entryDateUtc) ?? {
            total: 0,
            count: 0,
          };
          currentAggregate.total += dataPoint.numericValue;
          currentAggregate.count += 1;
          numericAggregateByDate.set(dataPoint.entryDateUtc, currentAggregate);
        }
        rowsByDate.set(dataPoint.entryDateUtc, row);
      });
    rowsByDate.forEach((row, entryDateUtc) => {
      const numericAggregate = numericAggregateByDate.get(entryDateUtc);
      row['numericValue'] =
        numericAggregate && numericAggregate.count > 0 ? numericAggregate.total : '';
    });
    return Array.from(rowsByDate.values()).sort(
      (a, b) => Number(a['entryDateUtc']) - Number(b['entryDateUtc']),
    );
  });

  protected readonly wrapperClasses = computed(() => {
    const classes = ['flex', 'w-full', 'rounded-lg', 'overflow-hidden'];
    const backgroundColor = this.backgroundColor();
    if (backgroundColor?.startsWith('bg-')) {
      classes.push(backgroundColor);
    } else {
      classes.push('bg-base-100');
    }
    if (this.showBorder()) {
      classes.push('border');
      const borderColor = this.borderColor();
      if (borderColor?.startsWith('border-')) {
        classes.push(borderColor);
      }
    }
    return classes.join(' ');
  });

  protected readonly backgroundColorStyle = computed(() => {
    const backgroundColor = this.backgroundColor();
    if (!backgroundColor || backgroundColor.startsWith('bg-')) {
      return '';
    }
    return backgroundColor;
  });

  protected readonly borderColorStyle = computed(() => {
    const borderColor = this.borderColor();
    if (!borderColor || borderColor.startsWith('border-')) {
      return '';
    }
    return borderColor;
  });

  protected readonly columnDefs = computed<ColDef<Record<string, unknown>>[]>(() => {
    const cols = [...this.effectiveColumns()].sort((a, b) => a.displayOrder - b.displayOrder);
    return cols.map((col) => {
      const metricId = this.getMetricIdFromPropertyName(col.propertyName);
      const colDef: ColDef<Record<string, unknown>> = {
        headerName: col.headerName,
      };
      if (metricId !== null) {
        colDef.colId = col.propertyName;
        colDef.valueGetter = (params) => params.data?.[col.propertyName] ?? '';
      } else if (col.propertyName === 'value') {
        colDef.colId = col.propertyName;
        colDef.valueGetter = (params) => {
          if (!params.data) return '';
          return this.getDataPointValue(params.data as unknown as DataPointViewModel);
        };
      } else {
        colDef.field = col.propertyName;
      }

      if (col.width) {
        colDef.width = col.width;
      } else {
        colDef.flex = 1;
      }

      if (col.valueFormatter === 'date') {
        colDef.valueFormatter = (params: ValueFormatterParams) => {
          if (params.value === null || params.value === undefined) return '';
          const utcMs = Number(params.value);
          if (!Number.isFinite(utcMs)) return String(params.value);
          return this.formatUtcDateOnly(utcMs);
        };
      } else if (col.valueFormatter === 'number') {
        colDef.valueFormatter = (params: ValueFormatterParams) => {
          if (params.value === null || params.value === undefined || params.value === '') return '';
          if (typeof params.value === 'string' && params.value.trim().length === 0) return '';
          const value = Number(params.value);
          if (!Number.isFinite(value)) return String(params.value);
          return value.toLocaleString();
        };
      }

      return colDef;
    });
  });

  private formatUtcDateOnly(utcMs: number): string {
    const date = new Date(utcMs);
    const year = date.getUTCFullYear();
    const month = String(date.getUTCMonth() + 1).padStart(2, '0');
    const day = String(date.getUTCDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private getMetricIdFromPropertyName(propertyName: string | null | undefined): number | null {
    if (!propertyName || !propertyName.startsWith(this.metricColumnPrefix)) {
      return null;
    }
    const rawMetricId = Number(propertyName.slice(this.metricColumnPrefix.length));
    if (!Number.isInteger(rawMetricId) || rawMetricId <= 0) {
      return null;
    }
    return rawMetricId;
  }

  private getDataPointValue(dataPoint: DataPointViewModel): string | number {
    if (typeof dataPoint.textValue === 'string' && dataPoint.textValue.trim().length > 0) {
      return TiptapUtils.getPlainText(dataPoint.textValue);
    }
    return dataPoint.numericValue ?? '';
  }
}
