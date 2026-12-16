import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

/** Body of GET /v1/ping (NutriTrack.Api/Program.cs). */
export interface PingResponse {
  status: string;
  version: string;
}

/**
 * Thin wrapper over the API's /v1/ping. The URL is relative on purpose: in development the dev
 * server proxies /v1 to the API unchanged (proxy.conf.json), so there is no /api prefix and no rewrite.
 */
@Injectable({ providedIn: 'root' })
export class ApiHealthService {
  private readonly http = inject(HttpClient);

  ping(): Observable<PingResponse> {
    return this.http.get<PingResponse>('/v1/ping');
  }
}
