import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import { WhiteboardBoard, WhiteboardMember } from '../viewmodels/whiteboard-board';

@Injectable({
  providedIn: 'root',
})
export class WhiteboardApiService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly apiBaseUrl = environment.apiUrl;
  private readonly moduleUrl = `${this.apiBaseUrl}/whiteboard`;

  getBoards(): Observable<WhiteboardBoard[]> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.LoadList', 'whiteboard');
    return this.http.get<WhiteboardBoard[]>(this.moduleUrl);
  }

  getBoard(id: number): Observable<WhiteboardBoard> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Load', 'whiteboard');
    return this.http.get<WhiteboardBoard>(`${this.moduleUrl}/${id}`);
  }

  createBoard(board: Partial<WhiteboardBoard>): Observable<WhiteboardBoard> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Create', 'whiteboard');
    return this.http.post<WhiteboardBoard>(this.moduleUrl, board);
  }

  updateBoard(id: number, board: Partial<WhiteboardBoard>): Observable<WhiteboardBoard> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Save', 'whiteboard');
    return this.http.put<WhiteboardBoard>(`${this.moduleUrl}/${id}`, board);
  }

  deleteBoard(id: number): Observable<void> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Delete', 'whiteboard');
    return this.http.delete<void>(`${this.moduleUrl}/${id}`);
  }

  addMember(boardId: number, member: Partial<WhiteboardMember>): Observable<WhiteboardMember> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.AddMember', 'whiteboard');
    return this.http.post<WhiteboardMember>(`${this.moduleUrl}/${boardId}/members`, member);
  }

  updateMemberRole(boardId: number, email: string, role: string): Observable<void> {
    this.telemetryContextService.setOperationContext(
      'Whiteboard.Board.UpdateMemberRole',
      'whiteboard',
    );
    return this.http.put<void>(
      `${this.moduleUrl}/${boardId}/members/${email}`,
      JSON.stringify(role),
      {
        headers: { 'Content-Type': 'application/json' },
      },
    );
  }

  removeMember(boardId: number, email: string): Observable<void> {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.RemoveMember', 'whiteboard');
    return this.http.delete<void>(`${this.moduleUrl}/${boardId}/members/${email}`);
  }
}
