import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, ContentChild, TemplateRef } from '@angular/core';

@Component({
  selector: 'app-page',
  imports: [NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="h-dvh flex flex-col">
      @if (navBarTemplate) {
        <ng-container *ngTemplateOutlet="navBarTemplate" />
      }
      <div class="flex-1 overflow-y-auto">
        <ng-content />
      </div>
    </div>
  `,
})
export class PageComponent {
  @ContentChild('navBar') navBarTemplate?: TemplateRef<void>;
}
