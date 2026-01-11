import { Injectable, Inject } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { BehaviorSubject } from 'rxjs';

type Theme = 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly storageKey = 'tricount_theme';
  private readonly themeSubject = new BehaviorSubject<Theme>('light');
  readonly theme$ = this.themeSubject.asObservable();

  constructor(@Inject(DOCUMENT) private document: Document) {
    const saved = localStorage.getItem(this.storageKey) as Theme | null;

    const prefersDark =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-color-scheme: dark)').matches;

    const initial: Theme = saved ?? (prefersDark ? 'dark' : 'light');
    this.setTheme(initial, false);
  }

  isDark(): boolean {
    return this.themeSubject.value === 'dark';
  }

  toggle(): void {
    this.setTheme(this.isDark() ? 'light' : 'dark');
  }

  setTheme(theme: Theme, persist = true): void {
    this.themeSubject.next(theme);

    // Applique une classe sur <html>
    const root = this.document.documentElement;
    root.classList.toggle('theme-dark', theme === 'dark');
    root.classList.toggle('theme-light', theme === 'light');

    if (persist) {
      localStorage.setItem(this.storageKey, theme);
    }
  }
}
