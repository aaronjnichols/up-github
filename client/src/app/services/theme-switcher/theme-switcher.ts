import { Injectable, signal } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ThemeSwitcher {
  public readonly selectedTheme = signal<'light' | 'dark'>('light');

  public init(): void {
    const defaultThemeFromSystem = window.matchMedia('(prefers-color-scheme:dark)').matches
      ? 'dark'
      : 'light';
    const themeInStorage = localStorage.getItem('data-theme');

    if (themeInStorage) {
      this.setTheme(themeInStorage === 'dark' ? 'dark' : 'light');
    } else {
      this.setTheme(defaultThemeFromSystem);
    }
  }

  public setTheme(themeName: 'light' | 'dark'): void {
    document.documentElement.setAttribute('data-theme', themeName);
    localStorage.setItem('data-theme', themeName);
    this.selectedTheme.set(themeName);
  }
}
