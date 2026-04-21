import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Modal } from 'app/components/modal/modal';
import { ToastService } from 'app/components/toast/toast.service';
import { EmailSubscriptionService } from 'app/modules/newProjects/services/email-subscription';
import {
  CreateEmailSubscriptionRequest,
  EmailSubscriptionViewModel,
  ScheduleConfig,
  UpdateEmailSubscriptionRequest,
} from 'app/modules/newProjects/viewmodels/email-subscription';

type FrequencyOption = {
  value: 'daily' | 'weekly' | 'monthly';
  label: string;
  description: string;
};

type AgGridTextFilter = { filterType: 'text'; type: string; filter: string };
type AgGridNumberFilter = { filterType: 'number'; type: string; filter: number; filterTo?: number };
type AgGridSetFilter = { filterType: 'set'; values: string[] };
type AgGridDateFilter = { filterType: 'date'; type: string; dateFrom: string; dateTo?: string };
type AgGridCombinedFilter = {
  filterType: string;
  operator: 'AND' | 'OR';
  condition1: AgGridTextFilter | AgGridNumberFilter | AgGridDateFilter;
  condition2: AgGridTextFilter | AgGridNumberFilter | AgGridDateFilter;
};
type AgGridFilter =
  | AgGridTextFilter
  | AgGridNumberFilter
  | AgGridSetFilter
  | AgGridDateFilter
  | AgGridCombinedFilter;

type NewProjectsFilterConfig = {
  agGridFilterModel: Record<string, AgGridFilter>;
  agGridFieldLabels: Record<string, string>;
  profitCenters: string[];
  orgLevels: Record<number, { code: string; label: string }[]>;
  orgLevelLabels: Record<number, string>;
};

type FilterDisplayItem = { label: string; value: string };
type DayOfMonthOption = { value: number; label: string };
type TimeOption = { key: string; hour: number; minute: number; label: string };
type StoredFilterConfig = {
  chargeType: string;
  agGridFilterModel: Record<string, AgGridFilter>;
  profitCenters: string[];
  orgLevels: Record<number, { code: string; label: string }[]>;
};
type FilterChangeOption = {
  id: string;
  label: string;
  savedValue: string;
  currentValue: string;
  status: 'added' | 'removed' | 'changed';
};
type FilterComparisonItem = {
  id: string;
  label: string;
  savedValue: string;
  currentValue: string;
  status: 'added' | 'removed' | 'changed' | 'unchanged';
};

