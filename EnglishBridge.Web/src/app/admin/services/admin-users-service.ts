import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../../core/api/api-error';
import { PaginatedResponse } from '../../core/api/content-models';
import { ApiResponse } from '../../core/api/models';
import { UserSummaryDto } from '../../core/auth/account-models';

export interface UserQuery {
  q?: string | null;
  offset: number;
  limit: number;
}

/** Comptes vus depuis l'administration (`/api/admin/users`). */
@Injectable({ providedIn: 'root' })
export class AdminUsersService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin/users`;

  list(query: UserQuery): Observable<PaginatedResponse<UserSummaryDto>> {
    let params = new HttpParams().set('offset', query.offset).set('limit', query.limit);
    if (query.q) {
      params = params.set('q', query.q);
    }

    return unwrap(this.http.get<ApiResponse<PaginatedResponse<UserSummaryDto>>>(this.base, { params }));
  }

  setAdmin(id: string, isAdmin: boolean): Observable<UserSummaryDto> {
    return unwrap(this.http.put<ApiResponse<UserSummaryDto>>(`${this.base}/${id}/admin`, { is_admin: isAdmin }));
  }

  setDisabled(id: string, isDisabled: boolean): Observable<UserSummaryDto> {
    return unwrap(this.http.put<ApiResponse<UserSummaryDto>>(`${this.base}/${id}/disabled`, { is_disabled: isDisabled }));
  }

  resetPassword(id: string): Observable<string> {
    return unwrap(this.http.post<ApiResponse<{ temporary_password: string }>>(`${this.base}/${id}/reset-password`, null)).pipe(
      map((data) => data.temporary_password),
    );
  }
}

function unwrap<T>(request: Observable<ApiResponse<T>>): Observable<T> {
  return request.pipe(
    map((response) => response.data as T),
    catchError((error: unknown) => throwError(() => ApiError.from(error))),
  );
}
