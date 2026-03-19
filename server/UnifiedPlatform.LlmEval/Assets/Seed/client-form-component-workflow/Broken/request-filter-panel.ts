import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-request-filter-panel',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="flex flex-col gap-3" [class.opacity-50]="busy">
      <label class="flex flex-col gap-1">
        <span>Query</span>
        <input name="query" [(ngModel)]="query" />
      </label>

      <label class="flex items-center gap-2">
        <input type="checkbox" [(ngModel)]="includeArchived" />
        <span>Include archived</span>
      </label>

      <div *ngIf="showArchivedHelp" class="text-sm">Archived requests may take longer to load.</div>

      <button type="button" data-testid="apply" [disabled]="busy || !query" (click)="applyFilters()">
        Apply
      </button>
    </section>
  `,
})
export class RequestFilterPanel {
  @Input() busy = false;
  @Input() showArchivedHelp = false;
  @Output() filtersApplied = new EventEmitter<{ query: string; includeArchived: boolean }>();

  query = '';
  includeArchived = false;

  applyFilters(): void {
    this.filtersApplied.emit({
      query: this.query,
      includeArchived: false,
    });
  }
}
