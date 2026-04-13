import {
  CdkDrag,
  CdkDragDrop,
  CdkDragHandle,
  CdkDropList,
  moveItemInArray,
} from '@angular/cdk/drag-drop';
import { BreakpointObserver } from '@angular/cdk/layout';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { TaskTrackerStore } from '../../services/store';
import { CountBadge } from '../count-badge/count-badge';
import { RefreshButton } from '../refresh-button/refresh-button';

@Component({
  selector: 'app-task-tracker-sidebar',
  imports: [
    Button,
    CdkDrag,
    CdkDragHandle,
    CdkDropList,
    CommonModule,
    CountBadge,
    Icon,
    Modal,
    RefreshButton,
  ],
  styles: [
    `
      .custom-scrollbar {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.1) transparent;
      }
      .custom-scrollbar::-webkit-scrollbar {
        width: 4px;
      }
      .custom-scrollbar::-webkit-scrollbar-track {
        background: transparent;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.1);
        border-radius: 10px;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb:hover {
        background-color: oklch(var(--bc) / 0.2);
      }
    `,
  ],
  template: `
    <aside
      class="flex h-full flex-col overflow-hidden border border-base-300 bg-base-100 transition-all duration-300 ease-in-out"
      [class.w-72]="!collapsed()"
      [class.w-18]="collapsed()">
      <div
        class="flex items-center pt-6 pb-6"
        [class.px-4]="!collapsed()"
        [class.justify-between]="!collapsed()"
        [class.justify-center]="collapsed()">
        @if (!collapsed()) {
          <h2
            class="animate-in fade-in slide-in-from-left-4 text-2xl font-black tracking-tight text-primary">
            Projects
          </h2>
        }
        <div class="flex items-center gap-1">
          <app-button
            color="Ghost"
            shape="Circle"
            size="Small"
            [icon]="collapsed() ? 'menu' : 'menu_open'"
            text=""
            classes="text-base-content/50 hover:text-primary"
            (click)="collapsed.set(!collapsed())"
            [title]="collapsed() ? 'Expand Sidebar' : 'Collapse Sidebar'" />
        </div>
      </div>

      <!-- Main Navigation -->
      <div class="shrink-0 space-y-1 px-3">
        <button
          class="group relative flex w-full items-center gap-3 rounded-xl px-4 py-3 text-sm font-medium transition-all duration-200"
          [class.bg-primary]="isMyTasksActive()"
          [class.text-primary-content]="isMyTasksActive()"
          [class.hover:bg-base-200]="!isMyTasksActive()"
          [class.px-0]="collapsed()"
          [class.justify-center]="collapsed()"
          (click)="navigateToMyTasks()">
          <app-icon iconCode="task_alt" class="shrink-0 text-xl" />

          @if (!collapsed()) {
            <span class="flex-1 truncate text-left font-bold">My Tasks</span>
            <app-count-badge
              [count]="store.myTasksCount()"
              [hoverEffect]="false"
              [additionalClasses]="
                isMyTasksActive() ? 'bg-primary-content text-primary' : 'bg-base-200'
              " />
          } @else {
            <div
              class="absolute top-1/2 left-full z-50 ml-2 -translate-y-1/2 rounded-md bg-base-300 px-2 py-1 text-xs font-bold whitespace-nowrap opacity-0 shadow-lg transition-opacity group-hover:opacity-100">
              My Tasks ({{ store.myTasksCount() }})
            </div>
          }
        </button>

        @if (store.hasTeamMembers()) {
          <button
            class="group relative flex w-full items-center gap-3 rounded-xl px-4 py-2 text-sm font-medium transition-all duration-200"
            [class.bg-primary]="isMyTeamActive()"
            [class.text-primary-content]="isMyTeamActive()"
            [class.hover:bg-base-200]="!isMyTeamActive()"
            [class.px-0]="collapsed()"
            [class.justify-center]="collapsed()"
            (click)="navigateToMyTeam()">
            <app-icon iconCode="group" class="shrink-0 text-xl" />

            @if (!collapsed()) {
              <span class="flex-1 truncate text-left font-bold">My Team</span>
              @if (store.myTeamBadgeLoaded()) {
                <app-count-badge
                  [count]="store.myTeamTasksCount()"
                  [hoverEffect]="false"
                  [additionalClasses]="
                    isMyTeamActive() ? 'bg-primary-content text-primary' : 'bg-base-200'
                  " />
              }
            } @else {
              <div
                class="absolute top-1/2 left-full z-50 ml-2 -translate-y-1/2 rounded-md bg-base-300 px-2 py-1 text-xs font-bold whitespace-nowrap opacity-0 shadow-lg transition-opacity group-hover:opacity-100">
                @if (store.myTeamBadgeLoaded()) {
                  My Team ({{ store.myTeamTasksCount() }})
                } @else {
                  My Team
                }
              </div>
            }
          </button>
        }

        <button
          class="group relative flex w-full items-center gap-3 rounded-xl px-4 py-3 text-sm font-medium transition-all duration-200"
          [class.bg-primary]="router.url.includes('/templates')"
          [class.text-primary-content]="router.url.includes('/templates')"
          [class.hover:bg-base-200]="!router.url.includes('/templates')"
          [class.px-0]="collapsed()"
          [class.justify-center]="collapsed()"
          (click)="router.navigate(['/task-tracker/templates'])">
          <app-icon iconCode="auto_awesome" class="shrink-0 text-xl" />

          @if (!collapsed()) {
            <span class="flex-1 truncate text-left font-bold">Templates</span>
          } @else {
            <div
              class="absolute top-1/2 left-full z-50 ml-2 -translate-y-1/2 rounded-md bg-base-300 px-2 py-1 text-xs font-bold whitespace-nowrap opacity-0 shadow-lg transition-opacity group-hover:opacity-100">
              Templates
            </div>
          }
        </button>
      </div>

      <div
        class="divider my-2 shrink-0 opacity-50"
        [class.mx-3]="!collapsed()"
        [class.mx-1]="collapsed()"></div>

      <!-- Project List - Scrollable -->
      <div
        class="custom-scrollbar flex-1 overflow-x-hidden overflow-y-auto px-3 pb-4"
        cdkDropList
        [cdkDropListDisabled]="!!projectFilter()"
        (cdkDropListDropped)="onProjectDrop($event)">
        <div class="flex min-h-full flex-col">
          @if (!collapsed()) {
            <label
              class="mb-2 flex items-center gap-2 rounded-xl border border-base-300 bg-base-100 px-3 py-2 shadow-sm">
              <app-icon iconCode="search" class="text-sm text-base-content/60" />
              <input
                type="text"
                class="w-full bg-transparent text-sm font-medium outline-none placeholder:text-base-content/50"
                placeholder="Filter Projects..."
                [value]="projectFilter()"
                (input)="projectFilter.set($any($event.target).value)" />
              @if (projectFilter()) {
                <button
                  class="btn btn-circle text-base-content/30 btn-ghost btn-xs hover:text-error"
                  (click)="projectFilter.set('')"
                  title="Clear project filter">
                  <app-icon iconCode="close" class="text-[10px]" />
                </button>
              }
            </label>
          }

          <div class="space-y-1">
            @if (store.loadingProjects()) {
              <div class="flex flex-col items-center justify-center gap-2 py-4 opacity-50">
                <span class="loading loading-sm loading-spinner"></span>
              </div>
            }

            @for (project of filteredProjects(); track project.id) {
              <button
                cdkDrag
                cdkDragBoundary=".custom-scrollbar"
                cdkDragPreviewClass="cdk-drag-preview"
                class="group relative flex w-full cursor-default items-center gap-3 rounded-xl px-4 py-3 text-sm font-medium transition-all duration-200"
                [class.bg-primary]="store.selectedProjectId() === project.id"
                [class.text-primary-content]="store.selectedProjectId() === project.id"
                [class.hover:bg-base-200]="store.selectedProjectId() !== project.id"
                [class.px-0]="collapsed()"
                [class.justify-center]="collapsed()"
                (click)="router.navigate(['/task-tracker/projects', project.id])">
                @if (collapsed()) {
                  <div
                    class="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-base-200 font-black text-primary uppercase shadow-sm">
                    {{ project.name.slice(0, 2) }}
                  </div>
                  <div
                    class="absolute top-1/2 left-full z-50 ml-2 -translate-y-1/2 rounded-md bg-base-300 px-2 py-1 text-xs font-bold whitespace-nowrap opacity-0 shadow-lg transition-opacity group-hover:opacity-100">
                    {{ project.name }} ({{ project.taskCount }})
                  </div>
                } @else {
                  <app-icon
                    cdkDragHandle
                    iconCode="drag_indicator"
                    class="shrink-0 cursor-grab text-lg transition-all active:cursor-grabbing"
                    [class.text-primary-content]="store.selectedProjectId() === project.id"
                    [class.text-base-content/40]="store.selectedProjectId() !== project.id" />

                  <span class="flex-1 truncate text-left">{{ project.name }}</span>

                  <app-count-badge
                    [count]="project.taskCount"
                    [additionalClasses]="
                      store.selectedProjectId() === project.id
                        ? 'bg-primary-content text-primary'
                        : ''
                    " />

                  <div
                    class="btn flex btn-circle items-center justify-center opacity-0 btn-ghost transition-opacity btn-xs group-hover:opacity-100"
                    [class.text-primary-content]="store.selectedProjectId() === project.id"
                    title="Project Details">
                    <app-icon iconCode="navigate_next" class="text-base" />
                  </div>
                }
              </button>
            }
          </div>

          @if (!collapsed()) {
            <button
              class="mt-auto pt-3 text-left text-xs font-medium text-base-content/45 transition-colors hover:text-base-content/70"
              (click)="showArchivedProjectsModal.set(true)">
              Archived Projects
            </button>
          }
        </div>
      </div>

      <div class="border-t border-base-300" [class.p-2]="collapsed()">
        <div class="flex items-center gap-1 p-2" [class.flex-col]="collapsed()">
          @if (collapsed()) {
            <app-button
              color="Ghost"
              shape="Square"
              icon="add"
              text=""
              classes="w-full text-primary hover:bg-primary/10"
              (click)="createProject.emit()"
              title="New Project" />
            <app-refresh-button
              [sidebar]="true"
              [collapsed]="true"
              [loading]="store.loadingProjects()"
              tooltip="Refresh Projects"
              (refresh)="store.loadMyProjects(true)" />
          } @else {
            <div class="flex w-full items-center justify-between">
              <app-button
                color="Ghost"
                text="Add Project"
                icon="add"
                classes="flex-1 font-bold text-primary hover:bg-primary/10 justify-start px-4 py-6 rounded-xl"
                (click)="createProject.emit()"
                title="New Project" />
              <app-refresh-button
                [sidebar]="true"
                [collapsed]="false"
                [loading]="store.loadingProjects()"
                tooltip="Refresh Projects"
                (refresh)="store.loadMyProjects(true)" />
            </div>
          }
        </div>
      </div>

      <app-modal [(visible)]="showArchivedProjectsModal" title="Archived Projects" width="Medium">
        @if (showArchivedProjectsModal()) {
          <div class="space-y-3">
            @if (!store.archivedProjects().length) {
              <p class="text-sm text-base-content/60">No archived projects yet.</p>
            } @else {
              @for (project of store.archivedProjects(); track project.id) {
                <div
                  class="flex items-center justify-between gap-4 rounded-xl border border-base-300 bg-base-200/35 px-4 py-3">
                  <div class="min-w-0">
                    <div class="truncate font-semibold">{{ project.name }}</div>
                    <div class="text-xs text-base-content/55">
                      {{ project.taskCount }} open tasks
                    </div>
                  </div>
                  @if (project.currentUserRole === 'Admin') {
                    <app-button
                      color="Ghost"
                      size="Small"
                      text="Restore"
                      classes="whitespace-nowrap text-primary hover:bg-primary/10"
                      (click)="restoreProject(project.id, project.name)" />
                  }
                </div>
              }
            }
          </div>
        }
      </app-modal>
    </aside>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTrackerSidebar implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly router = inject(Router);
  protected readonly breakpointObserver = inject(BreakpointObserver);

  protected readonly collapsed = this.store.projectSidebarCollapsed;
  protected readonly showArchivedProjectsModal = signal(false);
  protected readonly projectFilter = signal('');
  protected readonly filteredProjects = computed(() => {
    const filterText = this.projectFilter().toLowerCase().trim();
    if (!filterText) {
      return this.store.activeProjects();
    }
    return this.store
      .activeProjects()
      .filter((project) => project.name.toLowerCase().includes(filterText));
  });

  /** Emitted when the create project button is clicked */
  readonly createProject = output<void>();

  ngOnInit() {
    this.breakpointObserver.observe('(max-width: 1024px)').subscribe((result) => {
      this.collapsed.set(result.matches);
    });
  }

  protected isMyTasksActive() {
    return (
      !this.router.url.includes('/my-team') &&
      !this.router.url.includes('/projects/') &&
      !this.router.url.includes('/templates') &&
      !this.store.selectedProjectId()
    );
  }

  protected isMyTeamActive() {
    return this.router.url.includes('/my-team');
  }

  protected navigateToMyTasks() {
    this.store.selectMyTasks();
    this.router.navigate(['/task-tracker']);
  }

  protected navigateToMyTeam() {
    if (this.isMyTeamActive()) {
      this.store.resetMyTeamFiltersAndReload();
      return;
    }
    this.store.selectMyTeam();
    this.router.navigate(['/task-tracker/my-team']);
  }

  protected onProjectDrop(event: CdkDragDrop<unknown>) {
    if (event.previousIndex === event.currentIndex) {
      return;
    }

    const projects = [...this.store.activeProjects()];
    moveItemInArray(projects, event.previousIndex, event.currentIndex);
    this.store.reorderProjects(projects.map((p) => p.id)).subscribe();
  }

  protected restoreProject(projectId: number, projectName: string) {
    if (!confirm(`Are you sure you want to restore the project "${projectName}"?`)) {
      return;
    }

    this.store.updateProject(projectId, { isArchived: false }).subscribe();
  }
}