@Component({
  selector: 'app-email-subscription-dialog',
  imports: [Button, Checkbox, DropDown, Modal, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [(visible)]="visible"
      [height]="'Large'"
      [width]="'Medium'"
      [title]="
        existingSubscription()
          ? 'Edit ' + subscriptionLabel() + ' Email Subscription'
          : 'Create ' + subscriptionLabel() + ' Email Subscription'
      ">
      @if (visible()) {
        <form [formGroup]="form" class="space-y-5">
          <div>
            <div class="label">
              <span class="label-text font-semibold">Frequency</span>
            </div>
            <div class="grid gap-3 md:grid-cols-3">
              @for (option of frequencyOptions; track option.value) {
                <label
                  class="flex cursor-pointer flex-col gap-1 rounded-lg border p-3 transition-colors"
                  [class.border-primary]="form.get('scheduleType')?.value === option.value"
                  [class.bg-primary]="form.get('scheduleType')?.value === option.value"
                  [class.bg-opacity-5]="form.get('scheduleType')?.value === option.value"
                  [class.border-base-300]="form.get('scheduleType')?.value !== option.value">
                  <div class="flex items-center gap-2">
                    <input
                      type="radio"
                      formControlName="scheduleType"
                      [value]="option.value"
                      class="radio radio-sm radio-primary" />
                    <span class="font-semibold">{{ option.label }}</span>
                  </div>
                  <p class="pl-6 text-xs text-base-content/60">{{ option.description }}</p>
                </label>
              }
            </div>
          </div>
          <div>
            <div class="label">
              <span class="label-text font-semibold">Delivery Time</span>
            </div>
            <div class="rounded-lg border border-base-300 p-3">
              <div class="flex flex-wrap items-center gap-2">
                <app-dropdown
                  formControlName="deliveryTime"
                  [items]="timeOptions"
                  class="w-44"
                  [controlSize]="36"
                  [itemSize]="40">
                  <ng-template #selected let-item>
                    <span class="block px-1">{{ item.label }}</span>
                  </ng-template>
                  <ng-template #item let-item>
                    <span class="block w-full px-3 py-2">{{ item.label }}</span>
                  </ng-template>
                </app-dropdown>
                <span class="pl-1 text-sm text-base-content/60">{{ timeZoneId() }}</span>
              </div>
            </div>
          </div>
          @if (form.get('scheduleType')?.value === 'monthly') {
            <div>
              <div class="label">
                <span class="label-text font-semibold">Day of Month</span>
              </div>
              <div class="rounded-lg border border-base-300 p-3">
                <div class="flex flex-wrap items-center gap-2">
                  <app-dropdown
                    formControlName="dayOfMonth"
                    [items]="dayOfMonthOptions"
                    class="w-44"
                    [controlSize]="36"
                    [itemSize]="40">
                    <ng-template #selected let-item>
                      <span class="block px-1">{{ item.label }}</span>
                    </ng-template>
                    <ng-template #item let-item>
                      <span class="block w-full px-3 py-2">{{ item.label }}</span>
                    </ng-template>
                  </app-dropdown>
                </div>
              </div>
            </div>
          }
          <div>
            <div class="label">
              <span class="label-text font-semibold">
                {{
                  existingSubscription() ? 'Saved Subscription Filters' : 'Current Filters Applied'
                }}
              </span>
            </div>
            <div class="divide-y divide-base-300 rounded-lg border border-base-300 text-sm">
              @for (item of savedFilterSummary(); track item.label) {
                <div class="flex items-baseline gap-2 px-3 py-1.5">
                  <span class="shrink-0 font-medium text-base-content/60">{{ item.label }}:</span>
                  <span>{{ item.value }}</span>
                </div>
              }
            </div>
          </div>
          @if (existingSubscription()) {
            <div>
              <div class="label">
                <span class="label-text font-semibold">Current Page Filters</span>
              </div>
              <div class="divide-y divide-base-300 rounded-lg border border-base-300 text-sm">
                @for (item of currentFilterSummary(); track item.label) {
                  <div class="flex items-baseline gap-2 px-3 py-1.5">
                    <span class="shrink-0 font-medium text-base-content/60">{{ item.label }}:</span>
                    <span>{{ item.value }}</span>
                  </div>
                }
              </div>
            </div>
            <div>
              <div class="label">
                <span class="label-text font-semibold">Review Filter Sync</span>
              </div>
              <div class="space-y-3 rounded-lg border border-base-300 p-3 text-sm">
                <div class="flex flex-wrap gap-2">
                  <span class="badge gap-1 badge-sm badge-success">
                    Added {{ filterChangeCounts().added }}
                  </span>
                  <span class="badge gap-1 badge-sm badge-error">
                    Removed {{ filterChangeCounts().removed }}
                  </span>
                  <span class="badge gap-1 badge-sm badge-info">
                    Changed {{ filterChangeCounts().changed }}
                  </span>
                  <span class="badge gap-1 badge-sm">
                    Unchanged {{ filterChangeCounts().unchanged }}
                  </span>
                </div>
                @if (availableFilterChanges().length) {
                  <div class="space-y-2">
                    @for (change of availableFilterChanges(); track change.id) {
                      <label
                        class="flex cursor-pointer items-start gap-2 rounded-lg border border-base-300 p-2.5">
                        <input
                          #changeToggle
                          type="checkbox"
                          class="checkbox mt-0.5 checkbox-sm"
                          [checked]="isChangeSelected(change.id)"
                          (change)="toggleChangeSelection(change.id, changeToggle.checked)" />
                        <div class="flex min-w-0 flex-1 flex-col gap-1">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-medium">{{ change.label }}</span>
                            <span [class]="getStatusBadgeClass(change.status)">
                              {{ getStatusLabel(change.status) }}
                            </span>
                          </div>
                          <div class="grid gap-1 text-base-content/70">
                            <span>Saved: {{ change.savedValue }}</span>
                            <span>Current: {{ change.currentValue }}</span>
                          </div>
                        </div>
                      </label>
                    }
                  </div>
                } @else {
                  <div
                    class="rounded-lg border border-base-300 px-3 py-2 text-sm text-base-content/70">
                    No filter differences found.
                  </div>
                }
                @if (unchangedFilterComparisons().length) {
                  <div class="rounded-lg border border-base-300 bg-base-200/30 p-2.5">
                    <div
                      class="pb-1 text-xs font-semibold tracking-wide text-base-content/70 uppercase">
                      Unchanged Filters
                    </div>
                    <div class="flex flex-wrap gap-x-3 gap-y-1 text-xs text-base-content/70">
                      @for (item of unchangedFilterComparisons(); track item.id) {
                        <span>{{ item.label }}</span>
                      }
                    </div>
                  </div>
                }
              </div>
            </div>
          }
          @if (existingSubscription()) {
            <div>
              <app-checkbox formControlName="isActive" label="Active" />
            </div>
          }
          @if (saveError()) {
            <div role="alert" class="alert text-sm alert-error">
              <span>{{ saveError() }}</span>
            </div>
          }
        </form>
        <ng-template #footer>
          <div class="flex w-full items-center justify-between gap-2">
            <div class="flex gap-2">
              @if (existingSubscription()) {
                <app-button
                  type="button"
                  text="Delete"
                  color="Error"
                  classes="btn-ghost"
                  size="Small"
                  [disabled]="saving()"
                  (click)="deleteSubscription()" />
              }
            </div>
            <div class="flex gap-2">
              <app-button
                type="button"
                text="Cancel"
                color="Neutral"
                size="Small"
                [disabled]="saving()"
                (click)="visible.set(false)" />
              <app-button
                type="button"
                text="Save"
                color="Primary"
                size="Small"
                [disabled]="!canSave()"
                [loading]="saving()"
                (click)="save()" />
            </div>
          </div>
        </ng-template>
      }
    </app-modal>
  `,
})
export class EmailSubscriptionDialog {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);
  private readonly emailSubscriptionService = inject(EmailSubscriptionService);
  private readonly toastService = inject(ToastService);

  readonly visible = model<boolean>(false);
  readonly currentFilterConfig = input.required<unknown>();
  readonly chargeType = input<string>('');
  readonly existingSubscription = input<EmailSubscriptionViewModel | null>(null);
  readonly subscriptionLabel = input('Projects');

  readonly saved = output<void>();

  protected readonly minutes = [0, 15, 30, 45];
  protected readonly dayOfMonthOptions = this.buildDayOfMonthOptions();
  protected readonly timeOptions = this.buildTimeOptions();
  protected readonly form = this.createForm();
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly selectedChangeIds = signal<Set<string>>(new Set());
  protected readonly changeSelectionInitialized = signal(false);
  protected readonly formValueVersion = signal(0);
  protected readonly timeZoneId = computed(() => this.getValidTimeZoneId());
  protected readonly canSave = computed(() => {
    this.formValueVersion();
    const isValid = this.form.valid;
    if (this.saving() || !isValid) {
      return false;
    }
    const subscription = this.existingSubscription();
    if (!subscription) {
      return true;
    }
    if (this.selectedChangeIds().size > 0) {
      return true;
    }
    const formValue = this.form.getRawValue();
    const selectedTime = this.asTimeOption(formValue['deliveryTime']);
    const hour = selectedTime?.hour ?? 8;
    const minute = selectedTime?.minute ?? 0;
    const scheduleType = formValue['scheduleType'] as 'daily' | 'weekly' | 'monthly';
    const isActive = formValue['isActive'] !== false;
    const dayOfMonth = this.asDayOfMonthOption(formValue['dayOfMonth'])?.value ?? 1;
    return (
      scheduleType !== subscription.schedule.type ||
      hour !== subscription.schedule.hour ||
      minute !== subscription.schedule.minute ||
      (scheduleType === 'monthly' && dayOfMonth !== (subscription.schedule.dayOfMonth ?? 1)) ||
      isActive !== subscription.isActive
    );
  });
  protected readonly frequencyOptions: FrequencyOption[] = [
    {
      value: 'daily',
      label: 'Daily',
      description:
        'Delivered at the selected time with projects and proposals from the previous day.',
    },
    {
      value: 'weekly',
      label: 'Weekly',
      description:
        'Delivered every Monday at the selected time with a summary from the previous week.',
    },
    {
      value: 'monthly',
      label: 'Monthly',
      description:
        'Delivered on the selected day each month with a summary from the previous 31 days.',
    },
  ];
  protected readonly savedFilterSummary = computed<FilterDisplayItem[]>(() =>
    this.buildFilterSummary(this.getSavedDisplayFilterConfig()),
  );
  protected readonly currentFilterSummary = computed<FilterDisplayItem[]>(() =>
    this.buildFilterSummary(this.getCurrentDisplayFilterConfig()),
  );
  protected readonly filterComparisons = computed<FilterComparisonItem[]>(() => {
    const subscription = this.existingSubscription();
    if (!subscription) {
      return [];
    }
    const saved = this.getStoredFilterConfigFromSubscription(subscription);
    if (!saved) {
      return [];
    }
    const current = this.buildStoredFilterConfig();
    const comparisons: FilterComparisonItem[] = [];

    comparisons.push({
      id: 'profitCenters',
      label: 'Profit Centers',
      savedValue: this.formatStringArray(saved.profitCenters),
      currentValue: this.formatStringArray(current.profitCenters),
      status: this.getComparisonStatus(
        saved.profitCenters.length > 0,
        current.profitCenters.length > 0,
        this.areStringArraysEqual(saved.profitCenters, current.profitCenters),
      ),
    });

    const levelSet = new Set<number>([
      ...Object.keys(saved.orgLevels).map((x) => Number(x)),
      ...Object.keys(current.orgLevels).map((x) => Number(x)),
    ]);
    levelSet.forEach((level) => {
      const savedLevel = saved.orgLevels[level] ?? [];
      const currentLevel = current.orgLevels[level] ?? [];
      comparisons.push({
        id: `orgLevel:${level}`,
        label: this.getOrgLevelLabel(level),
        savedValue: this.formatOrgCodeArray(savedLevel),
        currentValue: this.formatOrgCodeArray(currentLevel),
        status: this.getComparisonStatus(
          savedLevel.length > 0,
          currentLevel.length > 0,
          this.areOrgCodeArraysEqual(savedLevel, currentLevel),
        ),
      });
    });

    const fieldSet = new Set<string>([
      ...Object.keys(saved.agGridFilterModel),
      ...Object.keys(current.agGridFilterModel),
    ]);
    fieldSet.forEach((field) => {
      const savedFilter = saved.agGridFilterModel[field];
      const currentFilter = current.agGridFilterModel[field];
      comparisons.push({
        id: `grid:${field}`,
        label: this.getGridFieldLabel(field),
        savedValue: savedFilter ? this.formatFilterValue(savedFilter, field) : '(none)',
        currentValue: currentFilter ? this.formatFilterValue(currentFilter, field) : '(none)',
        status: this.getComparisonStatus(
          !!savedFilter,
          !!currentFilter,
          this.areValuesEqual(savedFilter, currentFilter),
        ),
      });
    });

    return comparisons.sort((a, b) => a.label.localeCompare(b.label));
  });
  protected readonly availableFilterChanges = computed<FilterChangeOption[]>(() =>
    this.filterComparisons().filter(
      (item): item is FilterChangeOption => item.status !== 'unchanged',
    ),
  );
  protected readonly unchangedFilterComparisons = computed<FilterComparisonItem[]>(() =>
    this.filterComparisons().filter((item) => item.status === 'unchanged'),
  );
  protected readonly filterChangeCounts = computed(() => {
    const all = this.filterComparisons();
    return {
      added: all.filter((item) => item.status === 'added').length,
      removed: all.filter((item) => item.status === 'removed').length,
      changed: all.filter((item) => item.status === 'changed').length,
      unchanged: all.filter((item) => item.status === 'unchanged').length,
    };
  });

  constructor() {
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.formValueVersion.update((x) => x + 1);
    });
    effect(() => {
      const sub = this.existingSubscription();
      if (this.visible()) {
        this.saveError.set(null);
      }
      if (sub && this.visible()) {
        if (!this.changeSelectionInitialized()) {
          this.populateForm(sub);
          const changeIds = this.availableFilterChanges().map((change) => change.id);
          this.selectedChangeIds.set(new Set(changeIds));
          this.changeSelectionInitialized.set(true);
        }
      }
      if (!this.visible()) {
        this.resetForm();
        this.changeSelectionInitialized.set(false);
        this.selectedChangeIds.set(new Set());
        return;
      }
      if (!sub && !this.changeSelectionInitialized()) {
        this.resetForm();
      }
    });
  }

  protected save(): void {
    if (!this.canSave()) return;

    const timeZoneId = this.getValidTimeZoneId();

    this.saving.set(true);
    this.saveError.set(null);
    const formValue = this.form.getRawValue();
    const schedule = this.buildSchedule(formValue);
    const rollingWindowDays =
      formValue.scheduleType === 'monthly' ? 31 : formValue.scheduleType === 'weekly' ? 7 : 1;
    const subscription = this.existingSubscription();
    const storedFilterConfig = subscription
      ? this.getUpdatedStoredFilterConfig(subscription)
      : this.buildStoredFilterConfig();
    const subject = this.getSubscriptionSubject(storedFilterConfig.chargeType);

    if (subscription) {
      const request: UpdateEmailSubscriptionRequest = {
        subject,
        filterConfig: storedFilterConfig,
        schedule,
        timeZoneId,
        rollingWindowDays,
        isActive: formValue.isActive !== false,
      };
      this.emailSubscriptionService.update(subscription.id, request).subscribe({
        next: () => {
          this.saving.set(false);
          this.visible.set(false);
          this.saved.emit();
        },
        error: (err) => {
          this.saving.set(false);
          this.saveError.set(err?.error ?? 'An unexpected error occurred. Please try again.');
        },
      });
    } else {
      const request: CreateEmailSubscriptionRequest = {
        subject,
        filterConfig: storedFilterConfig,
        schedule,
        timeZoneId,
        rollingWindowDays,
      };
      this.emailSubscriptionService.create(request).subscribe({
        next: () => {
          this.saving.set(false);
          this.visible.set(false);
          this.saved.emit();
        },
        error: (err) => {
          this.saving.set(false);
          this.saveError.set(err?.error ?? 'An unexpected error occurred. Please try again.');
        },
      });
    }
  }

  protected toggleActive(): void {
    const subscription = this.existingSubscription();
    if (!subscription || this.saving()) return;

    this.saving.set(true);
    this.saveError.set(null);
    this.emailSubscriptionService.toggle(subscription.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.visible.set(false);
        this.saved.emit();
      },
      error: (err) => {
        const message = err?.error ?? 'An unexpected error occurred. Please try again.';
        this.saving.set(false);
        this.saveError.set(message);
        this.toastService.error(
          subscription.isActive ? 'Subscription Update Failed' : 'Subscription Activation Failed',
          message,
        );
      },
    });
  }

  protected isChangeSelected(changeId: string): boolean {
    return this.selectedChangeIds().has(changeId);
  }

  protected toggleChangeSelection(changeId: string, checked: boolean): void {
    this.selectedChangeIds.update((current) => {
      const next = new Set(current);
      if (checked) {
        next.add(changeId);
      } else {
        next.delete(changeId);
      }
      return next;
    });
  }

  protected getStatusLabel(status: 'added' | 'removed' | 'changed'): string {
    if (status === 'added') {
      return 'Will Add';
    }
    if (status === 'removed') {
      return 'Will Remove';
    }
    return 'Will Replace';
  }

  protected getStatusBadgeClass(status: 'added' | 'removed' | 'changed'): string {
    if (status === 'added') {
      return 'badge badge-sm badge-success';
    }
    if (status === 'removed') {
      return 'badge badge-sm badge-error';
    }
    return 'badge badge-sm badge-info';
  }

  protected deleteSubscription(): void {
    const subscription = this.existingSubscription();
    if (!subscription || this.saving()) return;

    if (!confirm(`Delete subscription "${subscription.subject}"?`)) {
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);
    this.emailSubscriptionService.delete(subscription.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.visible.set(false);
        this.saved.emit();
      },
      error: (err) => {
        this.saving.set(false);
        this.saveError.set(err?.error ?? 'An unexpected error occurred. Please try again.');
      },
    });
  }

  private createForm(): FormGroup {
    return this.fb.group({
      scheduleType: ['daily', Validators.required],
      deliveryTime: [this.getTimeOption(8, 0), Validators.required],
      dayOfMonth: [this.getDayOfMonthOption(1), Validators.required],
      isActive: [true],
    });
  }

  private resetForm(): void {
    this.form.reset({
      scheduleType: 'daily',
      deliveryTime: this.getTimeOption(8, 0),
      dayOfMonth: this.getDayOfMonthOption(1),
      isActive: true,
    });
  }

  private getSubscriptionSubject(chargeType: string): string {
    return chargeType === 'P' ? 'New Proposals' : 'New Signed Projects';
  }

  private normalizeChargeType(value: unknown): 'R' | 'P' {
    return String(value ?? '')
      .trim()
      .toUpperCase() === 'P'
      ? 'P'
      : 'R';
  }

  private getValidTimeZoneId(): string {
    const resolvedTimeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    if (!resolvedTimeZone) {
      return 'Etc/UTC';
    }

    try {
      new Intl.DateTimeFormat('en-US', { timeZone: resolvedTimeZone });
      return resolvedTimeZone;
    } catch {
      return 'Etc/UTC';
    }
  }

  private buildSchedule(formValue: Record<string, unknown>): ScheduleConfig {
    const type = formValue['scheduleType'] as 'daily' | 'weekly' | 'monthly';
    const selectedTime = this.asTimeOption(formValue['deliveryTime']);
    const selectedDayOfMonth = this.asDayOfMonthOption(formValue['dayOfMonth']);
    const hour = selectedTime?.hour ?? 8;
    const minute = selectedTime?.minute ?? 0;

    if (type === 'weekly') {
      return { type: 'weekly', daysOfWeek: [1], hour, minute };
    }
    if (type === 'monthly') {
      return { type: 'monthly', dayOfMonth: selectedDayOfMonth?.value ?? 1, hour, minute };
    }

    return { type: 'daily', hour, minute };
  }

  private buildStoredFilterConfig(): StoredFilterConfig {
    const current = (this.currentFilterConfig() ?? {}) as Partial<{
      agGridFilterModel: Record<string, AgGridFilter>;
      profitCenters: string[];
      orgLevels: Record<number, { code: string; label: string }[]>;
    }>;
    const chargeType = this.normalizeChargeType(this.chargeType());

    return {
      chargeType,
      agGridFilterModel: current.agGridFilterModel ?? {},
      profitCenters: current.profitCenters ?? [],
      orgLevels: current.orgLevels ?? {},
    };
  }

  private getUpdatedStoredFilterConfig(
    subscription: EmailSubscriptionViewModel,
  ): StoredFilterConfig {
    const saved = this.getStoredFilterConfigFromSubscription(subscription);
    if (!saved) {
      return this.buildStoredFilterConfig();
    }
    const current = this.buildStoredFilterConfig();
    const updated: StoredFilterConfig = {
      chargeType: saved.chargeType,
      agGridFilterModel: { ...saved.agGridFilterModel },
      profitCenters: [...saved.profitCenters],
      orgLevels: Object.fromEntries(
        Object.entries(saved.orgLevels).map(([level, codes]) => [Number(level), [...codes]]),
      ) as Record<number, { code: string; label: string }[]>,
    };

    this.selectedChangeIds().forEach((changeId) => {
      if (changeId === 'profitCenters') {
        updated.profitCenters = [...current.profitCenters];
        return;
      }
      if (changeId.startsWith('orgLevel:')) {
        const level = Number(changeId.replace('orgLevel:', ''));
        if (!Number.isNaN(level)) {
          updated.orgLevels[level] = [...(current.orgLevels[level] ?? [])];
        }
        return;
      }
      if (changeId.startsWith('grid:')) {
        const field = changeId.replace('grid:', '');
        const currentFieldFilter = current.agGridFilterModel[field];
        if (currentFieldFilter) {
          updated.agGridFilterModel[field] = currentFieldFilter;
        } else {
          delete updated.agGridFilterModel[field];
        }
      }
    });

    return updated;
  }

  private getStoredFilterConfigFromSubscription(
    subscription: EmailSubscriptionViewModel | null,
  ): StoredFilterConfig | null {
    if (!subscription) {
      return null;
    }
    const raw = subscription as Record<string, unknown>;
    const candidates = [
      raw['filterConfig'],
      raw['FilterConfig'],
      raw['filterConfigJson'],
      raw['FilterConfigJson'],
    ];
    for (const candidate of candidates) {
      const parsed = this.parseStoredFilterConfig(candidate);
      if (parsed) {
        return parsed;
      }
    }
    return null;
  }

  private parseStoredFilterConfig(value: unknown): StoredFilterConfig | null {
    if (!value) {
      return null;
    }
    if (typeof value === 'object') {
      return this.coerceStoredFilterConfig(value);
    }
    if (typeof value !== 'string') {
      return null;
    }
    try {
      const parsed = JSON.parse(value);
      if (!parsed || typeof parsed !== 'object') {
        return null;
      }
      return this.coerceStoredFilterConfig(parsed);
    } catch {
      return null;
    }
  }

  private getSavedDisplayFilterConfig(): NewProjectsFilterConfig {
    const stored =
      this.getStoredFilterConfigFromSubscription(this.existingSubscription()) ??
      this.buildStoredFilterConfig();
    const current = this.getCurrentFilterConfig();
    return {
      agGridFilterModel: stored.agGridFilterModel ?? {},
      agGridFieldLabels: current.agGridFieldLabels ?? {},
      profitCenters: stored.profitCenters ?? [],
      orgLevels: stored.orgLevels ?? {},
      orgLevelLabels: current.orgLevelLabels ?? {},
    };
  }

  private getCurrentDisplayFilterConfig(): NewProjectsFilterConfig {
    const current = this.getCurrentFilterConfig();
    return {
      agGridFilterModel: current.agGridFilterModel ?? {},
      agGridFieldLabels: current.agGridFieldLabels ?? {},
      profitCenters: current.profitCenters ?? [],
      orgLevels: current.orgLevels ?? {},
      orgLevelLabels: current.orgLevelLabels ?? {},
    };
  }

  private coerceStoredFilterConfig(value: unknown): StoredFilterConfig {
    const config = value as Partial<StoredFilterConfig>;
    return {
      chargeType: this.normalizeChargeType(config.chargeType),
      agGridFilterModel: config.agGridFilterModel ?? {},
      profitCenters: config.profitCenters ?? [],
      orgLevels: config.orgLevels ?? {},
    };
  }

  private populateForm(subscription: EmailSubscriptionViewModel): void {
    this.form.patchValue({
      scheduleType: subscription.schedule.type,
      deliveryTime: this.getTimeOption(subscription.schedule.hour, subscription.schedule.minute),
      dayOfMonth: this.getDayOfMonthOption(subscription.schedule.dayOfMonth ?? 1),
      isActive: subscription.isActive,
    });
  }

  private getCurrentFilterConfig(): NewProjectsFilterConfig {
    const current = (this.currentFilterConfig() ?? {}) as Partial<NewProjectsFilterConfig>;
    return {
      agGridFilterModel: current.agGridFilterModel ?? {},
      agGridFieldLabels: current.agGridFieldLabels ?? {},
      profitCenters: current.profitCenters ?? [],
      orgLevels: current.orgLevels ?? {},
      orgLevelLabels: current.orgLevelLabels ?? {},
    };
  }

  private buildFilterSummary(config: NewProjectsFilterConfig): FilterDisplayItem[] {
    const items: FilterDisplayItem[] = [];

    if (config.profitCenters.length) {
      items.push({ label: 'Profit Centers', value: config.profitCenters.join(', ') });
    }

    Object.entries(config.orgLevels).forEach(([level, codes]) => {
      const levelNum = Number(level);
      const label = config.orgLevelLabels[levelNum] ?? `Level ${levelNum}`;
      const names = codes.map((x) => x.label).join(', ');
      items.push({ label, value: names });
    });

    Object.entries(config.agGridFilterModel).forEach(([field, filter]) => {
      const fieldLabel = config.agGridFieldLabels[field];
      const label =
        fieldLabel && fieldLabel.trim().length ? fieldLabel : this.formatFieldName(field);
      items.push({ label, value: this.formatFilterValue(filter, field) });
    });

    return items;
  }

  private buildTimeOptions(): TimeOption[] {
    const options: TimeOption[] = [];
    for (let hour = 0; hour < 24; hour += 1) {
      for (const minute of this.minutes) {
        options.push({
          key: this.toTimeKey(hour, minute),
          hour,
          minute,
          label: this.formatTimeLabel(hour, minute),
        });
      }
    }
    return options;
  }

  private buildDayOfMonthOptions(): DayOfMonthOption[] {
    return Array.from({ length: 31 }, (_, index) => {
      const value = index + 1;
      return {
        value,
        label: this.formatDayOfMonthLabel(value),
      };
    });
  }

  private formatTimeLabel(hour: number, minute: number): string {
    const ampm = hour >= 12 ? 'PM' : 'AM';
    const displayHour = hour % 12 || 12;
    return `${displayHour}:${minute.toString().padStart(2, '0')} ${ampm}`;
  }

  private toTimeKey(hour: number, minute: number): string {
    return `${hour.toString().padStart(2, '0')}:${minute.toString().padStart(2, '0')}`;
  }

  private formatDayOfMonthLabel(dayOfMonth: number): string {
    const mod100 = dayOfMonth % 100;
    if (mod100 >= 11 && mod100 <= 13) {
      return `${dayOfMonth}th`;
    }
    const suffix =
      dayOfMonth % 10 === 1
        ? 'st'
        : dayOfMonth % 10 === 2
          ? 'nd'
          : dayOfMonth % 10 === 3
            ? 'rd'
            : 'th';
    return `${dayOfMonth}${suffix}`;
  }

  private getTimeOption(hour: number, minute: number): TimeOption {
    const key = this.toTimeKey(hour, minute);
    return (
      this.timeOptions.find((option) => option.key === key) ??
      this.timeOptions.find((option) => option.key === this.toTimeKey(8, 0)) ??
      this.timeOptions[0]
    );
  }

  private getDayOfMonthOption(dayOfMonth: number): DayOfMonthOption {
    return (
      this.dayOfMonthOptions.find((option) => option.value === dayOfMonth) ??
      this.dayOfMonthOptions[0]
    );
  }

  private asTimeOption(value: unknown): TimeOption | null {
    if (!value || typeof value !== 'object') {
      return null;
    }
    const option = value as Partial<TimeOption>;
    if (typeof option.hour !== 'number' || typeof option.minute !== 'number') {
      return null;
    }
    return this.getTimeOption(option.hour, option.minute);
  }

  private asDayOfMonthOption(value: unknown): DayOfMonthOption | null {
    if (!value || typeof value !== 'object') {
      return null;
    }
    const option = value as Partial<DayOfMonthOption>;
    if (typeof option.value !== 'number') {
      return null;
    }
    return this.getDayOfMonthOption(option.value);
  }

  private formatFieldName(field: string): string {
    return field
      .replace(/([A-Z])/g, ' $1')
      .replace(/^./, (s) => s.toUpperCase())
      .trim();
  }

  private getOrgLevelLabel(level: number): string {
    return this.getCurrentFilterConfig().orgLevelLabels[level] ?? `Level ${level}`;
  }

  private getGridFieldLabel(field: string): string {
    const fieldLabel = this.getCurrentFilterConfig().agGridFieldLabels[field];
    if (fieldLabel && fieldLabel.trim().length) {
      return fieldLabel;
    }
    return this.formatFieldName(field);
  }

  private formatStringArray(values: string[]): string {
    return values.length ? values.join(', ') : '(none)';
  }

  private getComparisonStatus(
    hasSavedValue: boolean,
    hasCurrentValue: boolean,
    valuesMatch: boolean,
  ): 'added' | 'removed' | 'changed' | 'unchanged' {
    if (valuesMatch) {
      return 'unchanged';
    }
    if (!hasSavedValue && hasCurrentValue) {
      return 'added';
    }
    if (hasSavedValue && !hasCurrentValue) {
      return 'removed';
    }
    return 'changed';
  }

  private formatOrgCodeArray(values: { code: string; label: string }[]): string {
    return values.length ? values.map((x) => x.label).join(', ') : '(none)';
  }

  private areStringArraysEqual(left: string[], right: string[]): boolean {
    return this.areValuesEqual(
      left.slice().sort((a, b) => a.localeCompare(b)),
      right.slice().sort((a, b) => a.localeCompare(b)),
    );
  }

  private areOrgCodeArraysEqual(
    left: { code: string; label: string }[],
    right: { code: string; label: string }[],
  ): boolean {
    const normalizedLeft = left
      .map((x) => ({ code: x.code, label: x.label }))
      .sort((a, b) => a.code.localeCompare(b.code));
    const normalizedRight = right
      .map((x) => ({ code: x.code, label: x.label }))
      .sort((a, b) => a.code.localeCompare(b.code));
    return this.areValuesEqual(normalizedLeft, normalizedRight);
  }

  private areValuesEqual(left: unknown, right: unknown): boolean {
    return this.toComparableString(left) === this.toComparableString(right);
  }

  private toComparableString(value: unknown): string {
    return JSON.stringify(this.sortForCompare(value));
  }

  private sortForCompare(value: unknown): unknown {
    if (Array.isArray(value)) {
      return value.map((x) => this.sortForCompare(x));
    }
    if (value && typeof value === 'object') {
      const objectValue = value as Record<string, unknown>;
      return Object.keys(objectValue)
        .sort((a, b) => a.localeCompare(b))
        .reduce<Record<string, unknown>>((acc, key) => {
          acc[key] = this.sortForCompare(objectValue[key]);
          return acc;
        }, {});
    }
    return value;
  }

  private formatFilterValue(filter: AgGridFilter, field?: string): string {
    if ('operator' in filter) {
      return `${this.formatSingleFilter(filter.condition1, field)} ${filter.operator} ${this.formatSingleFilter(filter.condition2, field)}`;
    }
    return this.formatSingleFilter(filter, field);
  }

  private formatSingleFilter(
    filter: AgGridTextFilter | AgGridNumberFilter | AgGridDateFilter | AgGridSetFilter,
    field?: string,
  ): string {
    if (filter.filterType === 'set') {
      const values = (filter as AgGridSetFilter).values
        .flatMap((x) => this.toDisplaySetValues(x, field))
        .filter((x) => x.length > 0);
      return values.length ? values.join('; ') : '(none)';
    }
    if (filter.filterType === 'number') {
      const f = filter as AgGridNumberFilter;
      const opMap: Record<string, string> = {
        equals: '=',
        notEqual: '!=',
        greaterThan: '>',
        greaterThanOrEqual: '>=',
        lessThan: '<',
        lessThanOrEqual: '<=',
        inRange: 'between',
        blank: 'is blank',
        notBlank: 'is not blank',
      };
      const op = opMap[f.type] ?? f.type;
      if (f.type === 'blank' || f.type === 'notBlank') return op;
      if (f.type === 'inRange')
        return `${f.filter.toLocaleString()} - ${f.filterTo?.toLocaleString()}`;
      return `${op} ${f.filter.toLocaleString()}`;
    }
    if (filter.filterType === 'date') {
      const f = filter as AgGridDateFilter;
      const opMap: Record<string, string> = {
        equals: 'on',
        greaterThan: 'after',
        lessThan: 'before',
        inRange: 'between',
        blank: 'is blank',
        notBlank: 'is not blank',
      };
      const op = opMap[f.type] ?? f.type;
      const fmt = (d: string) => (d ? new Date(d).toLocaleDateString() : '');
      if (f.type === 'blank' || f.type === 'notBlank') return op;
      if (f.type === 'inRange') return `${fmt(f.dateFrom)} - ${fmt(f.dateTo ?? '')}`;
      return `${op} ${fmt(f.dateFrom)}`;
    }
    const f = filter as AgGridTextFilter;
    const opMap: Record<string, string> = {
      contains: 'contains',
      notContains: 'does not contain',
      equals: 'equals',
      notEqual: 'not equal to',
      startsWith: 'starts with',
      endsWith: 'ends with',
      blank: 'is blank',
      notBlank: 'is not blank',
    };
    const op = opMap[f.type] ?? f.type;
    if (f.type === 'blank' || f.type === 'notBlank') return op;
    return `${op} "${this.toDisplayTextValue(f.filter, field)}"`;
  }

  private toDisplaySetValues(value: unknown, field?: string): string[] {
    const displayValue = this.trimDisplayDelimiter(value);
    if (!displayValue.length) {
      return [];
    }
    if (field !== 'contact') {
      return [displayValue];
    }
    const values = displayValue
      .split(';')
      .map((x) => this.trimDisplayDelimiter(x))
      .filter((x) => x.length > 0)
      .flatMap((x) => this.splitContactNames(x));
    return values.length ? values : [displayValue];
  }

  private toDisplayTextValue(value: string, field?: string): string {
    const displayValue = this.trimDisplayDelimiter(value);
    if (!displayValue.length || field !== 'contact') {
      return displayValue;
    }
    return this.splitContactNames(displayValue).join('; ');
  }

  private splitContactNames(value: string): string[] {
    const tokens = value
      .split(',')
      .map((x) => x.trim())
      .filter((x) => x.length > 0);
    if (tokens.length < 4 || tokens.length % 2 !== 0) {
      return [value];
    }
    const names: string[] = [];
    for (let index = 0; index < tokens.length; index += 2) {
      names.push(`${tokens[index]}, ${tokens[index + 1]}`);
    }
    return names;
  }

  private trimDisplayDelimiter(value: unknown): string {
    return String(value ?? '')
      .replace(/^[,;\s]+/, '')
      .replace(/[,;\s]+$/, '')
      .trim();
  }
}
