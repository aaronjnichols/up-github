import { NgTemplateOutlet } from '@angular/common';
import { Component, contentChild, TemplateRef } from '@angular/core';

@Component({
  selector: 'app-page',
  host: {
    class: 'grid min-h-0 h-dvh',
  },
  imports: [NgTemplateOutlet],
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
