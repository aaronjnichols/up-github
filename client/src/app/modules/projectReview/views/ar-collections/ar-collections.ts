import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ArCollections } from '../../components/ar-collections/ar-collections';

@Component({
  selector: 'app-ar-collections-view',
  imports: [ArCollections],
  template: `<div class="h-full w-full overflow-auto p-2">
    <app-ar-collections />
  </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ARCollectionsView {}
