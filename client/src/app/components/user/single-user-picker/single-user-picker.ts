import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Avatar } from 'app/components/avatar/avatar';
import { Icon, IconCode } from 'app/components/icon/icon';
import { UserInfo, UserSearchResult } from 'app/models/user';
import { UserSearch } from '../user-search/user-search';

@Component({
  selector: 'app-single-user-picker',
  imports: [Avatar, CommonModule, Icon, UserSearch],
  template: `
    <div class="space-y-3">
      @if (value(); as selectedUser) {
        <div
          class="flex items-center justify-between gap-3 rounded-xl border border-base-200/70 bg-base-100 px-3 py-2">
          <div class="flex min-w-0 items-center gap-3">
            <app-avatar
              [photoUrl]="selectedUser.photoUrl"
              [displayName]="selectedUser.displayName"
              [size]="28" />
            <div class="min-w-0">
              <div class="truncate text-sm font-semibold">
                {{ selectedUser.displayName }}
              </div>
              <div class="truncate text-xs text-base-content/55">
                {{ selectedUser.email }}
              </div>
            </div>
          </div>
          @if (!readOnly()) {
            <button
              type="button"
              class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-base-content/45 transition-colors hover:bg-error hover:text-error-content"
              (click)="cleared.emit()">
              <app-icon iconCode="close" [size]="16" />
            </button>
          }
        </div>
      } @else if (!readOnly()) {
        <app-user-search
          [excludeEmails]="excludeEmails()"
          [modulePath]="modulePath()"
          [onlyShowOptions]="onlyShowOptions()"
          [placeholder]="placeholder()"
          [userOptions]="userOptions()"
          (userSelected)="userSelected.emit($event)" />
      } @else if (emptyStateText()) {
        <div
          class="flex items-center gap-3 rounded-xl border border-base-200/60 bg-base-100/40 px-3 py-2 text-base-content/45">
          <div
            class="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-base-200 text-base-content/55">
            <app-icon [iconCode]="emptyStateIconCode()" [size]="16" />
          </div>
          <div class="truncate text-sm font-medium">
            {{ emptyStateText() }}
          </div>
        </div>
      }
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SingleUserPicker {
  readonly value = input<UserInfo | UserSearchResult | null>(null);
  readonly placeholder = input<string>('Search for people...');
  readonly excludeEmails = input<string[]>([]);
  readonly userOptions = input<UserSearchResult[] | null>(null);
  readonly onlyShowOptions = input<boolean>(false);
  readonly modulePath = input<string>('task-tracker');
  readonly readOnly = input<boolean>(false);
  readonly emptyStateText = input<string | null>(null);
  readonly emptyStateIconCode = input<IconCode>('person_search');

  readonly userSelected = output<UserSearchResult>();
  readonly cleared = output<void>();
}
