import { HttpBackend, HttpClient } from '@angular/common/http';
import { inject, InjectionToken, Provider, Service } from '@angular/core';
import { lastValueFrom } from 'rxjs';

export interface AppConfig {
  APP_BFF_API_URL: string;
  COGNITO_DOMAIN: string;
  COGNITO_CLIENT_ID: string;
  COGNITO_REDIRECT_URI: string;
  COGNITO_LOGOUT_URI: string;
}

export interface ConfigToken {
  readonly values: AppConfig;
  load(): Promise<void>;
}

const REQUIRED_KEYS: readonly (keyof AppConfig)[] = [
  'APP_BFF_API_URL',
  'COGNITO_DOMAIN',
  'COGNITO_CLIENT_ID',
  'COGNITO_REDIRECT_URI',
  'COGNITO_LOGOUT_URI',
];

@Service({ autoProvided: false })
export class ConfigService implements ConfigToken {
  // Bypasses interceptors: they read this config, which does not exist yet while it loads.
  readonly #http = new HttpClient(inject(HttpBackend));
  #values: AppConfig | null = null;

  get values(): AppConfig {
    if (!this.#values) {
      throw new Error('Config accessed before it was loaded.');
    }
    return this.#values;
  }

  /**
   * Loads `config.json` once at startup.
   * @returns Resolves when the config is loaded and validated.
   * @throws Error when the file cannot be read or a required key is missing.
   */
  async load(): Promise<void> {
    const raw = await lastValueFrom(
      this.#http.get<Partial<AppConfig>>('config.json'),
    );
    const missing = REQUIRED_KEYS.filter(
      key => raw[key] === undefined || raw[key] === null,
    );
    if (missing.length > 0) {
      throw new Error(
        `config.json is missing required keys: ${missing.join(', ')}`,
      );
    }
    this.#values = raw as AppConfig;
  }
}

export const CONFIG = new InjectionToken<ConfigToken>('CONFIG');

export function provideConfig(): Provider {
  return { provide: CONFIG, useClass: ConfigService };
}
