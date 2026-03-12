import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { Tag, UserSearchResult } from '../../viewmodels/task';
import { TagPicker } from '../tag-picker/tag-picker';

@Component({
  selector: 'app-task-property-grid',
  imports: [CommonModule, Icon, MemberPicker, ReactiveFormsModule, TagPicker],
  template: `
    <div
      [formGroup]="form()"
      class="grid grid-cols-1 gap-y-4"
      [class.gap-x-8]="!singleColumn()"
      [class.md:grid-cols-2]="!singleColumn()">
      @if (isProjectBound() && showAssignees()) {
        <div class="form-control">
          <span
            class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase">
            <app-icon iconCode="person_outline" class="text-sm" />
            Assignees
          </span>
          <app-member-picker
            [members]="selectedAssignees()"
            [userOptions]="projectMembers()"
            [onlyShowOptions]="isProjectBound()"
            (memberAdded)="assigneeAdded.emit($event)"
            (memberRemoved)="assigneeRemoved.emit($event)" />
        </div>
      }

      @if (showDueDate()) {
        <div class="form-control">
          <label
            for="dueDate"
            class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase">
            <app-icon iconCode="event" class="text-sm" />
            Due Date
          </label>
          <input
            id="dueDate"
            type="date"
            formControlName="dueDate"
            class="input-bordered input w-full transition-all focus:input-primary" />
        </div>
      }

      @if (showPriority()) {
        <div class="form-control">
          <label
            for="priority"
            class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase">
            <app-icon iconCode="priority_high" class="text-sm" />
            Priority
          </label>
          <select
            id="priority"
            formControlName="priority"
            class="select-bordered select w-full transition-all focus:select-primary">
            <option value="Low">Low</option>
            <option value="Medium">Medium</option>
            <option value="High">High</option>
          </select>
        </div>
      }

      @if (showTags()) {
        <div class="form-control md:col-span-2">
          <span
            class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase">
            <app-icon iconCode="label_outline" class="text-sm" />
            Tags
          </span>
          <app-tag-picker
            [tags]="selectedTags()"
            [availableTags]="availableTags()"
            [showCreateNew]="showCreateNewTag()"
            (tagAdded)="tagAdded.emit($event)"
            (tagRemoved)="tagRemoved.emit($event)"
            (tagCreated)="tagCreated.emit($event)"
            (createNewClicked)="manageTagsClicked.emit()"
            (searchChanged)="tagSearchChanged.emit($event)" />
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskPropertyGrid {
  /** The form group containing task properties */
  readonly form = input.required<FormGroup>();

  /** Currently selected assignees */
  readonly selectedAssignees =
    input.required<{ userId: string; email: string; displayName: string; photoUrl?: string }[]>();

  /** Available project members to assign */
  readonly projectMembers = input.required<UserSearchResult[]>();

  /** Whether the task is bound to a project */
  readonly isProjectBound = input<boolean>(false);

  /** Whether to show assignee controls */
  readonly showAssignees = input<boolean>(true);

  /** Whether to show the due date field */
  readonly showDueDate = input<boolean>(true);

  /** Whether to show the priority field */
  readonly showPriority = input<boolean>(true);

  /** Whether to show the tags field */
  readonly showTags = input<boolean>(true);

  /** Whether to force a single column layout */
  readonly singleColumn = input<boolean>(false);

  /** Currently selected tags */
  readonly selectedTags = input.required<Tag[]>();

  /** Available tags to picker from */
  readonly availableTags = input.required<Tag[]>();

  /** Whether to show the create new tag button */
  readonly showCreateNewTag = input<boolean>(false);

  /** Emitted when an assignee is added */
  readonly assigneeAdded = output<{
    userId: string;
    email: string;
    displayName: string;
    photoUrl?: string;
  }>();

  /** Emitted when an assignee is removed */
  readonly assigneeRemoved = output<string>();

  /** Emitted when a tag is added */
  readonly tagAdded = output<Tag>();

  /** Emitted when a tag is removed */
  readonly tagRemoved = output<number>();

  /** Emitted when a new tag is created */
  readonly tagCreated = output<string>();

  /** Emitted when the user wants to manage tags */
  readonly manageTagsClicked = output<void>();

  /** Emitted when the tag search query changes */
  readonly tagSearchChanged = output<string>();
}
