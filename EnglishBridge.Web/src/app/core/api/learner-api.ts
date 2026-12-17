import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { CatalogDomainDto, CefrLevel, ItemDto, LessonDto } from './content-models';
import { ApiResponse } from './models';

/** Lecture du contenu validé, côté apprenant. Un refus de l'API devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class LearnerApi {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  catalog(): Observable<CatalogDomainDto[]> {
    return this.unwrap(this.http.get<ApiResponse<CatalogDomainDto[]>>(`${this.base}/domains`));
  }

  themeItems(themeId: string, level: CefrLevel | null = null): Observable<ItemDto[]> {
    return this.unwrap(this.http.get<ApiResponse<ItemDto[]>>(`${this.base}/themes/${themeId}/items`, { params: levelParams(level) }));
  }

  themeLessons(themeId: string, level: CefrLevel | null = null): Observable<LessonDto[]> {
    return this.unwrap(this.http.get<ApiResponse<LessonDto[]>>(`${this.base}/themes/${themeId}/lessons`, { params: levelParams(level) }));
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

function levelParams(level: CefrLevel | null): HttpParams {
  return level ? new HttpParams().set('level', level) : new HttpParams();
}
