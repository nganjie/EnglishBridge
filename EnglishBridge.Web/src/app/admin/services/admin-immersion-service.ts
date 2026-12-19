import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../../core/api/api-error';
import { CefrLevel, ContentSource, ContentStatus } from '../../core/api/content-models';
import { ResourceDto, ResourceKind } from '../../core/api/immersion-models';
import { ApiResponse } from '../../core/api/models';

/** Ressource vue par l'administrateur : statut et origine en plus. */
export interface AdminResourceDto extends ResourceDto {
  status: ContentStatus;
  source: ContentSource;
  updated_at: string;
}

export interface SaveResourceRequest {
  theme_id: string;
  level: CefrLevel;
  kind: ResourceKind;
  title: string;
  url: string | null;
  source_name: string | null;
  summary: string;
  text: string | null;
  duration_minutes: number | null;
  version?: number;
}

/** Routes `/api/admin/immersion/resources` (spec sources-immersion-admin). */
@Injectable({ providedIn: 'root' })
export class AdminImmersionService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin/immersion/resources`;

  list(themeId: string, level: CefrLevel | null): Observable<AdminResourceDto[]> {
    let params = new HttpParams().set('theme_id', themeId);
    if (level) {
      params = params.set('level', level);
    }

    return unwrap(this.http.get<ApiResponse<AdminResourceDto[]>>(this.base, { params }));
  }

  create(request: SaveResourceRequest): Observable<AdminResourceDto> {
    return unwrap(this.http.post<ApiResponse<AdminResourceDto>>(this.base, request));
  }

  update(id: string, request: SaveResourceRequest): Observable<AdminResourceDto> {
    return unwrap(this.http.put<ApiResponse<AdminResourceDto>>(`${this.base}/${id}`, request));
  }

  delete(id: string): Observable<void> {
    return unwrap(this.http.delete<ApiResponse>(`${this.base}/${id}`)).pipe(map(() => undefined));
  }
}

function unwrap<T>(request: Observable<ApiResponse<T>>): Observable<T> {
  return request.pipe(
    map((response) => response.data as T),
    catchError((error: unknown) => throwError(() => ApiError.from(error))),
  );
}
