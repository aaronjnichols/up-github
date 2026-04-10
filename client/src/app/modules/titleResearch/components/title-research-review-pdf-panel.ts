import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PdfViewer, PdfViewerBoundingBox } from 'app/components/pdf-viewer/pdf-viewer';

@Component({
  selector: 'app-title-research-review-pdf-panel',
  imports: [Card, Icon, PdfViewer],
  template: `
    <div class="h-full min-h-0 min-w-0">
      <app-card classes="bg-base-100 shadow-md h-full min-h-0" [hoverable]="false">
        <div class="flex shrink-0 items-center justify-between gap-3 pb-2">
          <div class="min-w-0 flex-1">
            <div class="flex h-5 items-center">
              @if (selectedBoundingBox()) {
                <div class="truncate text-xs opacity-50">
                  Page {{ viewerPage() }} with selected field overlay
                </div>
              } @else {
                <div
                  class="inline-flex min-w-0 items-center gap-1 rounded-md border border-warning/30 bg-warning/10 px-2 py-0.5 text-xs leading-4 text-warning-content">
                  <app-icon iconCode="warning" />
                  <span class="truncate">No bounding box available for the selected field.</span>
                </div>
              }
            </div>
          </div>
          <div class="text-xs opacity-50">
            @if (isDraftSaved()) {
              Draft saved
            } @else {
              Unsaved changes
            }
          </div>
        </div>
        <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden">
          <app-pdf-viewer
            class="h-full min-h-0"
            [url]="pdfUrl()"
            [pageNumber]="viewerPage()"
            [showBoxesToggle]="true"
            [bbox]="selectedBoundingBox()" />
        </div>
      </app-card>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchReviewPdfPanel {
  /** PDF source url. */
  readonly pdfUrl = input.required<string>();

  /** Current page number for the viewer. */
  readonly viewerPage = input.required<number>();

  /** Selected bounding box to overlay. */
  readonly selectedBoundingBox = input<PdfViewerBoundingBox | null>(null);

  /** Whether the current draft matches the saved review. */
  readonly isDraftSaved = input(true);
}
