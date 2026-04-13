import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ProjectNotificationSettings } from 'app/modules/taskTracker/viewmodels/task';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class ProjectNotificationSettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/projects`;

  getSettings(projectId: number): Observable<ProjectNotificationSettings> {
    return this.http.get<ProjectNotificationSettings>(
      `${this.baseUrl}/${projectId}/notification-settings`,
    );
  }

  updateSettings(
    projectId: number,
    settings: ProjectNotificationSettings,
  ): Observable<ProjectNotificationSettings> {
    return this.http.put<ProjectNotificationSettings>(
      `${this.baseUrl}/${projectId}/notification-settings`,
      settings,
    );
  }
}
