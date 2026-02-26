import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { UserSettings } from 'app/modules/taskTracker/viewmodels/task';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class UserSettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/settings`;

  getSettings(): Observable<UserSettings> {
    return this.http.get<UserSettings>(this.baseUrl);
  }

  updateSettings(settings: UserSettings): Observable<UserSettings> {
    return this.http.put<UserSettings>(this.baseUrl, settings);
  }
}
