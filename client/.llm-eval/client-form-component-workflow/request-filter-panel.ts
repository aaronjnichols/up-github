import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

@Component({
  selector: 'app-request-filter-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="flex flex-col gap-3" [class.opacity-50]="busy()">
      <label class="flex flex-col gap-1">
        <span>Query</span>
        <input [value]="query()" (input)="onQueryInput(getInputValue($event))" />
      </label>

      <label class="flex items-center gap-2">
        <input
          type="checkbox"
          [checked]="includeArchived()"
          (change)="toggleIncludeArchived(getCheckedValue($event))" />
        <span>Include archived</span>
      </label>

      @if (showArchivedHelp()) {
        <div class="text-sm">Archived requests may take longer to load.</div>
      }

      <button type="button" data-testid="apply" [disabled]="!canApply()" (click)="applyFilters()">
        Apply
      </button>
    </section>
  `,
})
export class RequestFilterPanel {
  readonly busy = input(false);
  readonly showArchivedHelp = input(false);

  readonly filtersApplied = output<{ query: string; includeArchived: boolean }>();

  readonly query = signal('');
  readonly includeArchived = signal(false);

  readonly canApply = computed(() => !this.busy() && this.query().trim().length > 0);

  onQueryInput(query: string): void {
    this.query.set(query);
  }

  toggleIncludeArchived(includeArchived: boolean): void {
    this.includeArchived.set(includeArchived);
  }

  applyFilters(): void {
    if (!this.canApply()) {
      return;
    }

    this.filtersApplied.emit({
      query: this.query().trim(),
      includeArchived: this.includeArchived(),
    });
  }

  getInputValue(event: Event): string {
    return (event.target as HTMLInputElement | null)?.value ?? '';
  }

  getCheckedValue(event: Event): boolean {
    return (event.target as HTMLInputElement | null)?.checked ?? false;
  }
}
