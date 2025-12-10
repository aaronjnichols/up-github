import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

import { ClientLog } from 'app/services/logging/viewmodels';

@Injectable({
  providedIn: 'root',
})
export class LoggingService {
  private readonly http = inject(HttpClient);

  log(log: ClientLog) {
    return this.http.post('/api/log', log);
  }
}
