import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ApiResponse } from './models';
import { PracticeAnswerDto, PracticeOptionsDto, PracticeSessionDto, StartPracticeRequest } from './practice-models';
import { ReviewRating } from './study-models';

/**
 * Révision à la demande de l'apprenant connecté. La correction d'une réponse tapée passe par
 * `StudyApi.check`. Un refus devient une {@link ApiError}.
 */
@Injectable({ providedIn: 'root' })
export class PracticeApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/practice`;

  options(): Observable<PracticeOptionsDto> {
    return this.unwrap(this.http.get<ApiResponse<PracticeOptionsDto>>(`${this.base}/options`));
  }

  start(request: StartPracticeRequest): Observable<PracticeSessionDto> {
    return this.unwrap(this.http.post<ApiResponse<PracticeSessionDto>>(`${this.base}/sessions`, request));
  }

  answer(cardId: string, rating: ReviewRating, reps: number, durationMs: number | null): Observable<PracticeAnswerDto> {
    return this.unwrap(
      this.http.post<ApiResponse<PracticeAnswerDto>>(`${this.base}/cards/${cardId}/answer`, { rating, reps, duration_ms: durationMs }),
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
