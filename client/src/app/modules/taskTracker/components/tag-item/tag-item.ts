import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { Tag } from '../../viewmodels/task';

@Component({
  selector: 'app-tag-item',
  imports: [CommonModule, Icon],
  template: `
    <button
      role="button"
      tabindex="0"
      class="group inline-flex cursor-pointer items-center gap-2 rounded-full border px-3 py-1 text-[11px] font-bold tracking-wider uppercase shadow-xs transition-all hover:shadow-md hover:brightness-105 active:scale-95"
      [style.background-color]="bgColor()"
      [style.color]="textColor()"
      [style.border-color]="borderColor()"
      (click)="edit.emit(tag())"
      (keydown.enter)="edit.emit(tag())"
      (keydown.space)="edit.emit(tag())">
      <div class="h-1.5 w-1.5 rounded-full" [style.background-color]="textColor()"></div>
      <span class="max-w-[150px] truncate">{{ tag().name }}</span>
      <button
        type="button"
        title="Delete Tag"
        class="flex h-4 w-4 shrink-0 cursor-pointer items-center justify-center rounded-full opacity-0 transition-all group-hover:opacity-100 hover:bg-black/10"
        [style.color]="textColor()"
        (click)="onDelete($event)">
        <app-icon iconCode="close" class="text-[10px]!" />
      </button>
    </button>
  `,
  host: {
    class: 'inline-block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagItem {
  /** The tag to display */
  readonly tag = input.required<Tag>();

  /** Emitted when the tag is clicked for editing */
  readonly edit = output<Tag>();

  /** Emitted when the delete button is clicked */
  readonly delete = output<{ tag: Tag; event: Event }>();

  protected readonly bgColor = computed(() => {
    const color = this.tag().color || '#6b7280';
    return `color-mix(in srgb, ${color}, transparent 80%)`;
  });

  protected readonly borderColor = computed(() => {
    const color = this.tag().color || '#6b7280';
    return `color-mix(in srgb, ${color}, transparent 60%)`;
  });

  protected readonly textColor = computed(() => {
    return this.tag().color || '#6b7280';
  });

  protected onDelete(event: Event) {
    event.stopPropagation();
    this.delete.emit({ tag: this.tag(), event });
  }
}
