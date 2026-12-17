import { effect, Service, signal } from '@angular/core';

export type Theme = 'light' | 'dark';

const STORAGE_KEY = 'stockflow-theme';

@Service()
export class ThemeService {
  readonly #theme = signal<Theme>('light');
  readonly theme = this.#theme.asReadonly();

  constructor() {
    effect(() => {
      document.documentElement.classList.toggle(
        'dark',
        this.#theme() === 'dark',
      );
    });
  }

  /** Reads the saved preference, falling back to the OS setting. */
  init(): void {
    const saved = localStorage.getItem(STORAGE_KEY);
    const preferred: Theme =
      saved === 'light' || saved === 'dark'
        ? saved
        : window.matchMedia('(prefers-color-scheme: dark)').matches
          ? 'dark'
          : 'light';
    this.#theme.set(preferred);
  }

  toggle(): void {
    const next: Theme = this.#theme() === 'dark' ? 'light' : 'dark';
    this.#theme.set(next);
    localStorage.setItem(STORAGE_KEY, next);
  }
}
