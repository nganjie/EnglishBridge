import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { LearnerMistakesDto } from './mistake-models';
import { ApiResponse } from './models';

/** Pièges de l'apprenant connecté : ses erreurs relevées par l'IA (spec faux-amis). Un refus devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class MistakeApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/mistakes`;

  list(): Observable<LearnerMistakesDto> {
    return this.http.get<ApiResponse<LearnerMistakesDto>>(this.base).pipe(
      map((response) => {
        if (!response.success || response.data == null) {
          throw new ApiError(response.error_code ?? 'server.unexpected', 200);
        }

        return response.data;
      }),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }

  /** « Compris » : retire le piège ; il revient s'il est refait. */
  dismiss(id: string): Observable<void> {
    return this.http.delete<ApiResponse>(`${this.base}/${id}`).pipe(
      map((response) => {
        if (!response.success) {
          throw new ApiError(response.error_code ?? 'server.unexpected', 200);
        }
      }),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }
}
