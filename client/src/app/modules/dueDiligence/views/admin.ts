import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { InputText } from 'app/components/input-text/input-text';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { TextArea } from 'app/components/textarea/textarea';
import { DueDiligenceServicesService } from '../services/due-diligence-services.service';
import {
  DueDiligenceServiceSubmission,
  DueDiligenceServiceViewModel,
} from '../viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-admin',
  imports: [
    Button,
    Card,
    Checkbox,
    InputText,
    NavBar,
    NavBarItemInternalLink,
    PageComponent,
    ReactiveFormsModule,
    TextArea,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar pageTitle="Due Diligence">
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence']"
            >Home</app-nav-bar-item-internal-link
          >
          <app-nav-bar-item-internal-link [routerLink]="['/due-diligence/admin']"
            >Admin</app-nav-bar-item-internal-link
          >

          <app-button
            icon="refresh"
            text="Refresh"
            color="Secondary"
            size="Small"
            [loading]="isLoading()"
            (click)="reload()" />
        </app-nav-bar>
      </ng-template>

      <div class="flex h-full flex-col gap-6 overflow-y-auto p-6">
        <app-card>
          <div class="flex flex-col gap-4">
            <div class="text-lg font-semibold">Create Service</div>

            <form
              class="grid grid-cols-1 gap-4 md:grid-cols-2"
              [formGroup]="form"
              (ngSubmit)="createService()">
              <app-input-text
                label="code"
                [formControl]="form.controls.code"
                placeholder="e.g. ENV" />
              <app-input-text
                label="name"
                [formControl]="form.controls.name"
                placeholder="e.g. Environmental" />

              <div class="md:col-span-2">
                <app-textarea
                  label="description"
                  [formControl]="form.controls.description"
                  placeholder="describe the service" />
              </div>

              <div class="flex items-center justify-between gap-4 md:col-span-2">
                <app-checkbox label="active" [formControl]="form.controls.isActive" />

                <app-button
                  type="submit"
                  icon="add"
                  text="Create"
                  color="Primary"
                  size="Small"
                  [disabled]="form.invalid || isSubmitting()"
                  [loading]="isSubmitting()" />
              </div>

              @if (errorMessage()) {
                <div class="text-sm text-error md:col-span-2">{{ errorMessage() }}</div>
              }
            </form>
          </div>
        </app-card>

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
                    <div class="text-sm" [class.opacity-60]="!service.isActive">
                      {{ service.isActive ? 'active' : 'inactive' }}
                    </div>
                  </div>
                  <div class="text-sm opacity-80">{{ service.description }}</div>
                  @if (service.options.length) {
                    <div class="pt-2 text-sm opacity-70">{{ service.options.length }} options</div>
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
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAdmin implements OnInit {
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);

  protected readonly isLoading = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);

  protected readonly form = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    isActive: new FormControl(true, { nonNullable: true }),
  });

  protected readonly canSubmit = computed(() => this.form.valid && !this.isSubmitting());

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

  protected createService() {
    if (!this.canSubmit()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const submission: DueDiligenceServiceSubmission = {
      code: this.form.controls.code.value,
      name: this.form.controls.name.value,
      description: this.form.controls.description.value,
      isActive: this.form.controls.isActive.value,
    };

    this.dueDiligenceServicesService.createService(submission).subscribe({
      next: (created) => {
        this.services.update((current) => {
          const next = [created, ...current];
          next.sort((a, b) => a.name.localeCompare(b.name));
          return next;
        });
        this.form.reset({ code: '', name: '', description: '', isActive: true });
        this.isSubmitting.set(false);
      },
      error: (err) => {
        this.errorMessage.set(
          err?.status === 409
            ? 'A service with that code already exists.'
            : 'Failed to create service.',
        );
        this.isSubmitting.set(false);
      },
    });
  }
}
