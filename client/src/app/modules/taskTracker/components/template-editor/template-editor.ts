import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { finalize } from 'rxjs';
import { TaskTrackerStore } from '../../services/store';
import { CreateCustomFieldRequest, CustomFieldDefinition } from '../../viewmodels/custom-field';
import { ProjectTemplate } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';
import { CustomFieldManager } from '../custom-field-manager/custom-field-manager';
import { TaskListColumnSettingsModal } from '../task-list-column-settings-modal/task-list-column-settings-modal';

@Component({
  selector: 'app-template-editor',
  imports: [
    CommonModule,
    FormsModule,
    Icon,
    MemberPicker,
    CustomFieldManager,
    TaskListColumnSettingsModal,
  ],
  template: `
    <div class="flex flex-col">
      <!-- Navigation Tabs -->
      <div class="tabs-boxed mb-8 tabs bg-base-300/50">
        <button
          class="tab text-xs font-bold uppercase transition-all"
          [class.tab-active]="activeTab() === 'details'"
          (click)="activeTab.set('details')">
          General
        </button>
        <button
          class="tab text-xs font-bold uppercase transition-all"
          [class.tab-active]="activeTab() === 'members'"
          (click)="activeTab.set('members')">
          Members
        </button>
        <button
          class="tab text-xs font-bold uppercase transition-all"
          [class.tab-active]="activeTab() === 'columns'"
          (click)="activeTab.set('columns')">
          Columns
        </button>
        <button
          class="tab text-xs font-bold text-error uppercase transition-all"
          [class.tab-active]="activeTab() === 'danger'"
          (click)="activeTab.set('danger')">
          Danger Zone
        </button>
      </div>

      <div class="min-h-[300px]">
        @if (activeTab() === 'details') {
          <div class="animate-in fade-in slide-in-from-bottom-2 space-y-8 duration-300">
            <!-- General Information -->
            <div class="space-y-4">
              <div class="form-control w-full">
                <label class="label pb-1" for="edit-name">
                  <span class="label-text text-sm font-bold opacity-70">TEMPLATE NAME</span>
                </label>
                <input
                  id="edit-name"
                  type="text"
                  [ngModel]="editName()"
                  (ngModelChange)="editName.set($event)"
                  class="input-bordered input w-full font-medium transition-colors focus:border-primary focus:outline-none"
                  placeholder="e.g., Software Development Lifecycle" />
              </div>

              <div class="form-control w-full">
                <label class="label pb-1" for="edit-description">
                  <span class="label-text text-sm font-bold opacity-70">DESCRIPTION</span>
                </label>
                <textarea
                  id="edit-description"
                  [ngModel]="editDescription()"
                  (ngModelChange)="editDescription.set($event)"
                  class="textarea-bordered textarea h-32 w-full leading-relaxed transition-colors focus:border-primary focus:outline-none"
                  placeholder="What kind of projects is this template for?"></textarea>
              </div>
            </div>
          </div>
        } @else if (activeTab() === 'members') {
          <div class="animate-in fade-in slide-in-from-bottom-2 space-y-6 duration-300">
            <div class="mb-4 flex items-center gap-4 rounded-xl bg-primary/5 p-4">
              <div class="rounded-lg bg-primary/10 p-2">
                <app-icon iconCode="group" class="text-xl text-primary" />
              </div>
              <div>
                <h4 class="text-sm font-bold">Template Members</h4>
                <p class="text-xs opacity-60">
                  Control who can view and apply this template to new projects.
                </p>
              </div>
            </div>

            @if (loading()) {
              <div
                class="flex flex-col items-center justify-center gap-4 py-20 text-base-content/30">
                <span class="loading loading-lg loading-spinner text-primary/50"></span>
                <p class="text-sm font-medium tracking-wide">FETCHING MEMBERS...</p>
              </div>
            } @else {
              <app-member-picker
                [members]="templateMembers()"
                [showRoleSelector]="true"
                [currentUserEmail]="currentUserEmail()"
                (memberAdded)="onMemberAdded($event)"
                (memberRemoved)="onMemberRemoved($event)"
                (roleUpdated)="onRoleChanged($event.email, $event.role)" />
            }
          </div>
        } @else if (activeTab() === 'columns') {
          <div
            class="animate-in fade-in slide-in-from-bottom-2 grid grid-cols-1 gap-12 duration-300 md:grid-cols-2">
            <div class="space-y-6">
              <div class="flex items-center gap-3">
                <div class="rounded-lg bg-primary/10 p-2 text-primary">
                  <app-icon iconCode="view_column" class="text-xl" />
                </div>
                <div>
                  <h4 class="text-sm font-bold">Custom Fields</h4>
                  <p class="text-xs opacity-60">
                    Define custom data fields for tasks in this template.
                  </p>
                </div>
              </div>
              <app-custom-field-manager
                [fields]="localCustomFields()"
                [isAdmin]="true"
                (fieldCreated)="onFieldCreated($event)"
                (fieldUpdated)="onFieldUpdated($event)"
                (fieldDeleted)="onFieldDeleted($event)"
                (optionAdded)="onOptionAdded($event)"
                (optionDeleted)="onOptionDeleted($event)" />
            </div>

            <div class="space-y-6 border-l border-base-300 pl-12">
              <div class="flex items-center gap-3">
                <div class="rounded-lg bg-primary/10 p-2 text-primary">
                  <app-icon iconCode="settings" class="text-xl" />
                </div>
                <div>
                  <h4 class="text-sm font-bold">Column Settings</h4>
                  <p class="text-xs opacity-60">
                    Control visibility and order of task list columns.
                  </p>
                </div>
              </div>
              <app-task-list-column-settings-modal
                [columns]="localColumns()"
                (save)="onColumnsSaved($event)" />
            </div>
          </div>
        } @else if (activeTab() === 'danger') {
          <div class="animate-in fade-in slide-in-from-bottom-2 space-y-6 duration-300">
            <div class="mb-6 flex items-center gap-4 rounded-xl bg-error/5 p-4">
              <div class="rounded-lg bg-error/10 p-2 text-error">
                <app-icon iconCode="warning" class="text-xl" />
              </div>
              <div>
                <h4 class="text-sm font-bold text-error">Destructive Actions</h4>
                <p class="text-xs text-error/70 opacity-60">
                  These actions are permanent and cannot be undone.
                </p>
              </div>
            </div>

            <div
              class="flex items-center justify-between rounded-xl border border-error/20 bg-error/5 p-6">
              <div class="max-w-[70%]">
                <h4 class="flex items-center gap-2 font-bold text-error">Delete this template</h4>
                <p class="mt-1 text-sm leading-snug opacity-60">
                  Once you delete a template, there is no going back. All associated data will be
                  removed.
                </p>
              </div>
              <button
                class="btn font-bold shadow-sm btn-outline btn-sm btn-error"
                (click)="onDelete()">
                Delete Template
              </button>
            </div>
          </div>
        }
      </div>

      <!-- Footer Actions -->
      <div class="modal-action mt-8 border-t border-base-300 pt-6">
        <button
          class="btn px-6 font-bold opacity-60 btn-ghost hover:opacity-100"
          (click)="cancelled.emit()">
          Cancel
        </button>

        @if (activeTab() === 'details' || activeTab() === 'columns') {
          <button
            class="btn px-8 font-bold shadow-lg shadow-primary/20 btn-primary"
            [disabled]="!editName() || !hasChanges()"
            (click)="onSave()">
            Save Changes
          </button>
        } @else {
          <button
            class="btn px-8 font-bold shadow-lg shadow-primary/20 btn-primary"
            (click)="saved.emit()">
            Done
          </button>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateEditor {
  private readonly store = inject(TaskTrackerStore);
  private readonly currentUserService = inject(CurrentUserService);

  /** The template to edit */
  readonly template = input.required<ProjectTemplate>();

  /** Emitted when the template is saved or closed */
  readonly saved = output<void>();

  /** Emitted when editing is cancelled */
  readonly cancelled = output<void>();

  protected readonly activeTab = signal<'details' | 'members' | 'columns' | 'danger'>('details');
  protected readonly loading = signal(false);

  protected readonly editName = signal('');
  protected readonly editDescription = signal('');

  protected readonly localCustomFields = signal<CustomFieldDefinition[]>([]);
  protected readonly localColumns = signal<TaskListColumnViewModel[]>([]);
  protected readonly currentUserEmail = signal<string | null>(null);

  protected readonly hasChanges = computed(() => {
    const t = this.template();

    const nameChanged = this.editName() !== t.name;
    const descChanged = (this.editDescription() || '') !== (t.description || '');

    const fieldsChanged =
      JSON.stringify(this.localCustomFields()) !== JSON.stringify(t.customFields || []);
    const columnsChanged = JSON.stringify(this.localColumns()) !== JSON.stringify(t.columns || []);

    return nameChanged || descChanged || fieldsChanged || columnsChanged;
  });

  protected readonly templateMembers = computed(() => {
    const t = this.template();
    if (!t.members) return [];
    return t.members.map((m) => ({
      userId: m.user.id,
      email: m.user.email,
      displayName: m.user.displayName,
      photoUrl: m.user.photoUrl,
      role: m.role,
    }));
  });

  private initializedId = -1;

  constructor() {
    this.currentUserService.getUser().subscribe((user) => {
      this.currentUserEmail.set(user.name || null);
    });

    effect(() => {
      const t = this.template();

      // Reset state if we switched to a DIFFERENT template
      if (this.initializedId !== t.id) {
        untracked(() => {
          this.initializedId = t.id;
          this.editName.set(t.name);
          this.editDescription.set(t.description || '');
          this.localCustomFields.set(t.customFields || []);
          this.localColumns.set(t.columns || []);
          this.activeTab.set('details');
        });

        // Trigger background load to get full details (members, tasks, fields, columns)
        untracked(() => {
          this.loading.set(true);
          this.store
            .loadTemplate(t.id)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe();
        });
      } else {
        // Same template, update local state only if it's currently empty/unset
        // This ensures data loaded in the background is applied without overriding user edits
        untracked(() => {
          if (t.customFields?.length && this.localCustomFields().length === 0) {
            this.localCustomFields.set(t.customFields);
          }
          if (t.columns?.length && this.localColumns().length === 0) {
            this.localColumns.set(t.columns);
          }
        });
      }
    });
  }

  protected onSave() {
    if (!this.editName()) return;
    this.store
      .updateTemplate(this.template().id, {
        name: this.editName(),
        description: this.editDescription(),
        customFields: this.localCustomFields(),
        columns: this.localColumns(),
      })
      .subscribe(() => {
        this.saved.emit();
      });
  }

  protected onFieldCreated(request: CreateCustomFieldRequest) {
    const newId = Math.min(0, ...this.localCustomFields().map((f) => f.id)) - 1;
    const newField: CustomFieldDefinition = {
      id: newId,
      projectId: null,
      label: request.label,
      description: request.description,
      fieldType: request.fieldType,
      isRequired: request.isRequired,
      displayOrder: this.localCustomFields().length,
      options: request.options.map((o: string, i: number) => ({
        id: -i - 1,
        customFieldDefinitionId: newId,
        value: o,
        displayOrder: i,
      })),
      createdUtc: Date.now(),
      createdBy: '',
    };

    this.localCustomFields.update((fields) => [...fields, newField]);

    // Add to columns as well
    const newColumn: TaskListColumnViewModel = {
      columnKey: `custom:${newId}`,
      label: request.label,
      columnType: 'Custom',
      isVisible: true,
      sortOrder: this.localColumns().length,
    };
    this.localColumns.update((cols) => [...cols, newColumn]);
  }

  protected onFieldUpdated(update: { id: number; field: Partial<CustomFieldDefinition> }) {
    this.localCustomFields.update((fields) =>
      fields.map((f) => (f.id === update.id ? { ...f, ...update.field } : f)),
    );

    // Update column label if it exists
    this.localColumns.update((cols) =>
      cols.map((c) =>
        c.columnKey === `custom:${update.id}` ? { ...c, label: update.field.label ?? c.label } : c,
      ),
    );
  }

  protected onFieldDeleted(id: number) {
    this.localCustomFields.update((fields) => fields.filter((f) => f.id !== id));
    this.localColumns.update((cols) => cols.filter((c) => c.columnKey !== `custom:${id}`));
  }

  protected onOptionAdded(event: { fieldId: number; value: string }) {
    this.localCustomFields.update((fields) =>
      fields.map((f) => {
        if (f.id === event.fieldId) {
          const newOptionId = Math.min(0, ...f.options.map((o) => o.id)) - 1;
          return {
            ...f,
            options: [
              ...f.options,
              {
                id: newOptionId,
                customFieldDefinitionId: f.id,
                value: event.value,
                displayOrder: f.options.length,
              },
            ],
          };
        }
        return f;
      }),
    );
  }

  protected onOptionDeleted(optionId: number) {
    this.localCustomFields.update((fields) =>
      fields.map((f) => ({
        ...f,
        options: f.options.filter((o) => o.id !== optionId),
      })),
    );
  }

  protected onColumnsSaved(columns: TaskListColumnViewModel[]) {
    this.localColumns.set(columns);
  }

  protected onDelete() {
    if (confirm(`Are you sure you want to delete the template "${this.template().name}"?`)) {
      this.store.deleteTemplate(this.template().id).subscribe(() => {
        this.saved.emit();
      });
    }
  }

  protected onMemberAdded(member: {
    userId: string;
    email: string;
    displayName: string;
    photoUrl?: string;
    role: string;
  }) {
    this.store
      .addTemplateMember(this.template().id, {
        ...member,
        photoUrl: member.photoUrl ?? '',
      })
      .subscribe();
  }

  protected onMemberRemoved(email: string) {
    this.store.removeTemplateMember(this.template().id, email).subscribe();
  }

  protected onRoleChanged(email: string, role: string) {
    this.store.updateTemplateMemberRole(this.template().id, email, role).subscribe();
  }
}
