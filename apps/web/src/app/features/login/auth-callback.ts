import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { AuthService } from '../../core/auth/auth-service';

@Component({
  selector: 'app-auth-callback',
  imports: [HlmSpinnerImports, RouterLink],
  host: {
    class: 'flex min-h-dvh flex-col items-center justify-center gap-3 p-4',
  },
  template: `
    @if (_error(); as message) {
      <p class="text-destructive" role="alert">{{ message }}</p>
      <a routerLink="/login" class="underline">Back to sign in</a>
    } @else {
      <hlm-spinner />
      <p>Signing you in…</p>
    }
  `,
  styles: '',
})
export default class AuthCallback implements OnInit {
  readonly #route = inject(ActivatedRoute);
  readonly #router = inject(Router);
  readonly #auth = inject(AuthService);
  protected readonly _error = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    const params = this.#route.snapshot.queryParamMap;
    const error = params.get('error_description') ?? params.get('error');
    const code = params.get('code');
    const state = params.get('state');
    if (error || !code || !state) {
      this._error.set(error ?? 'Missing authorization code.');
      return;
    }
    try {
      await this.#auth.handleCallback(code, state);
      await this.#router.navigateByUrl(this.#auth.consumeReturnUrl(), {
        replaceUrl: true,
      });
    } catch (e) {
      this._error.set(e instanceof Error ? e.message : 'Sign-in failed.');
    }
  }
}
