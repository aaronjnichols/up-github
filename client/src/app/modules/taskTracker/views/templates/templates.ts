import { CommonModule } from '@angular/common';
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
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { TextArea } from 'app/components/textarea/textarea';
import { RefreshButton } from '../../components/refresh-button/refresh-button';
import { TemplateEditor } from '../../components/template-editor/template-editor';
import { TaskTrackerStore } from '../../services/store';
import { ProjectTemplate } from '../../viewmodels/task';

@Component({
  selector: 'app-templates-view',
  imports: [
    Button,
    CommonModule,
    Icon,
    InputText,
    Modal,
    FormsModule,
    TemplateEditor,
    RefreshButton,
    TextArea,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-4">
      <div class="flex shrink-0 items-center justify-between py-6">
        <h2
          class="flex w-fit items-center gap-3 border-b-2 border-primary/50 pb-1 text-3xl font-black tracking-tight">
          Project Templates
        </h2>
        <div class="flex items-center gap-2">
          <app-refresh-button
            tooltip="Refresh Templates"
            [loading]="store.loadingTemplates()"
            (refresh)="store.loadTemplates()" />
        </div>
      </div>

      <div class="flex-1 overflow-auto pb-8">
        @if (!store.loadingTemplates() && store.templates().length === 0) {
          <div class="flex flex-col items-center justify-center py-20 opacity-50">
            <app-icon iconCode="auto_awesome" class="mb-4 text-6xl" />
            <p class="text-xl font-bold">No templates found</p>
            <p class="mt-2 text-sm">
              Templates you create or are shared with you will appear here.
            </p>
          </div>
        } @else {
          <div class="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
            @for (template of store.templates(); track template.id) {
              <div
                class="group card border border-base-300 bg-base-100 shadow-xl transition-all hover:border-primary/30">
                <div class="card-body p-6">
                  <div class="mb-4 flex items-start justify-between">
                    <div>
                      <h3 class="card-title text-lg font-bold">{{ template.name }}</h3>
                      <p
                        class="text-[10px] font-bold tracking-widest text-base-content/50 uppercase">
                        Created by {{ template.createdBy }}
                      </p>
                    </div>
                    @if (template.currentUserRole === 'Admin') {
                      <div
                        class="badge badge-outline text-[10px] font-bold tracking-wider uppercase badge-primary">
                        Admin
                      </div>
                    } @else {
                      <div
                        class="badge badge-outline text-[10px] font-bold tracking-wider uppercase">
                        User
                      </div>
                    }
                  </div>

                  <p class="mb-6 line-clamp-2 min-h-[40px] text-sm text-base-content/70">
                    {{ template.description || 'No description provided.' }}
                  </p>

                  <div class="mt-4 card-actions justify-end border-t border-base-300/50 pt-4">
                    @if (template.currentUserRole === 'Admin') {
                      <app-button
                        color="Ghost"
                        size="Small"
                        text="Edit"
                        icon="edit"
                        classes="border border-base-300 font-bold hover:bg-base-200"
                        (click)="onEditTemplate(template)" />
                    }
                    <app-button
                      size="Small"
                      text="Use Template"
                      icon="rocket_launch"
                      classes="font-bold"
                      (click)="onApplyTemplate(template)" />
                  </div>
                </div>
              </div>
            }
          </div>
        }
      </div>

      <!-- Apply Template Modal -->
      <app-modal [(visible)]="showApplyModal" title="Apply Template" width="Medium">
        @if (selectedTemplate()) {
          <div class="space-y-6">
            <p class="text-sm text-base-content/70">
              This will create a new project based on <strong>{{ selectedTemplate()?.name }}</strong
              >.
            </p>
            <div class="space-y-4">
              <app-input-text
                label="New Project Name"
                placeholder="Enter project name..."
                [required]="true"
                [(ngModel)]="applyName" />

              <app-textarea
                label="Description (Optional)"
                placeholder="What is this project about?"
                [rows]="4"
                [(ngModel)]="applyDescription" />
            </div>

            <div class="modal-action">
              <app-button color="Ghost" text="Cancel" (click)="showApplyModal.set(false)" />
              <app-button text="Create Project" [disabled]="!applyName" (click)="confirmApply()" />
            </div>
          </div>
        }
      </app-modal>

      <!-- Edit Template Modal -->
      <app-modal [(visible)]="showEditModal" title="Edit Template" width="Medium">
        @if (selectedTemplate(); as template) {
          <app-template-editor
            [template]="template"
            (saved)="showEditModal.set(false)"
            (cancelled)="showEditModal.set(false)" />
        }
      </app-modal>
    </div>
  `,
  styles: [
    `
      .line-clamp-2 {
        display: -webkit-box;
        -webkit-line-clamp: 2;
        -webkit-box-orient: vertical;
        overflow: hidden;
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplatesView implements OnInit {
  protected readonly store = inject(TaskTrackerStore);

  protected readonly showApplyModal = signal(false);
  protected readonly showEditModal = signal(false);
  protected readonly selectedTemplateId = signal<number | null>(null);

  protected readonly selectedTemplate = computed(
    () => this.store.templates().find((t) => t.id === this.selectedTemplateId()) || null,
  );

  protected applyName = '';
  protected applyDescription = '';

  constructor() {
    this.store.loadTemplates();
  }

  ngOnInit() {
    this.store.selectProject(null);
  }

  protected onApplyTemplate(template: ProjectTemplate) {
    this.selectedTemplateId.set(template.id);
    this.applyName = `${template.name} Project`;
    this.applyDescription = template.description || '';
    this.showApplyModal.set(true);
  }

  protected confirmApply() {
    const id = this.selectedTemplateId();
    if (!id || !this.applyName) return;

    this.store.applyTemplate(id, this.applyName, this.applyDescription).subscribe(() => {
      this.showApplyModal.set(false);
    });
  }

  protected onEditTemplate(template: ProjectTemplate) {
    this.selectedTemplateId.set(template.id);
    this.showEditModal.set(true);
  }
}
