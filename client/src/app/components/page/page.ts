import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, contentChild, TemplateRef } from '@angular/core';

@Component({
  selector: 'app-page',
  host: {
    class: 'grid min-h-0 h-dvh',
  },
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex h-full flex-col overflow-hidden">
      @if (navBarTemplate()) {
        <div class="shrink-0">
          <ng-container [ngTemplateOutlet]="navBarTemplate()" />
        </div>
      }
      <main class="flex h-full min-h-0 flex-1 flex-col overflow-auto p-2">
        <ng-content />
      </main>
    </div>
  `,
})
export class PageComponent {
  readonly navBarTemplate = contentChild<TemplateRef<void>>('navBar');
}
