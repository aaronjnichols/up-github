import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { Tag } from '../../viewmodels/task';

@Component({
  selector: 'app-tag-item',
  imports: [CommonModule, Icon],
  template: `
    <div
      [class.cursor-pointer]="clickable()"
      [class.active:scale-95]="clickable()"
      [class.hover:shadow-md]="clickable()"
      [class.shadow-xs]="clickable()"
      class="group inline-flex items-center gap-2 rounded-full border px-3 py-1 text-[11px] font-bold tracking-wider transition-all hover:brightness-105"
      [style.background-color]="bgColor()"
      [style.color]="textColor()"
      [style.border-color]="borderColor()"
      (click)="onClick()"
      (keydown.enter)="onClick()"
      (keydown.space)="onClick()"
      [attr.role]="clickable() ? 'button' : null"
      [attr.tabindex]="clickable() ? 0 : null">
      @if (editable()) {
        <button
          type="button"
          class="h-2 w-2 rounded-full transition-transform hover:scale-125 active:scale-95"
          [style.background-color]="textColor()"
          (click)="dotClick.emit($event)">
          <span class="sr-only">Change Color</span>
        </button>
      } @else {
        <div class="h-1.5 w-1.5 rounded-full" [style.background-color]="textColor()"></div>
      }

      <span class="max-w-[150px] truncate uppercase">{{ tag().name }}</span>

      @if (removable()) {
        <button
          type="button"
          title="Remove Tag"
          class="flex h-4 w-4 shrink-0 cursor-pointer items-center justify-center rounded-full opacity-0 transition-all group-hover:opacity-100 hover:bg-black/10"
          [style.color]="textColor()"
          (click)="onDelete($event)">
          <app-icon iconCode="close" class="text-[10px]!" />
        </button>
      }
    </div>
  `,
  host: {
    class: 'inline-block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagItem {
  /** The tag to display */
  readonly tag = input.required<Tag>();

  /** Whether the tag is removable */
  readonly removable = input(false);

  /** Whether the tag is clickable for selection/editing */
  readonly clickable = input(true);

  /** Whether the dot is clickable for color changing */
  readonly editable = input(false);

  /** Emitted when the tag or its main area is clicked */
  readonly clicked = output<Tag>();

  /** Emitted when the delete button is clicked */
  readonly remove = output<{ tag: Tag; event: Event }>();

  /** Emitted when the color dot is clicked */
  readonly dotClick = output<Event>();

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

  protected onClick() {
    if (this.clickable()) {
      this.clicked.emit(this.tag());
    }
  }

  protected onDelete(event: Event) {
    event.stopPropagation();
    this.remove.emit({ tag: this.tag(), event });
  }
}
