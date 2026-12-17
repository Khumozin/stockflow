import { Component, inject } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideMoon, lucideSun } from '@ng-icons/lucide';
import { HlmButtonImports } from '@stockflow/helm/button';
import { ThemeService } from '../services/theme-service';

@Component({
  selector: 'app-theme-toggle',
  imports: [NgIcon, HlmButtonImports],
  providers: [provideIcons({ lucideMoon, lucideSun })],
  template: `
    <button
      hlmBtn
      variant="ghost"
      size="icon"
      aria-label="Toggle theme"
      (click)="_theme.toggle()">
      <ng-icon
        hlm
        [name]="_theme.theme() === 'dark' ? 'lucideSun' : 'lucideMoon'"
        size="sm" />
    </button>
  `,
  styles: '',
})
export class ThemeToggle {
  protected readonly _theme = inject(ThemeService);
}
