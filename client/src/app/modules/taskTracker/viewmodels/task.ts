import { UserInfo, UserSearchResult } from 'app/models/user';
import { CustomFieldDefinition, TaskCustomFieldValue } from './custom-field';
import { TaskListColumnViewModel } from './task-list-column';

export type { UserInfo, UserSearchResult };

export type Task = {
  id: number;
  projectId?: number;
  projectName?: string;
  owner: UserInfo;
  requestor?: UserInfo | null;
  requestorEmail?: string | null;
  title: string;
  description?: string;
  dueDate?: string | null;
  priority: 'Low' | 'Medium' | 'High';
  status: string;
  completedAt?: string;
  completedBy?: string;
  assignees: TaskAssignee[];
  tags: Tag[];
  customFieldValues?: TaskCustomFieldValue[];
  createdUtc: number;
  createdBy: string;
  attachments?: TaskAttachment[];
  orderIndex?: number | null;
  parentTaskId?: number | null;
  parentTaskTitle?: string | null;
  subTasks?: SubTaskSummary[];
};

export type TaskAttachment = {
  id: number;
  uniqueId: string;
  fileName: string;
  contentType: string;
  azureUri?: string;
};

export type SubTaskSummary = {
  id: number;
  title: string;
  status: string;
  priority: 'Low' | 'Medium' | 'High';
  dueDate?: string | null;
  assignees: TaskAssignee[];
  completedAt?: string;
  orderIndex?: number | null;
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
  isArchived: boolean;
  subTasksEnabled: boolean;
  subTaskAssigneesEnabled: boolean;
  members: ProjectMember[];
  tags: Tag[];
};

export type UserSettings = {
  subTasksEnabled: boolean;
  hideSubTasksInBoard: boolean;
};

export type ProjectNotificationSettings = {
  taskAssignmentEmailEnabled: boolean;
};

export type ProjectMember = {
  id: number;
  user: UserInfo;
  role: 'Admin' | 'User';
  createdUtc: number;
};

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
  status: string;
  relativeDueDateDays?: number;
};

export type StatusDefinition = {
  id: number;
  projectId?: number;
  name: string;
  color: string;
  sortOrder: number;
  isSystem: boolean;
};

export type VisionEmployeeHierarchyEntry = {
  employeeNumber: string;
  firstName: string;
  lastName: string;
  homeCompany: string;
  supervisorEmployeeNumber: string;
  supervisorFirstName: string;
  supervisorLastName: string;
  hierarchyLevel: number;
};

export type HierarchyResponse = VisionEmployeeHierarchyEntry[];

export type TeamMember = {
  id: string;
  name: string;
  email: string;
  role: string;
  photoUrl?: string;
};

export type TeamTask = Task & {
  assignees: TaskAssignee[];
};

export type TaskComment = {
  id: number;
  taskId: number;
  author: UserInfo;
  content: string;
  createdAtUtc: number;
  modifiedAtUtc?: number;
  isDeleted: boolean;
  deletedByDisplayName?: string;
};
