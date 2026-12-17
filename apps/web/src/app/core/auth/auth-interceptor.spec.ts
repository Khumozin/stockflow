import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CONFIG } from '../config/config';
import { authInterceptor } from './auth-interceptor';
import { AuthService } from './auth-service';

const BFF = 'https://stockflow.test/api';
const getAccessToken = vi.fn<() => Promise<string | null>>();
const clearSession = vi.fn();

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    getAccessToken.mockReset();
    clearSession.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: CONFIG, useValue: { values: { APP_BFF_API_URL: BFF } } },
        { provide: AuthService, useValue: { getAccessToken, clearSession } },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should attach the bearer token to BFF requests', async () => {
    getAccessToken.mockResolvedValue('token-123');
    http.get(`${BFF}/products`).subscribe();
    await vi.waitFor(() => httpMock.expectOne(`${BFF}/products`));
  });

  it('should not attach a token to requests outside the BFF', () => {
    http.get('https://example.com/data').subscribe();
    const req = httpMock.expectOne('https://example.com/data');
    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(getAccessToken).not.toHaveBeenCalled();
  });

  it('should clear the session and go to /login on a 401 response', async () => {
    getAccessToken.mockResolvedValue('token-123');
    const navigate = vi
      .spyOn(TestBed.inject(Router), 'navigate')
      .mockResolvedValue(true);
    http.get(`${BFF}/products`).subscribe({ error: () => undefined });
    const req = await vi.waitFor(() => httpMock.expectOne(`${BFF}/products`));
    expect(req.request.headers.get('Authorization')).toBe('Bearer token-123');
    req.flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(clearSession).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
