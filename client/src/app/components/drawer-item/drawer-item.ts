import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-drawer-item',
  imports: [],
  template: `
    <li>
      <button
        type="button"
        class="block px-3 py-2 rounded text-lg hover:bg-blue-500 transition my-1"
        routerLinkActive="bg-blue-100 text-blue-700 font-semibold"
        (click)="onSelect.emit(href())"
      >
        {{ title() }}
      </button>
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  title = input.required<string>();
  onSelect = output<string>();
}
