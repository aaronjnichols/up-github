import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';

@Component({
  selector: 'app-card-preview',
  imports: [Button, Card, RichTextEditor],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-card [classes]="containerClass() + ' flex h-full flex-col'" [bordered]="false">
      <div class="flex flex-1 flex-col justify-center">
        <div>
          @if (title()) {
            <div [class]="titleClass()" class="mb-2 font-semibold">
              <app-rich-text-editor
                [value]="parsedTitle()"
                [readOnly]="true"
                [showToolbarInReadonly]="false"
                [showFooter]="false"
                [noPadding]="true"
                [minHeight]="0"
                class="block" />
            </div>
          }
          @if (description()) {
            <div [class]="descriptionClass()" class="mb-4 text-sm">
              <app-rich-text-editor
                [value]="parsedDescription()"
                [readOnly]="true"
                [showToolbarInReadonly]="false"
                [showFooter]="false"
                [noPadding]="true"
                [minHeight]="0"
                class="block" />
            </div>
          }
        </div>

        @if (isMetric()) {
          <div class="text-left">
            <span [class]="valueClass()" class="font-bold">
              {{ prefix() }}{{ formattedValue() }}{{ suffix() }}
            </span>
            @if (showAggregationStrategy()) {
              <div class="mt-2">
                <span class="badge badge-ghost badge-sm">{{ aggregationLabel() }}</span>
              </div>
            }
          </div>
        } @else {
          <div class="h-full w-full overflow-hidden">
            <app-rich-text-editor
              [value]="parsedContent()"
              [readOnly]="true"
              [showToolbarInReadonly]="false"
              [showFooter]="false"
              [noPadding]="true"
              [minHeight]="0"
              class="block h-full w-full" />
          </div>
        }
      </div>

      @if (showDownload()) {
        <div class="flex justify-end p-2">
          <app-button
            color="Ghost"
            icon="download"
            text=""
            size="Small"
            title="Download CSV"
            shape="Circle"
            (click)="download.emit()" />
        </div>
      }
    </app-card>
  `,
})
export class CardPreviewComponent {
  /** The title displayed at the top of the card */
  readonly title = input<string | JSONContent | null>(null);

  /** The description text displayed below the title */
  readonly description = input<string | JSONContent | null>(null);

  /** Whether the card displays a metric (numeric value) or custom content */
  readonly isMetric = input<boolean>(true);

  /** The custom content to display when isMetric is false */
  readonly content = input<string | JSONContent | null>(null);

  /** The collection of data points used to compute the metric value */
  readonly dataPoints = input.required<DataPointViewModel[]>();

  /** The strategy used to aggregate the data points into a single value */
  readonly aggregationStrategy = input<
    'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first'
  >('average');

  /** The CSS class for the card background color */
  readonly backgroundColor = input<string>('bg-base-100');

  /** The border style of the card (solid, dashed, dotted) */
  readonly borderStyle = input<string>('solid');

  /** The CSS class for the card border color */
  readonly borderColor = input<string>('border-base-content');

  /** Whether to show a border around the card */
  readonly showBorder = input<boolean>(true);

  /** Whether to show the badge indicating the aggregation strategy */
  readonly showAggregationStrategy = input<boolean>(true);

  /** The text to display before the metric value */
  readonly prefix = input<string | null>(null);

  /** The text to display after the metric value */
  readonly suffix = input<string | null>(null);

  /** Whether to show the download button */
  readonly showDownload = input<boolean>(false);

  /** Emitted when the download button is clicked */
  readonly download = output<void>();

  protected readonly value = computed(() => {
    const points = this.dataPoints();
    if (points.length === 0) return 0;

    const strategy = this.aggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;

    switch (strategy) {
      case 'average': {
        const sum = points.reduce((acc, p) => acc + (p.numericValue ?? 0), 0);
        return roundToTwoDecimals(sum / points.length);
      }
      case 'min':
        return roundToTwoDecimals(Math.min(...points.map((p) => p.numericValue ?? 0)));
      case 'max':
        return roundToTwoDecimals(Math.max(...points.map((p) => p.numericValue ?? 0)));
      case 'count':
        return points.length;
      case 'latest': {
        const sorted = [...points].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'first': {
        const sorted = [...points].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(points.reduce((acc, p) => acc + (p.numericValue ?? 0), 0));
    }
  });

  protected readonly formattedValue = computed(() => {
    if (!this.isMetric()) {
      return '';
    }
    const val = this.value();
    return new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(val);
  });

  protected readonly aggregationLabel = computed(() => {
    const strategy = this.aggregationStrategy();
    const labelMap: Record<string, string> = {
      sum: 'Sum',
      average: 'Average',
      min: 'Minimum',
      max: 'Maximum',
      count: 'Count',
      latest: 'Latest',
      first: 'First',
    };
    return labelMap[strategy] || 'Average';
  });

  protected readonly containerClass = computed(() => {
    const bgClass = this.backgroundColor();
    let borderClass = '';
    if (this.showBorder()) {
      const style = this.borderStyle().toLowerCase();
      const borderMap: Record<string, string> = {
        solid: 'border-2 border-solid',
        dashed: 'border-2 border-dashed',
        dotted: 'border-2 border-dotted',
      };
      borderClass = `${borderMap[style] || 'border-2 border-solid'} ${this.borderColor()}`;
    }
    return [bgClass, borderClass].filter(Boolean).join(' ');
  });

  protected readonly titleClass = computed(() => {
    return 'text-lg text-left text-base-content';
  });

  protected readonly descriptionClass = computed(() => {
    return 'text-sm text-left text-base-content/70';
  });

  protected readonly valueClass = computed(() => {
    return 'text-4xl text-base-content';
  });

  protected readonly parsedTitle = computed((): JSONContent => {
    const raw = this.title();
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
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: raw }],
        },
      ],
    };
  });

  protected readonly parsedDescription = computed((): JSONContent => {
    const raw = this.description();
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
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: raw }],
        },
      ],
    };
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
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: raw }],
        },
      ],
    };
  });
}
