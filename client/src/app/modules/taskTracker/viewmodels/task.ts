import { CustomFieldDefinition, TaskCustomFieldValue } from './custom-field';
import { TaskListColumnViewModel } from './task-list-column';

export type UserInfo = {
  id: string;
  email: string;
  displayName: string;
  jobTitle?: string;
  department?: string;
  officeLocation?: string;
  photoUrl?: string;
};

export type Task = {
  id: number;
  projectId?: number;
  projectName?: string;
  owner: UserInfo;
  title: string;
  description?: string;
  dueDate?: string;
  priority: 'Low' | 'Medium' | 'High';
  status: 'To Do' | 'In Progress' | 'Completed';
  completedAt?: string;
  completedBy?: string;
  assignees: TaskAssignee[];
  tags: Tag[];
  customFieldValues?: TaskCustomFieldValue[];
  createdUtc: number;
  createdBy: string;
};

export type TaskAssignee = {
  id: number;
  user: UserInfo;
  label?: string;
  createdUtc: number;
};

export type Tag = {
  id: number;
  name: string;
  color?: string;
  owner?: UserInfo;
  projectId?: number;
  createdUtc: number;
  createdBy: string;
};

export type Project = {
  id: number;
  name: string;
  description?: string;
  createdUtc: number;
  createdBy: string;
  currentUserRole: 'Admin' | 'User';
  taskCount: number;
  completedTaskCount: number;
  members: ProjectMember[];
  tags: Tag[];
};

export type ProjectMember = {
  id: number;
  user: UserInfo;
  role: 'Admin' | 'User';
  createdUtc: number;
};

export type UserSearchResult = UserInfo;

export type TaskHistory = {
  id: number;
  changeType: string;
  field?: string;
  oldValue?: string;
  newValue?: string;
  changedBy: UserInfo;
  changedAtUtc: number;
};

export type ProjectTemplate = {
  id: number;
  name: string;
  description?: string;
  createdUtc: number;
  createdBy: string;
  currentUserRole: 'Admin' | 'User';
  members: ProjectTemplateMember[];
  tasks: ProjectTemplateTask[];
  customFields: CustomFieldDefinition[];
  columns: TaskListColumnViewModel[];
};

export type ProjectTemplateMember = {
  id: number;
  user: UserInfo;
  role: 'Admin' | 'User';
  createdUtc: number;
};

export type ProjectTemplateTask = {
  id: number;
  title: string;
  description?: string;
  priority: 'Low' | 'Medium' | 'High';
  status: 'To Do' | 'In Progress' | 'Completed';
  relativeDueDateDays?: number;
};
