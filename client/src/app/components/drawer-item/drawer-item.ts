import { Component, computed, inject, input, output } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

@Component({
  selector: 'app-drawer-item',
  imports: [],
  template: `
    <li>
      <button
        type="button"
        class="flex px-3 py-2 rounded text-lg text-start hover:bg-gray-700 transition my-1 w-full items-center cursor-pointer"
        routerLinkActive="bg-blue-100 text-blue-700 font-semibold"
        [attr.title]="title()"
        (click)="onSelect.emit(href())"
      >
        <span class="icon navIcon" [innerHTML]="sanitizedIcon()"></span>
        @if (open()) {
          <span class="text-base ms-3">{{ title() }}</span>
        } @else {
          <span class="text-base">{{ title() }}</span>
        }
      </button>
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  title = input.required<string>();
  icon = input.required<string>();
  open = input<boolean>(false);
  onSelect = output<string>();

  private readonly sanitizer = inject(DomSanitizer);
  sanitizedIcon = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(this.icon() ?? ''),
  );
}
