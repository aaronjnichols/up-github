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
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { RefreshButton } from '../../components/refresh-button/refresh-button';
import { TemplateEditor } from '../../components/template-editor/template-editor';
import { TaskTrackerStore } from '../../services/store';
import { ProjectTemplate } from '../../viewmodels/task';

@Component({
  selector: 'app-templates-view',
  imports: [CommonModule, Icon, Modal, FormsModule, TemplateEditor, RefreshButton],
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
                      <button
                        class="btn gap-2 border border-base-300 font-bold btn-ghost btn-sm hover:bg-base-200"
                        (click)="onEditTemplate(template)">
                        <app-icon iconCode="edit" class="text-xs" />
                        Edit
                      </button>
                    }
                    <button
                      class="btn gap-2 btn-sm btn-primary"
                      (click)="onApplyTemplate(template)">
                      <app-icon iconCode="rocket_launch" class="text-xs" />
                      Use Template
                    </button>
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
            <div class="form-control">
              <label class="label" for="apply-name">
                <span class="label-text font-bold">New Project Name</span>
              </label>
              <input
                id="apply-name"
                type="text"
                [(ngModel)]="applyName"
                class="input-bordered input w-full"
                placeholder="Enter project name..." />
            </div>
            <div class="form-control">
              <label class="label" for="apply-description">
                <span class="label-text font-bold">Description (Optional)</span>
              </label>
              <textarea
                id="apply-description"
                [(ngModel)]="applyDescription"
                class="textarea-bordered textarea h-24"
                placeholder="What is this project about?"></textarea>
            </div>
            <div class="modal-action">
              <button class="btn btn-ghost" (click)="showApplyModal.set(false)">Cancel</button>
              <button class="btn btn-primary" [disabled]="!applyName" (click)="confirmApply()">
                Create Project
              </button>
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
