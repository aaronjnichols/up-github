import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Button } from 'app/components/button/button';
import { SignalRService } from 'app/services/signalr/signalr.service';

import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { ProjectForm } from '../../components/project-form/project-form';
import { TaskTrackerSidebar } from '../../components/sidebar/sidebar';
import { TaskTrackerStore } from '../../services/store';
import { Project } from '../../viewmodels/task';

@Component({
  selector: 'app-task-tracker-layout',
  imports: [
    Button,
    CommonModule,
    Modal,
    PageComponent,
    ProjectForm,
    RouterOutlet,
    TaskTrackerSidebar,
  ],
  template: `
    <app-page>
      <div class="flex h-full min-h-0 w-full overflow-hidden bg-base-200/30">
        <app-task-tracker-sidebar (createProject)="showProjectModal.set(true)" />

        <main class="relative flex min-w-0 flex-1 flex-col overflow-hidden">
          <router-outlet />
        </main>
      </div>

      <app-modal
        [(visible)]="showProjectModal"
        title="Create New Project"
        width="ExtraLarge"
        height="Large">
        @if (showProjectModal()) {
          <app-project-form
            [showActions]="false"
            (submitted)="onProjectFormSubmit($event)"
            (cancelled)="showProjectModal.set(false)" />
        }
        <ng-template #footer>
          <div
            class="flex flex-col gap-3 border-t border-base-200 px-4 pt-4 sm:flex-row sm:items-center sm:justify-end">
            <div class="flex justify-end gap-3">
              <app-button
                color="Ghost"
                text="Cancel"
                classes="font-bold"
                (click)="showProjectModal.set(false)" />
              <app-button
                text="Create Project"
                classes="px-8"
                [disabled]="projectFormComponent()?.submitDisabled() ?? true"
                (click)="projectFormComponent()?.submit()" />
            </div>
          </div>
        </ng-template>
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
  private readonly router = inject(Router);
  private readonly signalR = inject(SignalRService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly projectFormComponent = viewChild(ProjectForm);
  protected readonly showProjectModal = signal(false);
  private signalRInitialized = false;
  private previousProjectIds = new Set<number>();
  private wasReconnecting = false;

  constructor() {
    this.store.loadMyProjects();
    this.store.loadHierarchy();
    this.store.loadTemplates();

    effect(() => {
      const projects = this.store.projects();
      const currentIds = new Set(projects.map((p) => p.id));

      if (!this.signalRInitialized) {
        this.signalRInitialized = true;
        void this.store.initSignalR();
        this.previousProjectIds = currentIds;
        return;
      }

      if (this.signalRInitialized) {
        const newIds = [...currentIds].filter((id) => !this.previousProjectIds.has(id));
        if (newIds.length > 0) {
          for (const id of newIds) {
            void this.store.joinNewProjectGroup(id);
          }
        }
        this.previousProjectIds = currentIds;
      }
    });

    effect(() => {
      const state = this.signalR.connectionState();

      if (state === 'reconnecting') {
        this.wasReconnecting = true;
      }

      if (this.wasReconnecting && state === 'connected') {
        this.wasReconnecting = false;
        void this.store.handleReconnect();
      }
    });

    this.destroyRef.onDestroy(() => {
      void this.store.disposeSignalR();
    });
  }

  protected onProjectFormSubmit(projectData: Partial<Project> & { templateId?: number | null }) {
    if (projectData.templateId && projectData.name) {
      this.store
        .applyTemplate(projectData.templateId, projectData.name, projectData.description)
        .subscribe((project) => {
          this.showProjectModal.set(false);
          void this.router.navigate(['/task-tracker', 'projects', project.id]);
        });
    } else {
      this.store.createProject(projectData).subscribe((project) => {
        this.showProjectModal.set(false);
        void this.router.navigate(['/task-tracker', 'projects', project.id]);
      });
    }
  }
}
