import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApiHealthService, PingResponse } from './api-health.service';

describe('ApiHealthService', () => {
  let service: ApiHealthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ApiHealthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    // Fails if the service sends any request other than the ones matched below.
    http.verify();
  });

  // The URL is a literal on purpose: /api/v1/ping, /ping or an absolute URL all fail expectOne.
  it('requests the relative /v1/ping and emits the parsed body', () => {
    let received: PingResponse | undefined;
    service.ping().subscribe((body) => (received = body));

    const request = http.expectOne((r) => r.method === 'GET' && r.url === '/v1/ping');
    request.flush({ status: 'ok', version: 'v1' });

    expect(received).toEqual({ status: 'ok', version: 'v1' });
  });

  it('propagates an API error instead of swallowing it', () => {
    let failed = false;
    service.ping().subscribe({ error: () => (failed = true) });

    http.expectOne('/v1/ping').flush('unavailable', { status: 503, statusText: 'Service Unavailable' });

    expect(failed).toBe(true);
  });
});
