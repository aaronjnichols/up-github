import { NgTemplateOutlet } from '@angular/common';
import { Component, contentChild, TemplateRef } from '@angular/core';

@Component({
  selector: 'app-page',
  imports: [NgTemplateOutlet],
  template: `
    <div class="h-dvh flex flex-col">
      @if (navBarTemplate()) {
        <ng-container [ngTemplateOutlet]="navBarTemplate()" />
      }
      <div class="flex-1 overflow-y-auto">
        <ng-content />
      </div>
    </div>
  `,
})
export class PageComponent {
  readonly navBarTemplate = contentChild<TemplateRef<void>>('navBar');
}
