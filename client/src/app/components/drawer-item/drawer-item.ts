import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-drawer-item',
  imports: [],
  template: `
    <li>
          <a
            href="{{ href }}"
            [target]="'_blank'"
            class="block px-3 py-2 rounded text-black text-lg hover:bg-blue-500 transition my-1"
            routerLinkActive="bg-blue-100 text-blue-700 font-semibold"
          >
            {{ title }}
          </a>
        </li>
  `
})
export class DrawerItem {
  @Input() href:string = '';
  @Input() title:string = '';
}
