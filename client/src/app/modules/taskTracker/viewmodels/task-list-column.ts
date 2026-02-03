import { Task } from './task';

export type TaskListColumnViewModel = {
  columnKey: string;
  label: string;
  columnType: 'System' | 'Custom';
  isVisible: boolean;
  sortOrder: number;
};

export type TaskListColumnsResponse = {
  columns: TaskListColumnViewModel[];
};

export type SaveTaskListColumnsRequest = {
  columns: TaskListColumnViewModel[];
};

export type TaskListWithMetadata = {
  visibleColumns: TaskListColumnViewModel[];
  tasks: Task[];
};
