import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DueDiligenceBasemap } from 'app/modules/dueDiligence/utils/due-diligence-utils';

@Component({
  selector: 'app-due-diligence-basemap-switcher',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="inline-flex rounded-full border border-base-100/70 bg-base-100/85 p-1 shadow-lg backdrop-blur">
      @for (basemap of basemaps(); track basemap.id) {
        <button
          type="button"
          class="rounded-full px-3 py-1.5 text-xs font-semibold tracking-[0.18em] uppercase transition"
          [class.bg-primary]="activeBasemapId() === basemap.id"
          [class.text-primary-content]="activeBasemapId() === basemap.id"
          [class.text-base-content]="activeBasemapId() !== basemap.id"
          [class.hover:bg-base-200]="activeBasemapId() !== basemap.id"
          (click)="basemapSelected.emit(basemap.id)">
          {{ basemap.name }}
        </button>
      }
    </div>
  `,
})
export class DueDiligenceBasemapSwitcher {
  readonly activeBasemapId = input.required<string>();
  readonly basemaps = input.required<DueDiligenceBasemap[]>();

  readonly basemapSelected = output<string>();
}
