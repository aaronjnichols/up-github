import { environment } from 'environments/environment';
import { UserInfo } from '../models/user';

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
 * Fixes all photo URLs in a list of UserSearchResult objects.
 */
export function fixUserSearchPhotoUrls<T extends UserInfo>(users: T[]): T[] {
  return users.map((user) => fixUserPhotoUrls(user) as T);
}
