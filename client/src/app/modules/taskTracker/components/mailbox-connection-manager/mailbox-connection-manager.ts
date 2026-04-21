import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { ToastService } from 'app/components/toast/toast.service';
import { debounceTime, distinctUntilChanged, of, switchMap } from 'rxjs';
import {
  MailboxConnection,
  MailboxConnectionService,
  MailboxPreviewResponse,
  SharedMailboxSearchResult,
} from '../../services/mailbox-connection-service';

@Component({
  selector: 'app-mailbox-connection-manager',
  imports: [Button, CommonModule, FormsModule, Icon, ReactiveFormsModule],
  template: `
    <div class="space-y-4">
      @if (loading()) {
        <div
          class="rounded-xl border border-base-300 bg-base-200/30 px-4 py-6 text-sm text-base-content/60">
          Loading mailbox connection...
        </div>
      } @else if (connection(); as activeConnection) {
        <div class="rounded-xl border border-base-300 bg-base-200/30 p-4">
          <div class="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
            <div class="space-y-3">
              <div class="flex items-center gap-2">
                <app-icon iconCode="mail" class="text-base-content/60" />
                <div class="text-sm font-semibold text-base-content">
                  {{ activeConnection.mailboxDisplayName || activeConnection.mailboxEmail }}
                </div>
              </div>
              <div class="text-sm text-base-content/65">{{ activeConnection.mailboxEmail }}</div>
              <div class="grid gap-1 text-xs text-base-content/55">
                <div>Connected by {{ activeConnection.connectedByDisplayName }}</div>
                <div>Connected {{ activeConnection.createdUtc | date: 'medium' }}</div>
                <div>
                  Last poll
                  {{
                    activeConnection.lastPollUtc
                      ? (activeConnection.lastPollUtc | date: 'medium')
                      : 'Not polled yet'
                  }}
                </div>
              </div>

              <div class="grid gap-3 md:grid-cols-2">
                <div class="rounded-xl border border-base-300 bg-base-100 p-4">
                  <div class="mb-1 flex items-center gap-2 text-sm font-bold text-base-content/70">
                    <app-icon iconCode="mark_email_unread" class="text-base-content/50" />
                    Only new emails
                  </div>
                  <div class="text-sm text-base-content/80">
                    {{ activeConnection.onlyNewEmails ? 'Enabled' : 'Disabled' }}
                  </div>
                  <div class="mt-1 text-[10px] font-medium text-base-content/45">
                    @if (activeConnection.onlyNewEmails) {
                      Backlog was skipped when this mailbox was connected.
                    } @else {
                      Existing mailbox emails were eligible during the initial import window.
                    }
                  </div>
                </div>

                <div class="rounded-xl border border-base-300 bg-base-100 p-4">
                  <div class="mb-1 flex items-center gap-2 text-sm font-bold text-base-content/70">
                    <app-icon iconCode="calendar_month" class="text-base-content/50" />
                    Initial start date
                  </div>
                  <div class="text-sm text-base-content/80">
                    {{
                      activeConnection.initialImportStartUtc
                        ? (activeConnection.initialImportStartUtc | date: 'mediumDate')
                        : activeConnection.onlyNewEmails
                          ? 'Not used'
                          : 'Full backlog'
                    }}
                  </div>
                  <div class="mt-1 text-[10px] font-medium text-base-content/45">
                    Reconnect the mailbox to change the initial import behavior.
                  </div>
                </div>
              </div>

              <label
                class="flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-100 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
                [class.border-primary/20]="deleteProcessedEmails()"
                [class.bg-primary/5]="deleteProcessedEmails()">
                <div class="flex min-w-0 items-center gap-3">
                  <div
                    class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                    [class.bg-primary/10]="deleteProcessedEmails()"
                    [class.text-primary]="deleteProcessedEmails()">
                    <app-icon iconCode="delete" class="text-lg" />
                  </div>
                  <div class="min-w-0">
                    <div class="text-sm font-bold text-base-content/70">
                      Delete processed emails
                    </div>
                    <div class="text-[10px] font-medium text-base-content/45">
                      Remove emails from the shared mailbox after tasks or comments are created
                      successfully.
                    </div>
                  </div>
                </div>

                <input
                  type="checkbox"
                  class="checkbox checkbox-sm checkbox-primary"
                  [ngModel]="deleteProcessedEmails()"
                  [disabled]="!canManageMailbox() || busy()"
                  (ngModelChange)="deleteProcessedEmails.set($event)" />
              </label>
            </div>

            <div class="flex shrink-0 flex-col gap-2">
              <app-button
                color="Primary"
                size="Small"
                text="Save Email Settings"
                classes="btn-soft"
                [disabled]="!canManageMailbox() || busy() || !settingsDirty()"
                [loading]="busy()"
                (click)="updateMailbox()" />
              <app-button
                color="Error"
                size="Small"
                text="Disconnect"
                classes="btn-outline"
                [disabled]="!canManageMailbox() || busy()"
                [loading]="busy()"
                (click)="disconnectMailbox()" />
            </div>
          </div>
        </div>
      } @else {
        <div class="space-y-4 rounded-xl border border-base-300 bg-base-200/30 p-4">
          <div class="space-y-2">
            <label
              class="text-xs font-bold tracking-wider text-base-content/50 uppercase"
              for="mailbox-search">
              Shared Mailbox
            </label>
            <input
              id="mailbox-search"
              type="text"
              class="input w-full border-base-300 bg-base-100"
              placeholder="Search by mailbox name or email"
              [formControl]="searchControl" />
            @if (showNoMailboxMatches()) {
              <p class="text-xs font-semibold text-error">No matching mailboxes found</p>
            } @else {
              <p class="text-xs text-base-content/50">
                Search Microsoft Graph for a shared mailbox to connect to this project.
              </p>
            }
          </div>

          <label
            class="flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-100 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
            [class.border-primary/20]="deleteProcessedEmails()"
            [class.bg-primary/5]="deleteProcessedEmails()">
            <div class="flex min-w-0 items-center gap-3">
              <div
                class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                [class.bg-primary/10]="deleteProcessedEmails()"
                [class.text-primary]="deleteProcessedEmails()">
                <app-icon iconCode="delete" class="text-lg" />
              </div>
              <div class="min-w-0">
                <div class="text-sm font-bold text-base-content/70">Delete processed emails</div>
                <div class="text-[10px] font-medium text-base-content/45">
                  Remove emails from the shared mailbox after tasks or comments are created
                  successfully.
                </div>
              </div>
            </div>

            <input
              type="checkbox"
              class="checkbox checkbox-sm checkbox-primary"
              [ngModel]="deleteProcessedEmails()"
              [disabled]="!canManageMailbox() || busy() || testing()"
              (ngModelChange)="deleteProcessedEmails.set($event)" />
          </label>

          <div class="rounded-xl border border-base-300 bg-base-100 p-4">
            <div class="mb-3 flex items-center gap-2">
              <app-icon iconCode="mail_lock" class="text-base-content/50" />
              <div class="text-sm font-bold text-base-content/70">Initial import rules</div>
            </div>

            <label
              class="flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-200/40 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
              [class.border-primary/20]="onlyNewEmails()"
              [class.bg-primary/5]="onlyNewEmails()">
              <div class="flex min-w-0 items-center gap-3">
                <div
                  class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                  [class.bg-primary/10]="onlyNewEmails()"
                  [class.text-primary]="onlyNewEmails()">
                  <app-icon iconCode="mark_email_unread" class="text-lg" />
                </div>
                <div class="min-w-0">
                  <div class="text-sm font-bold text-base-content/70">Only new emails</div>
                  <div class="text-[10px] font-medium text-base-content/45">
                    Skip the current backlog and start importing emails that arrive after setup.
                  </div>
                </div>
              </div>

              <input
                type="checkbox"
                class="checkbox checkbox-sm checkbox-primary"
                [ngModel]="onlyNewEmails()"
                [disabled]="!canManageMailbox() || busy() || testing()"
                (ngModelChange)="toggleOnlyNewEmails($event)" />
            </label>

            <div class="mt-3 grid gap-3 md:grid-cols-[minmax(0,1fr)_auto] md:items-end">
              <label class="space-y-2">
                <span class="text-xs font-bold tracking-wider text-base-content/50 uppercase">
                  Start Date
                </span>
                <input
                  id="mailbox-start-date"
                  type="date"
                  class="input w-full border-base-300 bg-base-100"
                  [ngModel]="initialImportStartDate()"
                  [disabled]="onlyNewEmails() || !canManageMailbox() || busy() || testing()"
                  (ngModelChange)="initialImportStartDate.set($event || '')" />
              </label>

              <div
                class="rounded-xl border border-dashed border-base-300 px-3 py-3 text-xs text-base-content/55">
                @if (onlyNewEmails()) {
                  Start date is ignored while only new emails is enabled.
                } @else if (initialImportStartDate()) {
                  Emails received on or after this date will be included in the first import.
                } @else {
                  Leaving this empty will make the full mailbox backlog eligible on first import.
                }
              </div>
            </div>
          </div>

          @if (searching()) {
            <div class="text-sm text-base-content/60">Searching shared mailboxes...</div>
          }

          @if (searchResults().length > 0) {
            <div class="space-y-2">
              @for (result of searchResults(); track result.id) {
                <button
                  type="button"
                  class="flex w-full cursor-pointer items-start justify-between gap-3 rounded-xl border px-3 py-3 text-left transition hover:border-primary/40 hover:bg-primary/5"
                  [class.border-primary]="selectedMailbox()?.id === result.id"
                  [class.bg-primary/5]="selectedMailbox()?.id === result.id"
                  [class.border-base-300]="selectedMailbox()?.id !== result.id"
                  [class.bg-base-100]="selectedMailbox()?.id !== result.id"
                  (click)="selectMailbox(result)">
                  <div class="min-w-0">
                    <div class="truncate text-sm font-semibold text-base-content">
                      {{ result.displayName }}
                    </div>
                    <div class="truncate text-xs text-base-content/55">{{ result.email }}</div>
                  </div>
                  @if (selectedMailbox()?.id === result.id) {
                    <app-icon iconCode="check_circle" class="shrink-0 text-primary" />
                  }
                </button>
              }
            </div>
          }

          <div class="flex justify-end gap-2">
            <app-button
              color="Default"
              size="Small"
              text="Test"
              icon="science"
              classes="btn-outline"
              [disabled]="!selectedMailbox() || busy() || testing() || !canManageMailbox()"
              [loading]="testing()"
              (click)="previewMailbox()" />
            <app-button
              color="Primary"
              size="Small"
              text="Connect Mailbox"
              classes="btn-soft"
              [disabled]="!selectedMailbox() || busy() || testing() || !canManageMailbox()"
              [loading]="busy()"
              (click)="connectMailbox()" />
          </div>

          @if (previewError()) {
            <div class="rounded-xl border border-error/30 bg-error/10 px-4 py-3 text-sm text-error">
              {{ previewError() }}
            </div>
          }

          @if (preview(); as previewResult) {
            <div class="rounded-xl border border-base-300 bg-base-100 p-4">
              <div class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
                <div class="space-y-1">
                  <div class="flex items-center gap-2">
                    <app-icon iconCode="preview" class="text-base-content/55" />
                    <div class="text-sm font-bold text-base-content/80">Test results</div>
                  </div>
                  <div class="text-xs text-base-content/55">
                    @if (previewResult.sampleMode === 'referenceOnly') {
                      No current backlog emails will be imported. These samples are for mailbox
                      verification only.
                    } @else {
                      This count reflects emails that would create new tasks during the initial
                      import.
                    }
                  </div>
                </div>

                <div class="rounded-xl bg-primary/10 px-4 py-3 text-right">
                  <div class="text-[10px] font-bold tracking-wider text-primary/70 uppercase">
                    Task Count
                  </div>
                  <div class="text-2xl font-black text-primary">{{ previewResult.taskCount }}</div>
                </div>
              </div>

              @if (previewResult.sampleEmails.length > 0) {
                <div class="mt-4 space-y-2">
                  <div class="text-xs font-bold tracking-wider text-base-content/50 uppercase">
                    Latest 5 Emails
                  </div>
                  @for (sample of previewResult.sampleEmails; track sample.messageId || $index) {
                    <div
                      class="flex flex-col gap-3 rounded-xl border border-base-300 bg-base-200/30 px-3 py-3 md:flex-row md:items-center md:justify-between">
                      <div class="min-w-0 space-y-1">
                        <div class="truncate text-sm font-semibold text-base-content">
                          {{ sample.subject || 'No Subject' }}
                        </div>
                        <div class="truncate text-xs text-base-content/55">
                          {{ sample.fromDisplayName || sample.fromEmail || 'Unknown sender' }}
                        </div>
                        <div class="text-[10px] font-medium text-base-content/45">
                          {{
                            sample.receivedUtc
                              ? (sample.receivedUtc | date: 'medium')
                              : 'Received time unavailable'
                          }}
                        </div>
                      </div>

                      <div
                        class="badge badge-sm font-bold uppercase"
                        [class.badge-primary]="sample.classification === 'task'"
                        [class.badge-accent]="sample.classification === 'comment'"
                        [class.badge-ghost]="sample.classification === 'reference-only'"
                        [attr.title]="
                          sample.classification === 'reference-only' ? referenceOnlyTooltip : null
                        ">
                        {{ sample.classification }}
                      </div>
                    </div>
                  }
                </div>
              } @else {
                <div
                  class="mt-4 rounded-xl border border-dashed border-base-300 px-3 py-4 text-sm text-base-content/50">
                  No emails matched the current preview settings.
                </div>
              }
            </div>
          }
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MailboxConnectionManager implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly mailboxService = inject(MailboxConnectionService);
  private readonly toastService = inject(ToastService);
  protected readonly referenceOnlyTooltip =
    'This email is shown for verification only. When Only new emails is enabled, existing mailbox emails are not imported.';

  /** TaskTracker project identifier. */
  readonly projectId = input(0);

  /** Whether the current user can manage the mailbox connection. */
  readonly canManageMailbox = input(false);

  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly connection = signal<MailboxConnection | null>(null);
  protected readonly searchResults = signal<SharedMailboxSearchResult[]>([]);
  protected readonly selectedMailbox = signal<SharedMailboxSearchResult | null>(null);
  protected readonly preview = signal<MailboxPreviewResponse | null>(null);
  protected readonly previewError = signal<string | null>(null);
  protected readonly searchTerm = signal('');
  protected readonly deleteProcessedEmails = signal(false);
  protected readonly onlyNewEmails = signal(true);
  protected readonly initialImportStartDate = signal('');
  protected readonly loading = signal(true);
  protected readonly searching = signal(false);
  protected readonly busy = signal(false);
  protected readonly testing = signal(false);
  protected readonly hasSearchTerm = computed(() => this.searchTerm().trim().length > 0);
  protected readonly showNoMailboxMatches = computed(
    () => this.hasSearchTerm() && !this.searching() && this.searchResults().length === 0,
  );
  protected readonly settingsDirty = computed(
    () =>
      !!this.connection() &&
      this.connection()!.deleteProcessedEmails !== this.deleteProcessedEmails(),
  );

  constructor() {
    effect(() => {
      if (this.busy() || this.testing() || !this.canManageMailbox()) {
        this.searchControl.disable({ emitEvent: false });
        return;
      }

      this.searchControl.enable({ emitEvent: false });
    });
  }

  ngOnInit() {
    this.loadConnection();

    this.searchControl.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        switchMap((value) => {
          const searchTerm = value.trim();
          this.searchTerm.set(searchTerm);
          this.selectedMailbox.set(null);
          this.preview.set(null);
          if (!searchTerm) {
            this.searchResults.set([]);
            this.searching.set(false);
            return of<SharedMailboxSearchResult[]>([]);
          }

          this.searching.set(true);
          return this.mailboxService.searchSharedMailboxes(this.projectId(), searchTerm);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (results) => {
          this.searchResults.set(results);
          this.searching.set(false);
        },
        error: () => {
          this.searching.set(false);
          this.searchResults.set([]);
          this.toastService.error('Email Integration', 'Failed to search shared mailboxes.');
        },
      });
  }

  protected selectMailbox(mailbox: SharedMailboxSearchResult) {
    this.selectedMailbox.set(mailbox);
    this.preview.set(null);
    this.previewError.set(null);
  }

  protected toggleOnlyNewEmails(value: boolean) {
    this.onlyNewEmails.set(value);
    if (value) {
      this.initialImportStartDate.set('');
    }
    this.preview.set(null);
    this.previewError.set(null);
  }

  protected previewMailbox() {
    const mailbox = this.selectedMailbox();
    if (!mailbox) {
      return;
    }

    this.testing.set(true);
    this.preview.set(null);
    this.previewError.set(null);
    this.mailboxService
      .previewMailbox(this.projectId(), {
        mailboxUserId: mailbox.id,
        mailboxEmail: mailbox.email,
        mailboxDisplayName: mailbox.displayName,
        onlyNewEmails: this.onlyNewEmails(),
        initialImportStartUtc: this.getInitialImportStartUtc(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (preview) => {
          this.preview.set(preview);
          this.testing.set(false);
        },
        error: (error: unknown) => {
          const message = this.getErrorMessage(error, 'Failed to preview mailbox emails.');
          this.previewError.set(message);
          this.toastService.error('Email Integration', message);
          this.testing.set(false);
        },
      });
  }

  protected connectMailbox() {
    const mailbox = this.selectedMailbox();
    if (!mailbox) {
      return;
    }

    this.busy.set(true);
    this.mailboxService
      .connectMailbox(this.projectId(), {
        mailboxEmail: mailbox.email,
        mailboxDisplayName: mailbox.displayName,
        mailboxUserId: mailbox.id,
        deleteProcessedEmails: this.deleteProcessedEmails(),
        onlyNewEmails: this.onlyNewEmails(),
        initialImportStartUtc: this.getInitialImportStartUtc(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (connection) => {
          this.connection.set(connection);
          this.applyConnectionState(connection);
          this.searchResults.set([]);
          this.searchTerm.set('');
          this.selectedMailbox.set(null);
          this.preview.set(null);
          this.previewError.set(null);
          this.searchControl.setValue('', { emitEvent: false });
          this.toastService.success('Email Integration', 'Shared mailbox connected successfully.');
          this.busy.set(false);
        },
        error: () => {
          this.toastService.error('Email Integration', 'Failed to connect the shared mailbox.');
          this.busy.set(false);
        },
      });
  }

  protected updateMailbox() {
    if (!this.connection()) {
      return;
    }

    this.busy.set(true);
    this.mailboxService
      .updateMailbox(this.projectId(), {
        deleteProcessedEmails: this.deleteProcessedEmails(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (connection) => {
          this.connection.set(connection);
          this.applyConnectionState(connection);
          this.toastService.success('Email Integration', 'Email settings updated.');
          this.busy.set(false);
        },
        error: () => {
          this.toastService.error('Email Integration', 'Failed to update email settings.');
          this.busy.set(false);
        },
      });
  }

  protected disconnectMailbox() {
    if (!this.connection() || !window.confirm('Disconnect this shared mailbox from the project?')) {
      return;
    }

    this.busy.set(true);
    this.mailboxService
      .disconnectMailbox(this.projectId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.connection.set(null);
          this.resetDisconnectedState();
          this.toastService.success('Email Integration', 'Shared mailbox disconnected.');
          this.busy.set(false);
        },
        error: () => {
          this.toastService.error('Email Integration', 'Failed to disconnect the shared mailbox.');
          this.busy.set(false);
        },
      });
  }

  private loadConnection() {
    this.loading.set(true);
    this.mailboxService
      .getConnection(this.projectId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (connection) => {
          this.connection.set(connection);
          if (connection) {
            this.applyConnectionState(connection);
          } else {
            this.resetDisconnectedState();
          }
          this.loading.set(false);
        },
        error: () => {
          this.toastService.error(
            'Email Integration',
            'Failed to load mailbox connection details.',
          );
          this.loading.set(false);
        },
      });
  }

  private applyConnectionState(connection: MailboxConnection) {
    this.deleteProcessedEmails.set(connection.deleteProcessedEmails);
    this.onlyNewEmails.set(connection.onlyNewEmails);
    this.initialImportStartDate.set(this.formatDateInput(connection.initialImportStartUtc));
  }

  private resetDisconnectedState() {
    this.deleteProcessedEmails.set(false);
    this.onlyNewEmails.set(true);
    this.initialImportStartDate.set('');
    this.preview.set(null);
    this.previewError.set(null);
  }

  private getInitialImportStartUtc() {
    if (this.onlyNewEmails() || !this.initialImportStartDate()) {
      return undefined;
    }

    const [year, month, day] = this.initialImportStartDate()
      .split('-')
      .map((value) => Number(value));
    if (!year || !month || !day) {
      return undefined;
    }

    return new Date(year, month - 1, day).getTime();
  }

  private formatDateInput(timestamp?: number) {
    if (!timestamp) {
      return '';
    }

    const date = new Date(timestamp);
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private getErrorMessage(error: unknown, fallbackMessage: string) {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) {
        return error.error;
      }

      if (
        error.error &&
        typeof error.error === 'object' &&
        'error' in error.error &&
        typeof error.error.error === 'string' &&
        error.error.error.trim()
      ) {
        return error.error.error;
      }

      if (typeof error.message === 'string' && error.message.trim()) {
        return error.message;
      }
    }

    return fallbackMessage;
  }
}
