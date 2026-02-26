import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tag } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';

@Component({
  selector: 'app-tag-list',
  imports: [CommonModule, TagItem],
  template: `
    @if (tags().length > 0) {
      <div class="flex flex-wrap gap-1.5">
        @for (tag of tags(); track tag.id) {
          <app-tag-item [tag]="tag" [clickable]="false" />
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
