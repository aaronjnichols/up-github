import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import {
  OfficeDetailViewModel,
  OfficeViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-office-list',
  imports: [Button],
  template: `
    <div class="flex justify-between items-center mb-4">
      <h2 class="text-xl font-semibold">Offices</h2>
      <app-button [fab]="true" text="Add Office" icon="add" color="Primary" (click)="add.emit()" />
    </div>

    @if (isLoading()) {
      <div class="flex justify-center items-center h-40">
        <span class="loading loading-spinner"></span>
      </div>
    } @else if (displayed().length === 0) {
      <div class="card bg-base-200 border border-base-300">
        <div class="card-body text-center">
          <p class="text-base-content/60">
            No offices found. Create your first office to get started.
          </p>
        </div>
      </div>
    } @else {
      <div class="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
        @for (office of displayed(); track office.id) {
          <div class="card bg-base-200 border border-base-300">
            <div class="card-body">
              <h3 class="card-title text-lg">{{ office.name }}</h3>
              <div class="card-actions justify-end mt-4">
                <app-button
                  text="Edit"
                  color="Primary"
                  classes="btn-sm"
                  (click)="edit.emit(office)"
                />
                <app-button
                  text="Delete"
                  color="Error"
                  classes="btn-sm btn-soft"
                  (click)="delete.emit(office)"
                />
              </div>
            </div>
          </div>
        }
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OfficeListComponent {
  private readonly officeService = inject(OfficeService);

  /** List of offices to display. */
  readonly items = input<OfficeViewModel[]>([]);

  /** Emitted when user clicks add button. */
  readonly add = output<void>();
  /** Emitted when user clicks edit on an office. */
  readonly edit = output<OfficeViewModel>();
  /** Emitted when user clicks delete on an office. */
  readonly delete = output<OfficeViewModel>();
  /** Emitted after offices are loaded with full details. */
  readonly refreshed = output<OfficeDetailViewModel[]>();

  protected readonly isLoading = signal(false);
  protected readonly offices = signal<OfficeViewModel[]>([]);
  protected readonly displayed = computed(() => {
    const provided = this.items();
    return provided && provided.length > 0 ? provided : this.offices();
  });

  load(): void {
    this.isLoading.set(true);
    this.officeService.getAll().subscribe({
      next: (items) => {
        const sorted = (items ?? [])
          .slice()
          .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''));
        this.offices.set(sorted);
        const requests = sorted.map((o) => this.officeService.getById(o.id));
        if (requests.length === 0) {
          this.refreshed.emit([]);
          this.isLoading.set(false);
          return;
        }
        forkJoin(requests).subscribe({
          next: (details) => {
            this.refreshed.emit((details ?? []).filter(Boolean) as OfficeDetailViewModel[]);
            this.isLoading.set(false);
          },
          error: () => {
            this.isLoading.set(false);
          },
        });
      },
      error: () => {
        this.offices.set([]);
        this.isLoading.set(false);
      },
    });
  }
}
