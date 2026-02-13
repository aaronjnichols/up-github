import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { UserSearchResult } from '../../models/user';
import { fixUserSearchPhotoUrls } from '../../utils/photo-utils';

@Injectable({ providedIn: 'root' })
export class UserSearchService {
  private readonly http = inject(HttpClient);

  searchUsers(query: string, modulePath = 'task-tracker'): Observable<UserSearchResult[]> {
    return this.http
      .get<UserSearchResult[]>(`${environment.apiUrl}/${modulePath}/users/search`, {
        params: { query },
      })
      .pipe(map((users) => fixUserSearchPhotoUrls(users)));
  }
}
