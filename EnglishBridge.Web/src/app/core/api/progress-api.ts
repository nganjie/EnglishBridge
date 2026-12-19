import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { PaginatedResponse } from './content-models';
import { WeeklyChallengesDto } from './challenge-models';
import { ApiResponse } from './models';
import { DashboardDto, DomainProgressDto, ProgressSummaryDto, TestHistoryEntryDto, WeakItemDto } from './progress-models';

/**
 * Tableau de bord de l'apprenant connecté. Le fuseau du navigateur accompagne les lectures qui comptent
 * des jours. Un refus devient une {@link ApiError}.
 */
@Injectable({ providedIn: 'root' })
export class ProgressApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/progress`;

  dashboard(): Observable<DashboardDto> {
    return this.unwrap(this.http.get<ApiResponse<DashboardDto>>(`${this.base}/dashboard`, { params: zone() }));
  }

  summary(): Observable<ProgressSummaryDto> {
    return this.unwrap(this.http.get<ApiResponse<ProgressSummaryDto>>(`${this.base}/summary`, { params: zone() }));
  }

  domains(): Observable<DomainProgressDto[]> {
    return this.unwrap(this.http.get<ApiResponse<DomainProgressDto[]>>(`${this.base}/domains`));
  }

  weakItems(): Observable<WeakItemDto[]> {
    return this.unwrap(this.http.get<ApiResponse<WeakItemDto[]>>(`${this.base}/weak-items`, { params: zone() }));
  }

  /** Défis de la semaine en cours, dans le fuseau du navigateur (spec defis-hebdomadaires). */
  challenges(): Observable<WeeklyChallengesDto> {
    return this.unwrap(this.http.get<ApiResponse<WeeklyChallengesDto>>(`${environment.apiBaseUrl}/challenges`, { params: zone() }));
  }

  testHistory(offset: number, limit: number): Observable<PaginatedResponse<TestHistoryEntryDto>> {
    const params = new HttpParams().set('offset', offset).set('limit', limit);
    return this.unwrap(this.http.get<ApiResponse<PaginatedResponse<TestHistoryEntryDto>>>(`${environment.apiBaseUrl}/tests/history`, { params }));
  }

  private unwrap<T>(request: Observable<ApiResponse<T>>): Observable<T> {
    return request.pipe(
      map((response) => {
        if (!response.success || response.data == null) {
          throw new ApiError(response.error_code ?? 'server.unexpected', 200);
        }

        return response.data;
      }),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }
}

function zone(): HttpParams {
  const tz = Intl.DateTimeFormat().resolvedOptions().timeZone;
  return tz ? new HttpParams().set('tz', tz) : new HttpParams();
}
