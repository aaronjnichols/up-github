import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { inject, Injectable, PLATFORM_ID, signal } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ThemeService {
  private platformId = inject(PLATFORM_ID);
  private doc = inject(DOCUMENT);

  isDark = signal<boolean>(false);

  constructor() {
    if (isPlatformBrowser(this.platformId)) {
      const isDarkDefault = this.doc.documentElement.classList.contains('dark');
      this.isDark.set(isDarkDefault);
    }
  }

  setDark(themeIsDark: boolean) {
    if (!isPlatformBrowser(this.platformId)) return;
    this.doc.documentElement.classList.toggle('dark', themeIsDark);
    localStorage['theme'] = themeIsDark ? 'dark' : 'light';
    this.isDark.set(themeIsDark);
  }
}
