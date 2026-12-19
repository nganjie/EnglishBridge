import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { CefrLevel } from './content-models';
import { ResourceDto, ResourceSummaryDto, SaveWordRequest, SavedWordDto } from './immersion-models';
import { ApiResponse } from './models';

/** Immersion de l'apprenant : ressources validées et mots gardés (spec immersion). Un refus devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class ImmersionApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/immersion`;

  resources(level: CefrLevel | null): Observable<ResourceSummaryDto[]> {
    const params = level ? new HttpParams().set('level', level) : undefined;
    return this.unwrap(this.http.get<ApiResponse<ResourceSummaryDto[]>>(`${this.base}/resources`, { params }));
  }

  resource(id: string): Observable<ResourceDto> {
    return this.unwrap(this.http.get<ApiResponse<ResourceDto>>(`${this.base}/resources/${id}`));
  }

  words(): Observable<SavedWordDto[]> {
    return this.unwrap(this.http.get<ApiResponse<SavedWordDto[]>>(`${this.base}/words`));
  }

  /** Garde le mot ; s'il correspond à un élément, ses cartes arrivent dans les révisions. */
  saveWord(request: SaveWordRequest): Observable<SavedWordDto> {
    return this.unwrap(this.http.post<ApiResponse<SavedWordDto>>(`${this.base}/words`, request));
  }

  deleteWord(id: string): Observable<void> {
    return this.http.delete<ApiResponse>(`${this.base}/words/${id}`).pipe(
      map((response) => {
        if (!response.success) {
          throw new ApiError(response.error_code ?? 'server.unexpected', 200);
        }
      }),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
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
