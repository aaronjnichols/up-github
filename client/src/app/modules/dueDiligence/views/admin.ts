import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { DueDiligenceNavBar } from 'app/modules/dueDiligence/components/due-diligence-nav-bar';
import { DueDiligenceServiceForm } from 'app/modules/dueDiligence/components/due-diligence-service-form';
import { DueDiligenceServicesService } from '../services/due-diligence-services.service';
import { DueDiligenceServiceViewModel } from '../viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-admin',
  imports: [Button, Card, DueDiligenceNavBar, DueDiligenceServiceForm, Modal, PageComponent],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-due-diligence-nav-bar
          [isLoading]="isLoading()"
          (refresh)="reload()"
          [showRefresh]="false" />
      </ng-template>

      <div class="flex h-full flex-col gap-6 overflow-y-auto p-6">
        <app-modal
          [(visible)]="isFormOpen"
          [title]="editingService() ? 'Edit Service' : 'Create Service'"
          width="Large">
          <app-due-diligence-service-form
            [service]="editingService()"
            (formCancel)="closeForm()"
            (created)="onServiceCreated($event)"
            (updated)="onServiceUpdated($event)" />
        </app-modal>

        <div class="flex items-center justify-between">
          <div class="text-lg font-semibold">Services</div>
          <div class="text-sm opacity-70">{{ services().length }} total</div>
        </div>

        @if (isLoading()) {
          <div class="opacity-70">Loading...</div>
        } @else {
          <div class="grid grid-cols-1 gap-4 lg:grid-cols-2">
            @for (service of services(); track service.id) {
              <app-card>
                <div class="flex flex-col gap-2">
                  <div class="flex items-center justify-between gap-3">
                    <div class="min-w-0">
                      <div class="truncate text-base font-semibold">{{ service.name }}</div>
                      <div class="text-sm opacity-70">{{ service.code }}</div>
                    </div>
                    <div class="flex items-center gap-4">
                      <div class="text-sm" [class.opacity-60]="!service.isActive">
                        {{ service.isActive ? 'active' : 'inactive' }}
                      </div>
                      <app-button
                        text=""
                        title="Edit Service"
                        icon="edit"
                        color="Ghost"
                        size="Small"
                        (click)="editService(service)" />
                    </div>
                  </div>
                  <div class="text-sm opacity-80">{{ service.description }}</div>
                  @if (getOptionCount(service) > 0) {
                    <div class="pt-2 text-sm opacity-70">{{ getOptionCount(service) }} options</div>
                  }
                </div>
              </app-card>
            }
          </div>
        }

        @if (!isLoading() && !services().length) {
          <div class="opacity-70">No services found.</div>
        }
      </div>

      @if (!isFormOpen()) {
        <app-button
          text="Add Service"
          icon="add"
          color="Primary"
          [fab]="true"
          (click)="addService()" />
      }
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAdmin implements OnInit {
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);

  protected readonly isLoading = signal(false);
  protected readonly isFormOpen = signal(false);
  protected readonly editingService = signal<DueDiligenceServiceViewModel | null>(null);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);

  ngOnInit() {
    this.reload();
  }

  protected reload() {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.dueDiligenceServicesService.getAllServices().subscribe({
      next: (services) => {
        this.services.set([...services].sort((a, b) => a.name.localeCompare(b.name)));
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load services.');
        this.isLoading.set(false);
      },
    });
  }

  protected addService() {
    this.editingService.set(null);
    this.isFormOpen.set(true);
  }

  protected editService(service: DueDiligenceServiceViewModel) {
    this.editingService.set(service);
    this.isFormOpen.set(true);
  }

  protected closeForm() {
    this.isFormOpen.set(false);
    this.editingService.set(null);
  }

  protected onServiceCreated(created: DueDiligenceServiceViewModel) {
    this.services.update((current) => {
      const next = [created, ...current];
      next.sort((a, b) => a.name.localeCompare(b.name));
      return next;
    });

    this.closeForm();
  }

  protected onServiceUpdated(updated: DueDiligenceServiceViewModel) {
    this.services.update((current) => {
      const index = current.findIndex((s) => s.id === updated.id);
      if (index === -1) return current;

      const next = [...current];
      next[index] = updated;
      next.sort((a, b) => a.name.localeCompare(b.name));
      return next;
    });

    this.closeForm();
  }

  protected getOptionCount(service: DueDiligenceServiceViewModel): number {
    return service.outputs.reduce((acc, out) => acc + out.options.length, 0);
  }
}
