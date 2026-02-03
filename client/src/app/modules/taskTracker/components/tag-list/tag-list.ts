import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tag } from '../../viewmodels/task';

@Component({
  selector: 'app-tag-list',
  imports: [CommonModule],
  template: `
    @if (tags().length > 0) {
      <div class="flex flex-wrap gap-1.5">
        @for (tag of tags(); track tag.id) {
          <span
            class="badge badge-sm"
            [style.background-color]="tag.color || '#6b7280'"
            [style.color]="'white'"
            [style.border-color]="tag.color || '#6b7280'">
            {{ tag.name }}
          </span>
        }
      </div>
    }
  `,
  host: {
    class: 'block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagList {
  readonly tags = input<Tag[]>([]);
}
