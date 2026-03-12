import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';

import { Icon } from 'app/components/icon/icon';

import { UserSearchResult } from 'app/models/user';
import { UserSearch } from '../user-search/user-search';

import { Avatar } from 'app/components/avatar/avatar';
import { toAssigneeEmailKey } from 'app/modules/taskTracker/utils/assignee-email-key';

/**
 * Component for picking team members and assigning roles or adding as task assignees.
 */
@Component({
  selector: 'app-member-picker',
  imports: [Avatar, CommonModule, Icon, UserSearch],
  template: `
    <div class="flex flex-col gap-3">
      <div class="relative">
        <app-user-search
          [userOptions]="userOptions()"
          [onlyShowOptions]="onlyShowOptions()"
          [excludeEmails]="excludeEmails()"
          [modulePath]="modulePath()"
          [placeholder]="placeholder()"
          (userSelected)="onUserSelected($event)" />
      </div>

      <div class="flex flex-wrap gap-2">
        @if (owner(); as ownerUser) {
          <div
            class="group flex items-center gap-2 rounded-full border border-primary/30 bg-primary/10 px-3 py-1.5">
            <app-avatar
              [photoUrl]="ownerUser.photoUrl"
              [displayName]="ownerUser.displayName"
              [size]="24" />
            <span class="text-sm font-medium">{{ ownerUser.displayName }}</span>
            <div class="divider mx-0 divider-horizontal h-4 self-center"></div>
            <span class="badge badge-sm badge-primary">Owner</span>
          </div>
        }
        @for (member of selectedMembers(); track member.email) {
          <div
            class="group animate-in zoom-in-95 flex items-center gap-2 rounded-full border border-base-300 bg-base-200 px-3 py-1.5 duration-200">
            <app-avatar
              [photoUrl]="member.photoUrl"
              [displayName]="member.displayName"
              [size]="24" />
            <span class="text-xs font-medium">{{ member.displayName }}</span>

            @if (showRoleSelector()) {
              <div class="divider mx-0 divider-horizontal h-4 self-center"></div>
              <select
                class="select select-ghost select-xs px-1 font-normal focus:bg-transparent"
                [value]="member.role || 'User'"
                (change)="onRoleChange(member, $event)">
                <option value="User" [disabled]="member.role === 'Admin' && adminCount() === 1">
                  User
                </option>
                <option value="Admin">Admin</option>
              </select>
            }

            <button
              type="button"
              class="flex h-4 w-4 items-center justify-center rounded-full transition-colors hover:bg-error hover:text-error-content"
              (click)="$event.stopPropagation(); removeMember(member)">
              <app-icon iconCode="close" class="text-xs!" [size]="16" />
            </button>
          </div>
        }
      </div>
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MemberPicker {
  /** Current members to display */
  readonly members = input<
    { userId: string; email: string; displayName: string; photoUrl?: string; role?: string }[]
  >([]);

  /** Board owner (displayed separately, cannot be removed) */
  readonly owner = input<{
    userId?: string;
    email: string;
    displayName: string;
    photoUrl?: string;
  } | null>(null);

  /** Whether to show the role selector (Admin/User) */
  readonly showRoleSelector = input<boolean>(false);

  /** Optional list of users to search locally */
  readonly userOptions = input<UserSearchResult[] | null>(null);

  /** The module path for the API endpoint (e.g., 'task-tracker' or 'whiteboard') */
  readonly modulePath = input<string>('task-tracker');

  /** Optional placeholder text for the search input. */
  readonly placeholder = input<string>('Assign to...');

  /** If true, only search within userOptions and don't call the API. */
  readonly onlyShowOptions = input<boolean>(false);

  /** Current user's email for confirmation checks */
  readonly currentUserEmail = input<string | null>(null);

  /** Emits when a member is added */
  readonly memberAdded = output<{
    userId: string;
    email: string;
    displayName: string;
    photoUrl?: string;
    role: string;
  }>();

  /** Emits when a member is removed */
  readonly memberRemoved = output<string>();

  /** Emits when a role is updated */
  readonly roleUpdated = output<{ email: string; role: string }>();

  constructor() {
    effect(() => {
      const incoming = this.members();
      const pending = this.pendingMembers();
      const merged = [...incoming];
      for (const member of pending) {
        if (!incoming.some((item) => item.email === member.email)) {
          merged.push(member);
        }
      }

      const nextPending = pending.filter(
        (member) => !incoming.some((item) => item.email === member.email),
      );
      if (nextPending.length !== pending.length) {
        this.pendingMembers.set(nextPending);
      }

      this.selectedMembers.set(merged);
    });
  }

  protected readonly selectedMembers = signal<
    { userId: string; email: string; displayName: string; photoUrl?: string; role?: string }[]
  >([]);

  protected readonly pendingMembers = signal<
    { userId: string; email: string; displayName: string; photoUrl?: string; role?: string }[]
  >([]);

  protected readonly excludeEmails = computed(() => {
    const emails = this.selectedMembers().map((m) => m.email);
    const ownerEmail = this.owner()?.email;
    if (ownerEmail) {
      emails.push(ownerEmail);
    }
    return emails;
  });
  protected readonly adminCount = computed(
    () => this.selectedMembers().filter((member) => member.role === 'Admin').length,
  );

  protected onUserSelected(user: UserSearchResult) {
    const userEmailKey = toAssigneeEmailKey(user.email);
    if (this.selectedMembers().some((m) => toAssigneeEmailKey(m.email) === userEmailKey)) return;

    const newMember = {
      userId: user.id,
      email: user.email,
      displayName: user.displayName,
      photoUrl: user.photoUrl,
      role: 'User',
    };
    this.selectedMembers.update((members) => [...members, newMember]);
    this.pendingMembers.update((members) => [...members, newMember]);
    this.memberAdded.emit({
      userId: newMember.userId,
      email: newMember.email,
      displayName: newMember.displayName,
      photoUrl: newMember.photoUrl,
      role: newMember.role,
    });
  }

  protected removeMember(member: {
    email: string;
    displayName: string;
    photoUrl?: string;
    role?: string;
  }) {
    if (!confirm(`Remove ${member.displayName} from this project?`)) return;
    this.selectedMembers.update((members) => members.filter((m) => m.email !== member.email));
    this.pendingMembers.update((members) => members.filter((m) => m.email !== member.email));
    this.memberRemoved.emit(member.email);
  }

  protected onRoleChange(
    member: {
      userId: string;
      email: string;
      displayName: string;
      photoUrl?: string;
      role?: string;
    },
    event: Event,
  ) {
    const role = (event.target as HTMLSelectElement).value;
    if (role === 'User' && member.role === 'Admin' && this.adminCount() === 1) {
      (event.target as HTMLSelectElement).value = 'Admin';
      return;
    }
    if (role === 'User' && member.role === 'Admin') {
      const currentUserKey = this.currentUserEmail()?.toLowerCase();
      if (
        currentUserKey &&
        (member.email.toLowerCase() === currentUserKey ||
          member.displayName.toLowerCase() === currentUserKey ||
          member.userId.toLowerCase() === currentUserKey)
      ) {
        const shouldContinue = confirm('Are you sure you want to change your role to User?');
        if (!shouldContinue) {
          (event.target as HTMLSelectElement).value = 'Admin';
          return;
        }
      }
    }
    member.role = role;
    this.roleUpdated.emit({ email: member.email, role });
  }
}
