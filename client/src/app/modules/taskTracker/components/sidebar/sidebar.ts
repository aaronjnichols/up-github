import { BreakpointObserver } from '@angular/cdk/layout';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, output, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { TaskTrackerStore } from '../../services/store';
import { CountBadge } from '../count-badge/count-badge';
import { RefreshButton } from '../refresh-button/refresh-button';

@Component({
  selector: 'app-task-tracker-sidebar',
  imports: [Button, CommonModule, CountBadge, Icon, RefreshButton],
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
          [class.bg-primary]="!store.selectedProjectId() && !router.url.includes('/templates')"
          [class.text-primary-content]="
            !store.selectedProjectId() && !router.url.includes('/templates')
          "
          [class.hover:bg-base-200]="store.selectedProjectId() || router.url.includes('/templates')"
          [class.px-0]="collapsed()"
          [class.justify-center]="collapsed()"
          (click)="router.navigate(['/task-tracker'])">
          <app-icon iconCode="task_alt" class="shrink-0 text-xl" />

          @if (!collapsed()) {
            <span class="flex-1 truncate text-left font-bold">My Tasks</span>
            <app-count-badge
              [count]="store.myTasksCount()"
              [hoverEffect]="false"
              [additionalClasses]="
                !store.selectedProjectId() && !router.url.includes('/templates')
                  ? 'bg-primary-content text-primary'
                  : 'bg-base-200'
              " />
          } @else {
            <div
              class="absolute top-1/2 left-full z-50 ml-2 -translate-y-1/2 rounded-md bg-base-300 px-2 py-1 text-xs font-bold whitespace-nowrap opacity-0 shadow-lg transition-opacity group-hover:opacity-100">
              My Tasks ({{ store.myTasksCount() }})
            </div>
          }
        </button>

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
      <div class="custom-scrollbar flex-1 space-y-1 overflow-x-hidden overflow-y-auto px-3 pb-4">
        @if (store.loadingProjects()) {
          <div class="flex flex-col items-center justify-center gap-2 py-4 opacity-50">
            <span class="loading loading-sm loading-spinner"></span>
          </div>
        }

        @for (project of store.projects(); track project.id) {
          <button
            class="group relative flex w-full items-center gap-3 rounded-xl px-4 py-3 text-sm font-medium transition-all duration-200"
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
              <div
                class="h-2 w-2 rounded-full ring-2 ring-primary/20 ring-offset-2 transition-all group-hover:ring-primary/40"
                [class.bg-primary-content]="store.selectedProjectId() === project.id"
                [class.bg-primary]="store.selectedProjectId() !== project.id"></div>

              <span class="flex-1 truncate text-left">{{ project.name }}</span>

              <app-count-badge
                [count]="project.taskCount"
                [additionalClasses]="
                  store.selectedProjectId() === project.id ? 'bg-primary-content text-primary' : ''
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
    </aside>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTrackerSidebar implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly router = inject(Router);
  protected readonly breakpointObserver = inject(BreakpointObserver);

  protected readonly collapsed = signal(false);

  /** Emitted when the create project button is clicked */
  readonly createProject = output<void>();

  ngOnInit() {
    this.breakpointObserver.observe('(max-width: 1024px)').subscribe((result) => {
      this.collapsed.set(result.matches);
    });
  }
}
