import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import {
  CreateNotificationRequest,
  EntraUserViewModel,
  NotificationFullViewModel,
  NotificationViewModel,
} from './notification.viewmodel';

@Injectable({
  providedIn: 'root',
})
export class NotificationsService {
  private readonly http = inject(HttpClient);

  /**
   * Retrieves current user's notifications created between the specified start and end dates.
   * @param startDateUnixMs The start date as Unix milliseconds since epoch (UTC).
   * @param endDateUnixMs The end date as Unix milliseconds since epoch (UTC).
   * @returns An Observable containing the list of notifications.
   */
  getNotifications(
    startDateUnixMs: number,
    endDateUnixMs: number,
  ): Observable<NotificationViewModel[]> {
    const params = new HttpParams()
      .set('startDateUnixMs', startDateUnixMs.toString())
      .set('endDateUnixMs', endDateUnixMs.toString());

    return this.http.get<NotificationViewModel[]>(`${environment.apiUrl}/notifications`, {
      params,
    });
  }

  /**
   * Retrieves all notifications created between the specified start and end dates.
   * Requires administrative privileges.
   * @param startDateUnixMs The start date as Unix milliseconds since epoch (UTC).
   * @param endDateUnixMs The end date as Unix milliseconds since epoch (UTC).
   * @returns An Observable containing the list of notifications.
   */
  getAllNotifications(
    startDateUnixMs: number,
    endDateUnixMs: number,
  ): Observable<NotificationFullViewModel[]> {
    const params = new HttpParams()
      .set('startDateUnixMs', startDateUnixMs.toString())
      .set('endDateUnixMs', endDateUnixMs.toString());

    return this.http.get<NotificationFullViewModel[]>(`${environment.apiUrl}/notifications/all`, {
      params,
    });
  }

  /**
   * Marks a notification as read.
   * @param id The ID of the notification to mark as read.
   * @returns An Observable that completes when the operation is successful.
   */
  markAsRead(id: number): Observable<void> {
    return this.http.put<void>(`${environment.apiUrl}/notifications/inapp/${id}/read`, {});
  }

  /**
   * Creates a new notification.
   * @param request The notification details.
   * @returns An Observable that completes when the operation is successful.
   */
  createNotification(request: CreateNotificationRequest): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/notifications`, request);
  }

  /**
   * Retrieves all Entra users. Requires admin privileges.
   * @returns An Observable containing the list of Entra users.
   */
  getEntraUsers(): Observable<EntraUserViewModel[]> {
    return this.http.get<EntraUserViewModel[]>(`${environment.apiUrl}/notifications/entra-users`);
  }

  /**
   * Refreshes a single Entra user's details from Microsoft Graph.
   * @param id The internal database ID of the user to refresh.
   * @returns An Observable that completes when the operation is successful.
   */
  refreshEntraUser(id: number): Observable<void> {
    return this.http.post<void>(
      `${environment.apiUrl}/notifications/entra-users/${id}/refresh`,
      {},
    );
  }
}
