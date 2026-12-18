import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { CefrLevel } from './content-models';
import { ApiResponse } from './models';
import { StudySessionDto } from './study-models';
import {
  AnswerQuestionDto,
  LessonExerciseDto,
  PlacementDto,
  QuestionResult,
  TestAttemptDto,
  TestsOverviewDto,
  ThemeTestStatusDto,
} from './test-models';

/**
 * Tests de fin de thème, mini-quiz du jour et exercices des mini-cours, pour l'apprenant connecté.
 * Un refus devient une {@link ApiError}.
 */
@Injectable({ providedIn: 'root' })
export class TestApi {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  themeStatus(themeId: string, level: CefrLevel): Observable<ThemeTestStatusDto> {
    return this.unwrap(
      this.http.get<ApiResponse<ThemeTestStatusDto>>(`${this.base}/themes/${themeId}/test`, { params: new HttpParams().set('level', level) }),
    );
  }

  /** Démarre le test, ou reprend le passage en cours. */
  startThemeTest(themeId: string, level: CefrLevel): Observable<TestAttemptDto> {
    return this.unwrap(this.http.post<ApiResponse<TestAttemptDto>>(`${this.base}/themes/${themeId}/test`, { level }));
  }

  attempt(id: string): Observable<TestAttemptDto> {
    return this.unwrap(this.http.get<ApiResponse<TestAttemptDto>>(`${this.base}/tests/${id}`));
  }

  answer(id: string, index: number, answer: string | null): Observable<AnswerQuestionDto> {
    return this.unwrap(this.http.put<ApiResponse<AnswerQuestionDto>>(`${this.base}/tests/${id}/answers/${index}`, { answer }));
  }

  finish(id: string): Observable<TestAttemptDto> {
    return this.unwrap(this.http.post<ApiResponse<TestAttemptDto>>(`${this.base}/tests/${id}/finish`, null));
  }

  /** Page « Tests » : positionnement et état de chaque niveau. */
  overview(): Observable<TestsOverviewDto> {
    return this.unwrap(this.http.get<ApiResponse<TestsOverviewDto>>(`${this.base}/tests/overview`));
  }

  placement(): Observable<PlacementDto> {
    return this.unwrap(this.http.get<ApiResponse<PlacementDto>>(`${this.base}/placement`));
  }

  /** Reprend le palier en cours ou commence le suivant ; avec `restart`, recommence une série à zéro. */
  startPlacement(restart = false): Observable<PlacementDto> {
    return this.unwrap(this.http.post<ApiResponse<PlacementDto>>(`${this.base}/placement`, { restart }));
  }

  /** Démarre le test de niveau, ou reprend le passage en cours. */
  startLevelTest(level: CefrLevel): Observable<TestAttemptDto> {
    return this.unwrap(this.http.post<ApiResponse<TestAttemptDto>>(`${this.base}/levels/${level}/test`, null));
  }

  startQuiz(): Observable<TestAttemptDto> {
    return this.unwrap(this.http.post<ApiResponse<TestAttemptDto>>(`${this.base}/study/quiz`, null, { params: zone() }));
  }

  /** Passe le mini-quiz du jour et renvoie la session. */
  skipQuiz(): Observable<StudySessionDto> {
    return this.unwrap(this.http.post<ApiResponse<StudySessionDto>>(`${this.base}/study/quiz/skip`, null, { params: zone() }));
  }

  lessonExercises(lessonId: string): Observable<LessonExerciseDto[]> {
    return this.unwrap(this.http.get<ApiResponse<LessonExerciseDto[]>>(`${this.base}/lessons/${lessonId}/exercises`));
  }

  /** Corrige une réponse à un exercice de mini-cours, sans rien enregistrer. */
  checkExercise(exerciseId: string, answer: string): Observable<QuestionResult> {
    return this.unwrap(this.http.post<ApiResponse<QuestionResult>>(`${this.base}/exercises/${exerciseId}/check`, { answer }));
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
