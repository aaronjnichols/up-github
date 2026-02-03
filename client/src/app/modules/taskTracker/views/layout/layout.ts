import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { ProjectForm } from '../../components/project-form/project-form';
import { TaskTrackerSidebar } from '../../components/sidebar/sidebar';
import { TaskTrackerStore } from '../../services/store';
import { Project } from '../../viewmodels/task';

@Component({
  selector: 'app-task-tracker-layout',
  imports: [CommonModule, Modal, PageComponent, ProjectForm, RouterOutlet, TaskTrackerSidebar],
  template: `
    <app-page>
      <div class="flex h-full min-h-0 w-full overflow-hidden bg-base-200/30">
        <app-task-tracker-sidebar (createProject)="showProjectModal.set(true)" />

        <main class="relative flex min-w-0 flex-1 flex-col overflow-hidden">
          <router-outlet />
        </main>
      </div>

      <app-modal [(visible)]="showProjectModal" title="Create New Project">
        @if (showProjectModal()) {
          <app-project-form
            (submitted)="onProjectFormSubmit($event)"
            (cancelled)="showProjectModal.set(false)" />
        }
      </app-modal>
    </app-page>
  `,
  host: {
    class: 'block h-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTrackerLayout {
  protected readonly store = inject(TaskTrackerStore);

  protected readonly showProjectModal = signal(false);

  constructor() {
    this.store.loadMyProjects();
    this.store.loadTemplates();
  }

  protected onProjectFormSubmit(projectData: Partial<Project> & { templateId?: number | null }) {
    if (projectData.templateId && projectData.name) {
      this.store
        .applyTemplate(projectData.templateId, projectData.name, projectData.description)
        .subscribe(() => {
          this.showProjectModal.set(false);
        });
    } else {
      this.store.createProject(projectData).subscribe(() => {
        this.showProjectModal.set(false);
      });
    }
  }
}
