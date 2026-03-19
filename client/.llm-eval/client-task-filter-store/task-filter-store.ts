import { computed, signal } from '@angular/core';
import { TaskItem } from './task-item';

export class TaskFilterStore {
  readonly tasks = signal<TaskItem[]>([]);
  readonly query = signal('');
  readonly hideCompleted = signal(true);
  readonly sortDirection = signal<'asc' | 'desc'>('asc');

  readonly visibleTasks = computed(() => {
    const normalizedQuery = this.query().trim().toLowerCase();

    const filtered = this.tasks().filter((task) => {
      if (this.hideCompleted() && task.status === 'Completed') {
        return false;
      }

      if (!normalizedQuery) {
        return true;
      }

      return task.title.toLowerCase().includes(normalizedQuery);
    });

    return filtered.toSorted((left, right) =>
      this.sortDirection() === 'asc'
        ? right.priority - left.priority
        : left.priority - right.priority,
    );
  });

  setTasks(tasks: TaskItem[]): void {
    this.tasks.set(tasks);
  }

  setQuery(query: string): void {
    this.query.set(query);
  }

  setSortDirection(sortDirection: 'asc' | 'desc'): void {
    this.sortDirection.set(sortDirection);
  }
}
