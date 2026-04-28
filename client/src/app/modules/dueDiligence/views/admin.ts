import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { TextArea } from 'app/components/textarea/textarea';
import { DueDiligenceNavBar } from 'app/modules/dueDiligence/components/due-diligence-nav-bar';
import {
  DueDiligencePromptEditor,
  DueDiligencePromptEditorCard,
} from 'app/modules/dueDiligence/components/due-diligence-prompt-editor-card';
import { DueDiligenceServiceForm } from 'app/modules/dueDiligence/components/due-diligence-service-form';
import { DueDiligenceReportPromptProfilesService } from '../services/due-diligence-report-prompt-profiles.service';
import { DueDiligenceServicesService } from '../services/due-diligence-services.service';
import {
  DueDiligenceReportPromptProfileSubmission,
  DueDiligenceReportPromptProfileViewModel,
} from '../viewmodels/due-diligence-report-prompt-profile';
import { DueDiligenceServiceViewModel } from '../viewmodels/due-diligence-service';

type AdminTab = 'services' | 'templates';

type ProfileDraft = {
  id: number | null;
  code: string;
  name: string;
  description: string;
  isActive: boolean;
};

@Component({
  selector: 'app-due-diligence-admin',
  imports: [
    Button,
    Card,
    DueDiligenceNavBar,
    DueDiligencePromptEditorCard,
    DueDiligenceServiceForm,
    FormsModule,
    InputText,
    Modal,
    PageComponent,
    TextArea,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-due-diligence-nav-bar
          [isLoading]="isLoading() || isLoadingProfiles()"
          (refresh)="reloadActiveTab()"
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

        <app-modal
          [(visible)]="isProfileFormOpen"
          [title]="profileDraft().id ? 'Edit Report Template' : 'Create Report Template'"
          width="Large">
          <div class="flex flex-col gap-4">
            <app-input-text
              label="Code"
              placeholder="LAND_DEVELOPMENT_AZ"
              [ngModel]="profileDraft().code"
              [disabled]="isSavingProfile()"
              (ngModelChange)="updateProfileCode($event)" />
            <app-input-text
              label="Name"
              placeholder="Land Development - Arizona"
              [ngModel]="profileDraft().name"
              [disabled]="isSavingProfile()"
              (ngModelChange)="updateProfileName($event)" />
            <app-textarea
              label="Description"
              [rows]="4"
              [ngModel]="profileDraft().description"
              [disabled]="isSavingProfile()"
              (ngModelChange)="updateProfileDescription($event)" />
            <label class="flex items-center gap-3 text-sm">
              <input
                type="checkbox"
                class="toggle"
                [ngModel]="profileDraft().isActive"
                [disabled]="isSavingProfile()"
                (ngModelChange)="updateProfileActive($event)" />
              <span>Active</span>
            </label>
            <div class="flex justify-end gap-2">
              <app-button
                text="Cancel"
                color="Ghost"
                [disabled]="isSavingProfile()"
                (click)="closeProfileForm()" />
              <app-button
                text="Save Template"
                icon="save"
                color="Primary"
                [loading]="isSavingProfile()"
                [disabled]="!canSaveProfile()"
                (click)="saveProfile()" />
            </div>
          </div>
        </app-modal>

        <div class="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
          <div>
            <div class="text-lg font-semibold">Due Diligence Admin</div>
            <div class="text-sm opacity-70">
              Manage source services and report prompt templates.
            </div>
          </div>
          <div role="tablist" class="tabs-box tabs bg-base-200 p-1 tabs-sm">
            <button
              type="button"
              role="tab"
              class="tab text-xs font-bold uppercase transition-all"
              [class.tab-active]="activeTab() === 'services'"
              (click)="setActiveTab('services')">
              Services
            </button>
            <button
              type="button"
              role="tab"
              class="tab text-xs font-bold uppercase transition-all"
              [class.tab-active]="activeTab() === 'templates'"
              (click)="setActiveTab('templates')">
              Report Templates
            </button>
          </div>
        </div>

        @if (errorMessage()) {
          <div class="alert alert-error">
            <span>{{ errorMessage() }}</span>
          </div>
        }

        @if (activeTab() === 'services') {
          <div class="flex items-center justify-between">
            <div>
              <div class="text-lg font-semibold">Services</div>
              <div class="text-sm opacity-70">{{ services().length }} total</div>
            </div>
            <app-button
              text="Refresh"
              icon="refresh"
              color="Ghost"
              size="Small"
              [loading]="isLoading()"
              [disabled]="isLoading()"
              (click)="reload()" />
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
                      <div class="pt-2 text-sm opacity-70">
                        {{ getOptionCount(service) }} options
                      </div>
                    }
                  </div>
                </app-card>
              }
            </div>
          }

          @if (!isLoading() && !services().length) {
            <div class="opacity-70">No services found.</div>
          }
        }

        @if (activeTab() === 'templates') {
          <div class="flex flex-col gap-4">
            <div class="flex items-center justify-between">
              <div>
                <div class="text-lg font-semibold">Report Templates</div>
                <div class="text-sm opacity-70">
                  Version the prompts used by Due Diligence report generation.
                </div>
              </div>
              <div class="flex gap-2">
                <app-button
                  text="Refresh"
                  icon="refresh"
                  color="Ghost"
                  size="Small"
                  [loading]="isLoadingProfiles()"
                  [disabled]="isLoadingProfiles()"
                  (click)="loadProfiles()" />
                <app-button
                  text="Add Template"
                  icon="add"
                  color="Primary"
                  size="Small"
                  (click)="addProfile()" />
              </div>
            </div>

            @if (isLoadingProfiles()) {
              <div class="opacity-70">Loading templates...</div>
            } @else if (profiles().length === 0) {
              <app-card classes="bg-base-100" [hoverable]="false">
                <div class="text-sm opacity-70">No report templates found.</div>
              </app-card>
            } @else {
              <div class="grid grid-cols-1 gap-4 xl:grid-cols-12">
                <div class="flex flex-col gap-3 xl:col-span-4">
                  @for (profile of profiles(); track profile.id) {
                    <button
                      type="button"
                      class="rounded-box border p-4 text-left transition hover:border-primary/50 hover:bg-base-200"
                      [class.border-primary]="selectedProfileId() === profile.id"
                      [class.border-base-300]="selectedProfileId() !== profile.id"
                      [class.bg-base-200]="selectedProfileId() === profile.id"
                      (click)="selectProfile(profile.id)">
                      <div class="flex items-start justify-between gap-3">
                        <div class="min-w-0">
                          <div class="truncate font-semibold">{{ profile.name }}</div>
                          <div class="text-xs opacity-60">{{ profile.code }}</div>
                        </div>
                        <span
                          class="badge badge-sm"
                          [class.badge-success]="profile.isActive && profile.hasRequiredPrompts"
                          [class.badge-warning]="profile.isActive && !profile.hasRequiredPrompts"
                          [class.badge-ghost]="!profile.isActive">
                          {{
                            !profile.isActive
                              ? 'inactive'
                              : profile.hasRequiredPrompts
                                ? 'ready'
                                : 'incomplete'
                          }}
                        </span>
                      </div>
                      <div class="mt-2 line-clamp-2 text-sm opacity-75">
                        {{ profile.description || 'No description provided.' }}
                      </div>
                    </button>
                  }
                </div>

                <div class="flex flex-col gap-4 xl:col-span-8">
                  @if (selectedProfile(); as profile) {
                    <app-card classes="bg-base-100 shadow-sm" [hoverable]="false">
                      <div
                        class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
                        <div>
                          <div class="text-lg font-semibold">{{ profile.name }}</div>
                          <div class="text-xs opacity-60">{{ profile.code }}</div>
                          <div class="mt-2 text-sm opacity-75">{{ profile.description }}</div>
                        </div>
                        <app-button
                          text="Edit Template"
                          icon="edit"
                          color="Ghost"
                          size="Small"
                          (click)="editProfile(profile)" />
                      </div>
                    </app-card>

                    <div class="grid grid-cols-1 gap-4">
                      @for (prompt of promptEditors(); track prompt.promptType) {
                        <app-due-diligence-prompt-editor-card
                          [prompt]="prompt"
                          [isSaving]="isSavingPrompt(prompt.promptType)"
                          [canSave]="canSavePrompt(prompt)"
                          (draftChanged)="updatePromptDraft($event.promptType, $event.draftPrompt)"
                          (saveRequested)="savePrompt($event)" />
                      }
                    </div>
                  }
                </div>
              </div>
            }
          </div>
        }
      </div>

      @if (activeTab() === 'services' && !isFormOpen()) {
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
  private readonly dueDiligenceReportPromptProfilesService = inject(
    DueDiligenceReportPromptProfilesService,
  );

  protected readonly activeTab = signal<AdminTab>('services');
  protected readonly isLoading = signal(false);
  protected readonly isLoadingProfiles = signal(false);
  protected readonly isFormOpen = signal(false);
  protected readonly isProfileFormOpen = signal(false);
  protected readonly isSavingProfile = signal(false);
  protected readonly editingService = signal<DueDiligenceServiceViewModel | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly selectedProfileId = signal<number | null>(null);
  protected readonly savingPromptTypes = signal<Set<string>>(new Set<string>());

  protected readonly services = signal<DueDiligenceServiceViewModel[]>([]);
  protected readonly profiles = signal<DueDiligenceReportPromptProfileViewModel[]>([]);
  protected readonly promptEditors = signal<DueDiligencePromptEditor[]>([]);
  protected readonly profileDraft = signal<ProfileDraft>({
    id: null,
    code: '',
    name: '',
    description: '',
    isActive: true,
  });

  protected readonly selectedProfile = computed(() => {
    const selectedProfileId = this.selectedProfileId();
    return this.profiles().find((profile) => profile.id === selectedProfileId) ?? null;
  });

  ngOnInit() {
    this.reload();
  }

  protected setActiveTab(tab: AdminTab) {
    this.activeTab.set(tab);
    if (tab === 'services' && this.services().length === 0) {
      this.reload();
    }
    if (tab === 'templates' && this.profiles().length === 0) {
      this.loadProfiles();
    }
  }

  protected reloadActiveTab() {
    if (this.activeTab() === 'services') {
      this.reload();
      return;
    }
    this.loadProfiles();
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

  protected loadProfiles() {
    this.isLoadingProfiles.set(true);
    this.errorMessage.set(null);

    this.dueDiligenceReportPromptProfilesService.getAllProfiles().subscribe({
      next: (profiles) => {
        const next = [...profiles].sort((a, b) => a.name.localeCompare(b.name));
        this.profiles.set(next);
        const selectedProfileId = this.selectedProfileId();
        const selectedExists = next.some((profile) => profile.id === selectedProfileId);
        const nextSelectedId = selectedExists ? selectedProfileId : (next[0]?.id ?? null);
        this.selectedProfileId.set(nextSelectedId);
        this.setPromptEditors(next.find((profile) => profile.id === nextSelectedId) ?? null);
        this.isLoadingProfiles.set(false);
      },
      error: () => {
        this.errorMessage.set('Failed to load report templates.');
        this.isLoadingProfiles.set(false);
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

  protected selectProfile(profileId: number) {
    this.selectedProfileId.set(profileId);
    this.setPromptEditors(this.profiles().find((profile) => profile.id === profileId) ?? null);
  }

  protected addProfile() {
    this.profileDraft.set({
      id: null,
      code: '',
      name: '',
      description: '',
      isActive: true,
    });
    this.isProfileFormOpen.set(true);
  }

  protected editProfile(profile: DueDiligenceReportPromptProfileViewModel) {
    this.profileDraft.set({
      id: profile.id,
      code: profile.code,
      name: profile.name,
      description: profile.description,
      isActive: profile.isActive,
    });
    this.isProfileFormOpen.set(true);
  }

  protected closeProfileForm() {
    this.isProfileFormOpen.set(false);
    this.isSavingProfile.set(false);
  }

  protected updateProfileCode(code: string) {
    this.profileDraft.update((current) => ({ ...current, code }));
  }

  protected updateProfileName(name: string) {
    this.profileDraft.update((current) => ({ ...current, name }));
  }

  protected updateProfileDescription(description: string) {
    this.profileDraft.update((current) => ({ ...current, description }));
  }

  protected updateProfileActive(isActive: boolean) {
    this.profileDraft.update((current) => ({ ...current, isActive }));
  }

  protected canSaveProfile() {
    const draft = this.profileDraft();
    return !this.isSavingProfile() && draft.code.trim().length > 0 && draft.name.trim().length > 0;
  }

  protected saveProfile() {
    if (!this.canSaveProfile()) {
      return;
    }

    const draft = this.profileDraft();
    const submission: DueDiligenceReportPromptProfileSubmission = {
      code: draft.code,
      name: draft.name,
      description: draft.description,
      isActive: draft.isActive,
    };

    this.isSavingProfile.set(true);
    this.errorMessage.set(null);

    const request =
      draft.id === null
        ? this.dueDiligenceReportPromptProfilesService.createProfile(submission)
        : this.dueDiligenceReportPromptProfilesService.updateProfile(draft.id, submission);

    request.subscribe({
      next: (savedProfile) => {
        this.profiles.update((current) => {
          const existingIndex = current.findIndex((profile) => profile.id === savedProfile.id);
          const next =
            existingIndex === -1
              ? [savedProfile, ...current]
              : current.map((profile) => (profile.id === savedProfile.id ? savedProfile : profile));
          next.sort((a, b) => a.name.localeCompare(b.name));
          return next;
        });
        this.selectedProfileId.set(savedProfile.id);
        this.setPromptEditors(savedProfile);
        this.isSavingProfile.set(false);
        this.closeProfileForm();
      },
      error: () => {
        this.errorMessage.set('Failed to save report template.');
        this.isSavingProfile.set(false);
      },
    });
  }

  protected updatePromptDraft(promptType: string, draftPrompt: string) {
    this.promptEditors.update((current) =>
      current.map((prompt) =>
        prompt.promptType === promptType ? { ...prompt, draftPrompt } : prompt,
      ),
    );
  }

  protected savePrompt(promptType: string) {
    const profile = this.selectedProfile();
    const prompt = this.promptEditors().find((item) => item.promptType === promptType);
    if (!profile || !prompt || !this.canSavePrompt(prompt)) {
      return;
    }

    const nextPrompt = prompt.draftPrompt.trim();
    this.savingPromptTypes.update((current) => {
      const next = new Set(current);
      next.add(promptType);
      return next;
    });
    this.errorMessage.set(null);

    this.dueDiligenceReportPromptProfilesService
      .createPrompt(profile.id, {
        promptType,
        prompt: nextPrompt,
      })
      .subscribe({
        next: (savedPrompt) => {
          const savedProfileId = savedPrompt.promptProfileId;
          if (this.selectedProfileId() === savedProfileId) {
            this.promptEditors.update((current) =>
              current.map((item) =>
                item.promptType === promptType
                  ? {
                      ...savedPrompt,
                      draftPrompt: savedPrompt.prompt,
                    }
                  : item,
              ),
            );
          }
          this.profiles.update((current) =>
            current.map((item) => {
              if (item.id !== savedProfileId) {
                return item;
              }
              const prompts = item.prompts.map((existingPrompt) =>
                existingPrompt.promptType === promptType ? savedPrompt : existingPrompt,
              );
              return {
                ...item,
                hasRequiredPrompts: this.hasRequiredPrompts(prompts),
                prompts,
              };
            }),
          );
          this.savingPromptTypes.update((current) => {
            const next = new Set(current);
            next.delete(promptType);
            return next;
          });
        },
        error: () => {
          this.errorMessage.set('Failed to save report prompt.');
          this.savingPromptTypes.update((current) => {
            const next = new Set(current);
            next.delete(promptType);
            return next;
          });
        },
      });
  }

  protected canSavePrompt(prompt: DueDiligencePromptEditor) {
    if (this.isSavingPrompt(prompt.promptType)) {
      return false;
    }

    const draftPrompt = prompt.draftPrompt.trim();
    if (draftPrompt.length === 0) {
      return false;
    }

    return draftPrompt !== prompt.prompt.trim();
  }

  protected isSavingPrompt(promptType: string) {
    return this.savingPromptTypes().has(promptType);
  }

  private setPromptEditors(profile: DueDiligenceReportPromptProfileViewModel | null) {
    this.promptEditors.set(
      profile?.prompts.map((prompt) => ({
        ...prompt,
        draftPrompt: prompt.prompt,
      })) ?? [],
    );
  }

  private hasRequiredPrompts(prompts: DueDiligenceReportPromptProfileViewModel['prompts']) {
    const promptTypes = new Set(
      prompts
        .filter((prompt) => prompt.prompt.trim().length > 0)
        .map((prompt) => prompt.promptType.toUpperCase()),
    );
    return promptTypes.has('SYSTEM') && promptTypes.has('REPORT_GUIDE');
  }
}
