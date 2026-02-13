import { Injectable, inject } from '@angular/core';
import { UserSearchService as SharedUserSearchService } from 'app/services/user-search/user-search.service';
import { Observable } from 'rxjs';
import { UserSearchResult } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class UserSearchService {
  private readonly sharedService = inject(SharedUserSearchService);

  searchUsers(query: string): Observable<UserSearchResult[]> {
    return this.sharedService.searchUsers(query, 'task-tracker');
  }
}
