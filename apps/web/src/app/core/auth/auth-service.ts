import { HttpClient, HttpParams } from '@angular/common/http';
import { computed, inject, Service, signal } from '@angular/core';
import { lastValueFrom } from 'rxjs';
import { CONFIG } from '../config/config';
import { Role, Session, TokenResponse, UserProfile } from './auth.model';
import { decodeJwt } from './jwt';
import { codeChallenge, randomString } from './pkce';

const PKCE_KEY = 'stockflow-pkce';
const RETURN_URL_KEY = 'stockflow-return-url';
const REFRESH_MARGIN_MS = 30_000;

interface PkceState {
  verifier: string;
  state: string;
}

/**
 * Cognito Authorization Code + PKCE. Tokens live in memory only (never localStorage), so a
 * page reload sends the user back through Cognito, which signs them in silently while its
 * session cookie is valid. sessionStorage holds only the short-lived PKCE verifier and state.
 */
@Service()
export class AuthService {
  readonly #http = inject(HttpClient);
  readonly #config = inject(CONFIG);
  readonly #session = signal<Session | null>(null);
  #refreshing: Promise<boolean> | null = null;

  readonly isAuthenticated = computed(() => this.#session() !== null);

  readonly user = computed<UserProfile | null>(() => {
    const session = this.#session();
    if (!session) {
      return null;
    }
    const claims = decodeJwt(session.idToken);
    const groups = Array.isArray(claims['cognito:groups'])
      ? (claims['cognito:groups'] as string[])
      : [];
    const email = String(claims['email'] ?? '');
    return {
      sub: String(claims['sub'] ?? ''),
      email,
      name: String(claims['name'] ?? email),
      roles: groups.filter((g): g is Role => g === 'Admin' || g === 'Staff'),
    };
  });

  readonly roles = computed<Role[]>(() => this.user()?.roles ?? []);

  hasRole(...allowed: Role[]): boolean {
    return this.roles().some(r => allowed.includes(r));
  }

  /** Remembers where to return after sign-in. */
  setReturnUrl(url: string): void {
    sessionStorage.setItem(RETURN_URL_KEY, url);
  }

  consumeReturnUrl(): string {
    const url = sessionStorage.getItem(RETURN_URL_KEY) ?? '/dashboard';
    sessionStorage.removeItem(RETURN_URL_KEY);
    return url;
  }

  /** Redirects to the Cognito hosted UI. Pass `signup` to open the registration page. */
  async login(options: { signup?: boolean } = {}): Promise<void> {
    const { COGNITO_DOMAIN, COGNITO_CLIENT_ID, COGNITO_REDIRECT_URI } =
      this.#config.values;
    const pkce: PkceState = {
      verifier: randomString(48),
      state: randomString(16),
    };
    sessionStorage.setItem(PKCE_KEY, JSON.stringify(pkce));

    const params = new HttpParams()
      .set('response_type', 'code')
      .set('client_id', COGNITO_CLIENT_ID)
      .set('redirect_uri', COGNITO_REDIRECT_URI)
      .set('scope', 'openid email profile')
      .set('state', pkce.state)
      .set('code_challenge_method', 'S256')
      .set('code_challenge', await codeChallenge(pkce.verifier));
    const path = options.signup ? 'signup' : 'oauth2/authorize';
    window.location.assign(`${COGNITO_DOMAIN}/${path}?${params.toString()}`);
  }

  /**
   * Exchanges the authorization code for tokens.
   * @param code The `code` query parameter from the redirect.
   * @param state The `state` query parameter from the redirect.
   * @throws Error when the state does not match or the token request fails.
   */
  async handleCallback(code: string, state: string): Promise<void> {
    const raw = sessionStorage.getItem(PKCE_KEY);
    sessionStorage.removeItem(PKCE_KEY);
    const pkce = raw ? (JSON.parse(raw) as PkceState) : null;
    if (!pkce || pkce.state !== state) {
      throw new Error('Sign-in state mismatch. Please try again.');
    }
    const body = new HttpParams()
      .set('grant_type', 'authorization_code')
      .set('client_id', this.#config.values.COGNITO_CLIENT_ID)
      .set('code', code)
      .set('redirect_uri', this.#config.values.COGNITO_REDIRECT_URI)
      .set('code_verifier', pkce.verifier);
    this.#setSession(await this.#requestTokens(body), null);
  }

  /**
   * Returns a non-expired access token, refreshing it first when needed.
   * @returns The access token, or null when there is no session.
   */
  async getAccessToken(): Promise<string | null> {
    const session = this.#session();
    if (!session) {
      return null;
    }
    if (session.expiresAt - Date.now() > REFRESH_MARGIN_MS) {
      return session.accessToken;
    }
    return (await this.refresh())
      ? (this.#session()?.accessToken ?? null)
      : null;
  }

  /** Uses the refresh token to get new tokens. Concurrent calls share one request. */
  refresh(): Promise<boolean> {
    this.#refreshing ??= this.#doRefresh().finally(
      () => (this.#refreshing = null),
    );
    return this.#refreshing;
  }

  /** Clears the session and signs out of Cognito. */
  logout(): void {
    this.#session.set(null);
    const { COGNITO_DOMAIN, COGNITO_CLIENT_ID, COGNITO_LOGOUT_URI } =
      this.#config.values;
    const params = new HttpParams()
      .set('client_id', COGNITO_CLIENT_ID)
      .set('logout_uri', COGNITO_LOGOUT_URI);
    window.location.assign(`${COGNITO_DOMAIN}/logout?${params.toString()}`);
  }

  /** Drops the local session without redirecting (for example after a 401). */
  clearSession(): void {
    this.#session.set(null);
  }

  async #doRefresh(): Promise<boolean> {
    const current = this.#session();
    if (!current?.refreshToken) {
      this.clearSession();
      return false;
    }
    try {
      const body = new HttpParams()
        .set('grant_type', 'refresh_token')
        .set('client_id', this.#config.values.COGNITO_CLIENT_ID)
        .set('refresh_token', current.refreshToken);
      this.#setSession(await this.#requestTokens(body), current.refreshToken);
      return true;
    } catch {
      this.clearSession();
      return false;
    }
  }

  #requestTokens(body: HttpParams): Promise<TokenResponse> {
    return lastValueFrom(
      this.#http.post<TokenResponse>(
        `${this.#config.values.COGNITO_DOMAIN}/oauth2/token`,
        body.toString(),
        {
          headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
        },
      ),
    );
  }

  #setSession(
    tokens: TokenResponse,
    previousRefreshToken: string | null,
  ): void {
    this.#session.set({
      accessToken: tokens.access_token,
      idToken: tokens.id_token,
      refreshToken: tokens.refresh_token ?? previousRefreshToken ?? '',
      expiresAt: Date.now() + tokens.expires_in * 1000,
    });
  }
}
