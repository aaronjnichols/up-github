import { computed, signal } from '@angular/core';

export type PresenceInfo<T = unknown> = {
  username: string;
  connectionId: string;
  metadata?: T;
};

export class PresenceTracker<T = unknown> {
  readonly users = signal<Map<string, PresenceInfo<T>>>(new Map());
  readonly userList = computed(() => Array.from(this.users().values()));

  addUser(connectionId: string, username: string, metadata?: T): void {
    this.users.update((users) => {
      const newUsers = new Map(users);
      newUsers.set(connectionId, { username, connectionId, metadata });
      return newUsers;
    });
  }

  removeUser(connectionId: string): void {
    this.users.update((users) => {
      const newUsers = new Map(users);
      newUsers.delete(connectionId);
      return newUsers;
    });
  }

  updateMetadata(connectionId: string, metadata: T): void {
    this.users.update((users) => {
      const user = users.get(connectionId);
      if (!user) return users;

      const newUsers = new Map(users);
      newUsers.set(connectionId, { ...user, metadata });
      return newUsers;
    });
  }

  getUsersByMetadata(predicate: (metadata?: T) => boolean): PresenceInfo<T>[] {
    return Array.from(this.users().values()).filter((u) => predicate(u.metadata));
  }
}
