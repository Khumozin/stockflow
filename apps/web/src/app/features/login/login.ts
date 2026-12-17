import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmCardImports } from '@stockflow/helm/card';
import { AuthService } from '../../core/auth/auth-service';

@Component({
  selector: 'app-login',
  imports: [HlmButtonImports, HlmCardImports],
  host: { class: 'flex min-h-dvh items-center justify-center p-4' },
  template: `
    <section hlmCard class="w-full max-w-sm">
      <div hlmCardHeader>
        <h1 hlmCardTitle>StockFlow</h1>
        <p hlmCardDescription>
          Sign in to manage inventory and supplier payments.
        </p>
      </div>
      <div hlmCardContent class="flex flex-col gap-2">
        <button hlmBtn (click)="_auth.login()">Sign in</button>
        <button
          hlmBtn
          variant="outline"
          (click)="_auth.login({ signup: true })">
          Create an account
        </button>
      </div>
    </section>
  `,
  styles: '',
})
export default class Login {
  protected readonly _auth = inject(AuthService);

  constructor() {
    if (this._auth.isAuthenticated()) {
      void inject(Router).navigateByUrl(this._auth.consumeReturnUrl());
    }
  }
}
