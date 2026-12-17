import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, HealthDto } from './models';

export type ApiHealth = 'up' | 'down';

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  /** « up » si l'API répond et joint la base ; « down » sinon (API arrêtée, base injoignable). */
  check(): Observable<ApiHealth> {
    return this.http.get<ApiResponse<HealthDto>>(`${environment.apiBaseUrl}/health`).pipe(
      map((response): ApiHealth => (response.success && response.data?.database ? 'up' : 'down')),
      catchError((_: HttpErrorResponse) => of<ApiHealth>('down')),
    );
  }
}
