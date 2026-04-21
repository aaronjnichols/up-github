import { environment } from 'environments/environment';
import {
  Project,
  ProjectTemplate,
  Tag,
  Task,
  TaskComment,
  UserInfo,
  UserSearchResult,
} from '../viewmodels/task';

/**
 * Ensures that a photo URL is absolute by prepending the API base URL if it's relative.
 */
export function resolvePhotoUrl(url: string | undefined): string | undefined {
  if (!url) return undefined;
  if (url.startsWith('/')) {
    return `${environment.apiUrl}${url}`;
  }
  return url;
}

/**
 * Fixes all photo URLs in a UserInfo object.
 */
export function fixUserPhotoUrls(user: UserInfo): UserInfo {
  if (!user) return user;
  return {
    ...user,
    photoUrl: resolvePhotoUrl(user.photoUrl),
  };
}

/**
 * Fixes all photo URLs in a Task object.
 */
export function fixTaskPhotoUrls(task: Task): Task {
  if (!task) return task;
  return {
    ...task,
    owner: task.owner ? fixUserPhotoUrls(task.owner) : task.owner,
    requestor: task.requestor ? fixUserPhotoUrls(task.requestor) : task.requestor,
    customFieldValues: task.customFieldValues?.map((value) => ({
      ...value,
      employeeValue: value.employeeValue
        ? fixUserPhotoUrls(value.employeeValue)
        : value.employeeValue,
    })),
    assignees: task.assignees
      ? task.assignees.map((a) => ({
          ...a,
          user: fixUserPhotoUrls(a.user),
        }))
      : task.assignees,
    tags: task.tags
      ? task.tags.map((t) => ({
          ...t,
          owner: t.owner ? fixUserPhotoUrls(t.owner) : undefined,
        }))
      : task.tags,
  };
}

/**
 * Fixes all photo URLs in a Project object.
 */
export function fixProjectPhotoUrls(project: Project): Project {
  if (!project) return project;
  return {
    ...project,
    members: project.members
      ? project.members.map((m) => ({
          ...m,
          user: fixUserPhotoUrls(m.user),
        }))
      : project.members,
    tags: project.tags
      ? project.tags.map((t) => ({
          ...t,
          owner: t.owner ? fixUserPhotoUrls(t.owner) : undefined,
        }))
      : project.tags,
  };
}

/**
 * Fixes all photo URLs in a Tag object.
 */
export function fixTagPhotoUrls(tag: Tag): Tag {
  if (!tag) return tag;
  return {
    ...tag,
    owner: tag.owner ? fixUserPhotoUrls(tag.owner) : undefined,
  };
}

/**
 * Fixes all photo URLs in a list of UserSearchResult objects.
 */
export function fixUserSearchPhotoUrls(users: UserSearchResult[]): UserSearchResult[] {
  return users.map((user) => fixUserPhotoUrls(user));
}

/**
 * Fixes all photo URLs in a ProjectTemplate object.
 */
export function fixTemplatePhotoUrls(template: ProjectTemplate): ProjectTemplate {
  if (!template) return template;
  return {
    ...template,
    members: template.members
      ? template.members.map((m) => ({
          ...m,
          user: fixUserPhotoUrls(m.user),
        }))
      : template.members,
  };
}

/**
 * Fixes all photo URLs in a TaskComment object.
 */
export function fixCommentPhotoUrls(comment: TaskComment): TaskComment {
  if (!comment) return comment;
  return {
    ...comment,
    author: fixUserPhotoUrls(comment.author),
  };
}
