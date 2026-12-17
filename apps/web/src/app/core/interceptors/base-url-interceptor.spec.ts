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
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { CONFIG } from '../config/config';
import { baseUrlInterceptor } from './base-url-interceptor';

describe('baseUrlInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(withInterceptors([baseUrlInterceptor])),
        provideHttpClientTesting(),
        {
          provide: CONFIG,
          useValue: { values: { APP_BFF_API_URL: 'http://bff/api/' } },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should prefix relative paths with the BFF base url', () => {
    http.get('/products').subscribe();
    httpMock.expectOne('http://bff/api/products');
  });

  it('should leave absolute urls untouched', () => {
    http.get('https://cognito.example/oauth2/token').subscribe();
    httpMock.expectOne('https://cognito.example/oauth2/token');
  });

  it('should leave asset paths without a leading slash untouched', () => {
    http.get('config.json').subscribe();
    expect(httpMock.expectOne('config.json').request.url).toBe('config.json');
  });
});
