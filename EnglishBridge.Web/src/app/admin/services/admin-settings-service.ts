import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../../core/api/api-error';
import { ApiResponse } from '../../core/api/models';

/** Valeurs des réglages de la plateforme (spec reglages-plateforme). */
export interface PlatformLimits {
  new_items_per_day: number;
  max_reviews_per_day: number;
  default_accent: 'en-GB' | 'en-US';
  daily_corrections: number;
  daily_conversation_messages: number;
}

/** Réglages de la plateforme (specs acces-ia et reglages-plateforme). */
export interface PlatformSettingsDto {
  ai_access_enabled: boolean;
  updated_at: string | null;
  limits: PlatformLimits;
  /** Valeurs de la configuration du serveur. */
  defaults: PlatformLimits;
}

/** Routes `/api/admin/settings`. Un refus de l'API devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class AdminSettingsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin/settings`;

  get(): Observable<PlatformSettingsDto> {
    return unwrap(this.http.get<ApiResponse<PlatformSettingsDto>>(this.base));
  }

  saveLimits(limits: PlatformLimits): Observable<PlatformSettingsDto> {
    return unwrap(this.http.put<ApiResponse<PlatformSettingsDto>>(`${this.base}/limits`, limits));
  }

  setAiAccess(enabled: boolean): Observable<PlatformSettingsDto> {
    return unwrap(this.http.put<ApiResponse<PlatformSettingsDto>>(`${this.base}/ai-access`, { enabled }));
  }
}

function unwrap<T>(request: Observable<ApiResponse<T>>): Observable<T> {
  return request.pipe(
    map((response) => response.data as T),
    catchError((error: unknown) => throwError(() => ApiError.from(error))),
  );
}
