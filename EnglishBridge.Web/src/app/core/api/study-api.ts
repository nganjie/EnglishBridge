import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { CefrLevel } from './content-models';
import { ApiResponse } from './models';
import { CheckAnswerDto, LearningFocusDto, ReviewRating, StudySessionDto, ThemeProgressDto } from './study-models';

/**
 * Révision de l'apprenant connecté. Le fuseau horaire du navigateur accompagne chaque appel de session :
 * l'API compte « aujourd'hui » dans ce fuseau. Un refus devient une {@link ApiError}.
 */
@Injectable({ providedIn: 'root' })
export class StudyApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/study`;

  session(): Observable<StudySessionDto> {
    return this.unwrap(this.http.get<ApiResponse<StudySessionDto>>(`${this.base}/session`, { params: zone() }));
  }

  /** Présentation vue : crée les cartes de l'élément et renvoie l'étape suivante. */
  /** Marque un mini-cours comme vu et renvoie la session. */
  lessonSeen(lessonId: string): Observable<StudySessionDto> {
    return this.unwrap(this.http.post<ApiResponse<StudySessionDto>>(`${this.base}/lessons/${lessonId}/seen`, null, { params: zone() }));
  }

  seen(itemId: string): Observable<StudySessionDto> {
    return this.unwrap(this.http.post<ApiResponse<StudySessionDto>>(`${this.base}/items/${itemId}/seen`, null, { params: zone() }));
  }

  answer(cardId: string, rating: ReviewRating, reps: number, durationMs: number | null): Observable<StudySessionDto> {
    return this.unwrap(
      this.http.post<ApiResponse<StudySessionDto>>(
        `${this.base}/cards/${cardId}/answer`,
        { rating, reps, duration_ms: durationMs },
        { params: zone() },
      ),
    );
  }

  /** Corrige la réponse tapée d'une carte « produire », sans rien enregistrer. */
  /** Vérifie une réponse ; une carte « dire » envoie aussi les autres transcriptions entendues. */
  check(cardId: string, answer: string, alternatives: string[] = []): Observable<CheckAnswerDto> {
    const body = alternatives.length > 0 ? { answer, alternatives } : { answer };
    return this.unwrap(this.http.post<ApiResponse<CheckAnswerDto>>(`${this.base}/cards/${cardId}/check`, body));
  }

  setFocus(themeId: string, level: CefrLevel): Observable<LearningFocusDto> {
    return this.unwrap(this.http.put<ApiResponse<LearningFocusDto>>(`${this.base}/focus`, { theme_id: themeId, level }));
  }

  themeProgress(themeId: string): Observable<ThemeProgressDto> {
    return this.unwrap(this.http.get<ApiResponse<ThemeProgressDto>>(`${environment.apiBaseUrl}/themes/${themeId}/progress`));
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
