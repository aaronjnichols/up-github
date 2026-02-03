import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixUserSearchPhotoUrls } from '../utils/photo-utils';
import { UserSearchResult } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class UserSearchService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/users/search`;

  searchUsers(query: string): Observable<UserSearchResult[]> {
    return this.http
      .get<UserSearchResult[]>(this.baseUrl, {
        params: { query },
      })
      .pipe(map((users) => fixUserSearchPhotoUrls(users)));
  }
}
