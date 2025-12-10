import { ChangeDetectionStrategy, Component, contentChild, TemplateRef } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-page',
  host: {
    class: 'grid min-h-0 h-dvh',
  },
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid grid-cols-1 grid-rows-[auto_1fr] min-h-0">
      @if (navBarTemplate()) {
        <ng-container [ngTemplateOutlet]="navBarTemplate()" />
      }
      <main class="overflow-auto p-2">
        <ng-content />
      </main>
    </div>
  `,
})
export class PageComponent {
  readonly navBarTemplate = contentChild<TemplateRef<void>>('navBar');
}
