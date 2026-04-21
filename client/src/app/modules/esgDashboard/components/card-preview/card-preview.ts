import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { formatMetricValue } from '../../utils/card-metric-formatting';

@Component({
  selector: 'app-card-preview',
  imports: [Button, Card, RichTextEditor],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-card
      [classes]="containerClass() + ' relative flex h-full flex-col'"
      [bordered]="false"
      [shadowed]="false"
      [hoverable]="false">
      <div [class]="contentContainerClass()">
        <div class="flex flex-col gap-1">
          @if (isMetric() && hasContent()) {
            <div [class]="contentSummaryClass()">
              <app-rich-text-editor
                [value]="parsedContent()"
                [readOnly]="true"
                [showToolbarInReadonly]="false"
                [showFooter]="false"
                [noPadding]="true"
                [disableContrastHighlight]="true"
                [minHeight]="0"
                class="block" />
            </div>
          }
        </div>

        @if (isMetric()) {
          <div [class]="metricContentJustifyClass()">
            @if (textMetricContent(); as textMetricContent) {
              <app-rich-text-editor
                [value]="textMetricContent"
                [readOnly]="true"
                [showToolbarInReadonly]="false"
                [showFooter]="false"
                [noPadding]="true"
                [disableContrastHighlight]="true"
                [minHeight]="0"
                [class]="valueClass() + ' block max-w-full font-bold'" />
            } @else {
              <span [class]="valueClass()" class="font-bold">
                {{ prefix() }}{{ formattedValue() }}{{ suffix() }}
              </span>
            }
            @if (showAggregationStrategy()) {
              <div class="mt-2">
                <span class="badge badge-ghost badge-sm">{{ aggregationLabel() }}</span>
              </div>
            }
          </div>
        } @else if (hasContent()) {
          <app-rich-text-editor
            [value]="parsedContent()"
            [readOnly]="true"
            [showToolbarInReadonly]="false"
            [showFooter]="false"
            [noPadding]="true"
            [disableContrastHighlight]="true"
            [minHeight]="0"
            class="block h-full w-full" />
        }
      </div>

      @if (showDownload()) {
        <div class="absolute right-1 bottom-1 z-10">
          <app-button
            color="Ghost"
            icon="download"
            text=""
            size="ExtraSmall"
            title="Download CSV"
            shape="Circle"
            classes="opacity-60 hover:opacity-95"
            (click)="download.emit()" />
        </div>
      }
    </app-card>
  `,
})
export class CardPreviewComponent {
  /** The title displayed at the top of the card */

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

  /** The text size class for the metric value */
  readonly metricTextSize = input<string>('text-4xl');

  /** The text color class for the metric value */
  readonly metricTextColor = input<string>('text-base-content');

  /** The text alignment class for metric content/value */
  readonly metricContentJustify = input<string | null | undefined>(undefined);

  /** The vertical alignment class for metric content/value */
  readonly contentVerticalAlign = input<string | null | undefined>(undefined);
  readonly roundEnabled = input<boolean>(false);
  readonly roundMode = input<string | null>(null);
  readonly roundDecimalPlaces = input<number | null>(null);

  /** Whether to show the download button */
  readonly showDownload = input<boolean>(false);

  /** Emitted when the download button is clicked */
  readonly download = output<void>();

  protected readonly hasContent = computed(() => {
    const raw = this.content();
    return !!TiptapUtils.getPlainText(raw);
  });

  protected readonly value = computed(() => {
    const points = this.dataPoints();
    const validPoints = points.filter((p) => p.numericValue !== null);
    if (validPoints.length === 0 && this.aggregationStrategy() !== 'count') return null;

    const strategy = this.aggregationStrategy();

    switch (strategy) {
      case 'average': {
        const sum = validPoints.reduce((acc, p) => acc + (p.numericValue as number), 0);
        return sum / validPoints.length;
      }
      case 'min':
        return Math.min(...validPoints.map((p) => p.numericValue as number));
      case 'max':
        return Math.max(...validPoints.map((p) => p.numericValue as number));
      case 'count':
        return validPoints.length;
      case 'latest': {
        const sorted = [...validPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return sorted[0]?.numericValue ?? 0;
      }
      case 'first': {
        const sorted = [...validPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return sorted[0]?.numericValue ?? 0;
      }
      case 'sum':
      default:
        return validPoints.reduce((acc, p) => acc + (p.numericValue as number), 0);
    }
  });

  protected readonly textMetricValue = computed(() => {
    const points = this.dataPoints();
    if (points.length === 0) return null;
    const hasNumericValue = points.some((point) => point.numericValue != null);
    if (hasNumericValue) return null;
    const textPoints = points.filter(
      (point): point is DataPointViewModel & { textValue: string } =>
        typeof point.textValue === 'string' && point.textValue.trim().length > 0,
    );
    if (textPoints.length === 0) return null;
    const strategy = this.aggregationStrategy();
    if (strategy === 'first') {
      const sorted = [...textPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
      return sorted[0]?.textValue ?? null;
    }
    const sorted = [...textPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
    return sorted[0]?.textValue ?? null;
  });

  protected readonly textMetricContent = computed<JSONContent | null>(() => {
    const textValue = this.textMetricValue();
    if (!textValue) {
      return null;
    }
    const asPlainTextContent: JSONContent = {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: textValue }],
        },
      ],
    };
    if (textValue.trim().startsWith('{')) {
      try {
        const parsed = JSON.parse(textValue);
        if (parsed && typeof parsed === 'object' && 'type' in parsed) {
          return parsed as JSONContent;
        }
      } catch {
        return asPlainTextContent;
      }
    }
    return asPlainTextContent;
  });

  protected readonly formattedValue = computed(() => {
    if (!this.isMetric()) {
      return '';
    }
    return formatMetricValue(this.value(), {
      roundEnabled: this.roundEnabled(),
      roundMode: this.roundMode(),
      roundDecimalPlaces: this.roundDecimalPlaces(),
    });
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

  protected readonly contentSummaryClass = computed(() => {
    return `text-sm ${this.metricTextAlignClass()} text-base-content/70`;
  });

  protected readonly valueClass = computed(() => {
    return `${this.metricTextSize()} ${this.metricTextColor()}`;
  });

  protected readonly metricContentJustifyClass = computed(() => {
    const value = this.resolvedMetricAlignment();
    switch (value) {
      case 'text-center':
        return 'flex flex-col items-center text-center';
      case 'text-right':
        return 'flex flex-col items-end text-right';
      case 'text-left':
      default:
        return 'flex flex-col items-start text-left';
    }
  });

  protected readonly metricTextAlignClass = computed(() => {
    const value = this.resolvedMetricAlignment();
    return value || 'text-left';
  });

  protected readonly contentContainerClass = computed(() => {
    if (this.isMetric()) {
      return 'flex flex-1 flex-col justify-center';
    }
    return `flex flex-1 flex-col ${this.contentVerticalAlignClass()}`;
  });

  protected readonly contentVerticalAlignClass = computed(() => {
    switch (this.resolvedContentVerticalAlignment()) {
      case 'vertical-top':
        return 'justify-start';
      case 'vertical-bottom':
        return 'justify-end';
      case 'vertical-center':
      default:
        return 'justify-center';
    }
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

  protected readonly resolvedMetricAlignment = computed(() => {
    const explicit = this.normalizeAlignment(this.metricContentJustify());
    if (explicit) return explicit;

    const content = this.parsedContent();
    const paragraph = content.content?.find((node) => node.type === 'paragraph');
    const contentAlign = this.normalizeAlignment(paragraph?.attrs?.['textAlign'] as string);
    return contentAlign || 'text-left';
  });

  protected readonly resolvedContentVerticalAlignment = computed(() => {
    return this.normalizeVerticalAlignment(
      this.contentVerticalAlign() || this.metricContentJustify(),
    );
  });

  private normalizeAlignment(value: string | null | undefined): string | null {
    if (!value) return null;
    const normalized = value.trim().toLowerCase();
    if (normalized === 'left' || normalized === 'text-left') return 'text-left';
    if (normalized === 'center' || normalized === 'centered' || normalized === 'text-center') {
      return 'text-center';
    }
    if (normalized === 'right' || normalized === 'text-right') return 'text-right';
    return null;
  }

  private normalizeVerticalAlignment(value: string | null | undefined): string {
    if (!value) return 'vertical-center';
    const normalized = value.trim().toLowerCase();
    if (normalized === 'top' || normalized === 'vertical-top') return 'vertical-top';
    if (normalized === 'bottom' || normalized === 'vertical-bottom') return 'vertical-bottom';
    if (normalized === 'center' || normalized === 'middle' || normalized === 'vertical-center') {
      return 'vertical-center';
    }
    return 'vertical-center';
  }
}
