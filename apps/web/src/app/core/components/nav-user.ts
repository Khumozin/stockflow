import { Component, inject } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideLogOut } from '@ng-icons/lucide';
import { HlmButtonImports } from '@stockflow/helm/button';
import { AuthService } from '../auth/auth-service';

@Component({
  selector: 'app-nav-user',
  imports: [NgIcon, HlmButtonImports],
  providers: [provideIcons({ lucideLogOut })],
  host: { class: 'flex items-center justify-between gap-2 p-2' },
  template: `
    <div class="min-w-0 text-sm">
      <p class="truncate font-medium">{{ _auth.user()?.name }}</p>
      <p class="text-muted-foreground truncate text-xs">
        {{ _auth.roles().join(', ') }}
      </p>
    </div>
    <button
      hlmBtn
      variant="ghost"
      size="icon"
      aria-label="Sign out"
      (click)="_auth.logout()">
      <ng-icon hlm name="lucideLogOut" size="sm" />
    </button>
  `,
  styles: '',
})
export class NavUser {
  protected readonly _auth = inject(AuthService);
}
