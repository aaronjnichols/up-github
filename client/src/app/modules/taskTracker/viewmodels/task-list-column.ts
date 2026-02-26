import { Task, TeamMember, TeamTask } from './task';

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

export type TeamTasksWithMetadata = {
  visibleColumns: TaskListColumnViewModel[];
  tasks: TeamTask[];
  teamMembers: TeamMember[];
};
