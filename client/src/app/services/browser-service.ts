import { Injectable } from '@angular/core';

export type BrowserType = 'Edge' | 'Chrome' | 'Firefox' | 'Safari' | 'Unknown';

@Injectable({
  providedIn: 'root',
})
export class BrowserService {
  getCurrentBrowser(): BrowserType {
    const userAgent = navigator.userAgent;
    if (userAgent.includes('Edg')) {
      return 'Edge';
    } else if (userAgent.includes('Chrome')) {
      return 'Chrome';
    } else if (userAgent.includes('Firefox')) {
      return 'Firefox';
    } else if (userAgent.includes('Safari')) {
      return 'Safari';
    } else {
      return 'Unknown';
    }
  }
}
