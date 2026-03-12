import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Avatar } from 'app/components/avatar/avatar';
import { Icon } from 'app/components/icon/icon';
import { UserSearchResult } from 'app/models/user';
import { toAssigneeEmailKey } from 'app/modules/taskTracker/utils/assignee-email-key';
import { UserSearchService } from 'app/services/user-search/user-search.service';
import {
  debounceTime,
  distinctUntilChanged,
  filter,
  map,
  of,
  startWith,
  switchMap,
  tap,
} from 'rxjs';

/**
 * Outlook/Teams-style People Picker for searching users via Microsoft Graph API.
 */
@Component({
  selector: 'app-user-search',
  imports: [Avatar, CommonModule, Icon, ReactiveFormsModule],
  template: `
    <div class="relative w-full" #searchContainer>
      <div
        class="flex items-center gap-2 rounded-lg border bg-base-100 px-3 py-2 transition-all duration-200 focus-within:border-primary focus-within:ring-2 focus-within:ring-primary">
        <app-icon iconCode="search" class="text-sm text-base-content/50" />
        <input
          type="text"
          [formControl]="searchControl"
          [placeholder]="placeholder()"
          class="w-full flex-1 border-none bg-transparent text-sm outline-none"
          (click)="$event.stopPropagation()"
          (focus)="onFocus()"
          (keydown)="onKeyDown($event)" />
        @if (isSearching()) {
          <span class="loading loading-xs loading-spinner text-primary"></span>
        }
      </div>

      <!-- Search Results Dropdown -->
      @if (
        showDropdown() &&
        (searchResults().length > 0 ||
          isSearching() ||
          (searchControl.value && searchControl.value.length >= 2))
      ) {
        <div
          class="animate-in fade-in slide-in-from-top-1 absolute top-full right-0 left-0 z-50 mt-2 max-h-72 overflow-x-hidden overflow-y-auto rounded-xl border border-base-300 bg-base-100/95 shadow-2xl backdrop-blur-md duration-200">
          @if (isSearching()) {
            <div class="sticky top-0 z-10 w-full">
              <div class="h-0.5 w-full overflow-hidden bg-primary/10">
                <div class="progress-bar-loading h-full bg-primary"></div>
              </div>
            </div>
          }

          @if (isSearching() && searchResults().length === 0) {
            <div class="flex flex-col items-center justify-center py-10 text-base-content/40">
              <span class="loading mb-3 loading-md loading-spinner text-primary"></span>
              <span class="text-[10px] font-bold tracking-widest uppercase"
                >Searching Directory...</span
              >
            </div>
          }

          @for (user of searchResults(); track user.email; let index = $index) {
            <button
              type="button"
              class="group flex w-full items-center gap-3 p-3 text-left transition-colors hover:bg-base-200"
              [class.bg-base-200]="activeIndex() === index"
              (click)="selectUser(user)">
              <app-avatar
                [photoUrl]="user.photoUrl"
                [displayName]="user.displayName"
                [size]="40"
                class="rounded-full ring-1 ring-base-300" />
              <div class="min-w-0 flex-1">
                <div
                  class="truncate text-sm font-semibold transition-colors group-hover:text-primary">
                  {{ user.displayName }}
                </div>
                <div class="truncate text-xs text-base-content/60">{{ user.email }}</div>
                @if (user.jobTitle) {
                  <div
                    class="truncate text-[10px] font-medium tracking-wider text-base-content/40 uppercase">
                    {{ user.jobTitle }}
                  </div>
                }
              </div>
            </button>
          }

          @if (!isSearching() && searchResults().length === 0 && searchControl.value) {
            <div class="flex flex-col items-center justify-center py-10 text-base-content/30">
              <app-icon iconCode="person_search" class="mb-2 text-3xl opacity-20" />
              <span class="text-xs font-medium">No results found</span>
            </div>
          }
        </div>
      }
    </div>
  `,
  host: {
    class: 'block w-full',
    '(document:click)': 'onDocumentClick($event)',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserSearch {
  private readonly userSearchService = inject(UserSearchService);
  private readonly elementRef = inject(ElementRef);

  /** Optional list of users to search locally. If not provided, will search via API. */
  readonly userOptions = input<UserSearchResult[] | null>(null);
  /** If true, only search within userOptions and don't call the API. */
  readonly onlyShowOptions = input<boolean>(false);
  /** List of emails to exclude from search results. */
  readonly excludeEmails = input<string[]>([]);
  /** The module path for the API endpoint (e.g., 'task-tracker' or 'whiteboard') */
  readonly modulePath = input<string>('task-tracker');

  /** Optional placeholder text for the search input. */
  readonly placeholder = input<string>('Search for people...');

  /** Emits when a user is selected */
  readonly userSelected = output<UserSearchResult>();

  protected readonly searchContainer = viewChild<ElementRef>('searchContainer');
  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly searchResults = signal<UserSearchResult[]>([]);
  protected readonly isSearching = signal(false);
  protected readonly showDropdown = signal(false);
  protected readonly activeIndex = signal(-1);

  constructor() {
    this.searchControl.valueChanges
      .pipe(
        startWith(''),
        debounceTime(300),
        distinctUntilChanged(),
        tap((query) => {
          const options = this.userOptions();
          if (!options && (!query || query.length < 2)) {
            this.searchResults.set([]);
            this.isSearching.set(false);
            this.showDropdown.set(false);
          }
        }),
        filter((query) => {
          const options = this.userOptions();
          return !!options || (!!query && query.length >= 2);
        }),
        tap((query) => {
          this.isSearching.set(true);
          // Only show dropdown on value change if user has typed something
          if (query && query.length > 0) {
            this.showDropdown.set(true);
          }
        }),
        switchMap((query) => {
          const options = this.userOptions();
          const lowerQuery = (query ?? '').toLowerCase();

          if (!options) {
            if (this.onlyShowOptions()) {
              return of({ results: [], loading: false });
            }
            return this.userSearchService
              .searchUsers(query!, this.modulePath())
              .pipe(map((results) => ({ results, loading: false })));
          }

          const localResults = lowerQuery
            ? options.filter(
                (u: UserSearchResult) =>
                  u.displayName.toLowerCase().includes(lowerQuery) ||
                  u.email.toLowerCase().includes(lowerQuery),
              )
            : options;

          if (this.onlyShowOptions()) {
            return of({ results: localResults, loading: false });
          }

          if (!query || query.length < 2) {
            return of({ results: localResults, loading: false });
          }

          return this.userSearchService.searchUsers(query!, this.modulePath()).pipe(
            map((apiResults) => {
              const combined = [...localResults];
              const seen = new Set(localResults.map((u) => u.email.toLowerCase()));

              for (const user of apiResults) {
                if (!seen.has(user.email.toLowerCase())) {
                  combined.push(user);
                  seen.add(user.email.toLowerCase());
                }
              }
              return { results: combined, loading: false };
            }),
            startWith({ results: localResults, loading: true }),
          );
        }),
      )
      .subscribe({
        next: ({ results, loading }) => {
          const excluded = new Set(this.excludeEmails().map((email) => toAssigneeEmailKey(email)));
          const filteredResults = results.filter(
            (user) => !excluded.has(toAssigneeEmailKey(user.email)),
          );
          this.searchResults.set(filteredResults);
          this.isSearching.set(loading);
          const currentIndex = this.activeIndex();
          if (filteredResults.length === 0) {
            this.activeIndex.set(-1);
          } else if (currentIndex < 0 || currentIndex >= filteredResults.length) {
            this.activeIndex.set(0);
          }
        },
        error: () => {
          this.isSearching.set(false);
        },
      });
  }

  onDocumentClick(event: MouseEvent) {
    if (!this.elementRef.nativeElement.contains(event.target)) {
      this.showDropdown.set(false);
    }
  }

  protected onFocus() {
    this.showDropdown.set(true);
    if (this.userOptions()) {
      if (this.searchResults().length === 0) {
        this.searchResults.set(this.userOptions() || []);
      }
    }
    if (this.searchResults().length > 0) {
      this.activeIndex.set(0);
    }
  }

  protected onKeyDown(event: KeyboardEvent) {
    const results = this.searchResults();
    if (!this.showDropdown() || results.length === 0) return;

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.activeIndex.update((index) => (index + 1) % results.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.activeIndex.update((index) =>
        index <= 0 ? results.length - 1 : Math.max(index - 1, 0),
      );
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const index = this.activeIndex();
      if (index >= 0 && index < results.length) {
        this.selectUser(results[index]);
      }
    }
  }

  protected selectUser(user: UserSearchResult) {
    this.userSelected.emit(user);
    this.searchControl.setValue('', { emitEvent: false });
    this.searchResults.set([]);
    this.showDropdown.set(false);
    this.activeIndex.set(-1);
  }
}
