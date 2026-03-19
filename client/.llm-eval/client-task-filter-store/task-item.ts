export interface TaskItem {
  id: number;
  title: string;
  status: 'Pending' | 'InProgress' | 'Completed';
  priority: number;
}
