import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';

@Component({
  selector: 'app-card-preview',
  imports: [CommonModule, Card, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-card [classes]="containerClass() + ' flex h-full flex-col'" [bordered]="false">
      <div class="flex-1" [ngClass]="metricColor()">
        <div>
          @if (title()) {
            <h3 [ngClass]="titleClass()" class="mb-2 font-semibold">{{ title() }}</h3>
          }
          @if (description()) {
            <p [ngClass]="descriptionClass()" class="mb-4 text-sm">
              {{ description() }}
            </p>
          }
        </div>

        <div [ngClass]="metricJustify()">
          <span [ngClass]="valueClass()" class="font-bold">{{ formattedValue() }}</span>
          @if (isMetric() && showAggregationStrategy()) {
            <div class="mt-2">
              <span class="badge badge-ghost badge-sm">{{ aggregationLabel() }}</span>
            </div>
          }
        </div>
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
  readonly title = input<string | null>(null);

  /** The description text displayed below the title */
  readonly description = input<string | null>(null);

  /** Whether the card displays a metric (numeric value) or custom content */
  readonly isMetric = input<boolean>(true);

  /** The custom content to display when isMetric is false */
  readonly content = input<string | null>(null);

  /** The collection of data points used to compute the metric value */
  readonly dataPoints = input.required<DataPointViewModel[]>();

  /** The strategy used to aggregate the data points into a single value */
  readonly aggregationStrategy = input<
    'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first'
  >('average');

  /** The CSS class for the metric text color */
  readonly metricColor = input<string>('text-base-content');

  /** The CSS class for the base text size of the metric */
  readonly metricSize = input<string>('text-lg');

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

  /** The text alignment for the title */
  readonly titleJustify = input<string>('text-left');

  /** The CSS class for the title text color */
  readonly titleColor = input<string>('text-base-content');

  /** The CSS class for the title text size */
  readonly titleSize = input<string>('text-lg');

  /** The text alignment for the description */
  readonly descriptionJustify = input<string>('text-left');

  /** The CSS class for the description text color */
  readonly descriptionColor = input<string>('text-base-content/70');

  /** The CSS class for the description text size */
  readonly descriptionSize = input<string>('text-sm');

  /** The text alignment for the metric value */
  readonly metricJustify = input<string>('text-left');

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
        const sum = points.reduce((acc, p) => acc + p.numericValue, 0);
        return roundToTwoDecimals(sum / points.length);
      }
      case 'min':
        return roundToTwoDecimals(Math.min(...points.map((p) => p.numericValue)));
      case 'max':
        return roundToTwoDecimals(Math.max(...points.map((p) => p.numericValue)));
      case 'count':
        return points.length;
      case 'latest': {
        const sorted = [...points].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue || 0);
      }
      case 'first': {
        const sorted = [...points].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue || 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(points.reduce((acc, p) => acc + p.numericValue, 0));
    }
  });

  protected readonly formattedValue = computed(() => {
    if (!this.isMetric()) {
      return this.content() || '';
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
    return [this.titleSize(), this.titleJustify(), this.titleColor()].join(' ');
  });

  protected readonly descriptionClass = computed(() => {
    return [this.descriptionSize(), this.descriptionJustify(), this.descriptionColor()].join(' ');
  });

  protected readonly valueClass = computed(() => {
    const sizeMap: Record<string, string> = {
      'text-xs': 'text-2xl',
      'text-sm': 'text-3xl',
      'text-base': 'text-4xl',
      'text-lg': 'text-4xl',
      'text-xl': 'text-5xl',
      'text-2xl': 'text-6xl',
      'text-3xl': 'text-7xl',
      'text-4xl': 'text-8xl',
      'text-5xl': 'text-9xl',
    };
    const baseSize = sizeMap[this.metricSize()] || 'text-4xl';
    return [baseSize, this.metricColor()].join(' ');
  });
}
