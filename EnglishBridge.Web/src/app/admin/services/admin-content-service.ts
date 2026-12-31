import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../../core/api/api-error';
import {
  AuditLogEntryDto,
  AuditLogQuery,
  CefrLevel,
  DomainTreeDto,
  ExerciseDto,
  ExerciseQuery,
  ImportReport,
  ItemDto,
  ItemQuery,
  LessonDto,
  PaginatedResponse,
  ReviewCountDto,
  ReviewEntryDto,
  ReviewQuery,
  ReviewReport,
  ReviewSelection,
  ValidateAllReport,
  SaveExerciseRequest,
  SaveItemRequest,
  SaveLessonRequest,
  ThemeDto,
} from '../../core/api/content-models';
import { ApiResponse } from '../../core/api/models';

/** Appels de l'administration du contenu. Un refus de l'API devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class AdminContentService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin`;

  getTree(): Observable<DomainTreeDto[]> {
    return this.unwrap(this.http.get<ApiResponse<DomainTreeDto[]>>(`${this.base}/domains`));
  }

  createDomain(name: string): Observable<DomainTreeDto> {
    return this.unwrap(this.http.post<ApiResponse<DomainTreeDto>>(`${this.base}/domains`, { name }));
  }

  updateDomain(domain: Pick<DomainTreeDto, 'id' | 'name' | 'is_active' | 'version'>): Observable<DomainTreeDto> {
    const { id, ...body } = domain;
    return this.unwrap(this.http.put<ApiResponse<DomainTreeDto>>(`${this.base}/domains/${id}`, body));
  }

  deleteDomain(id: string): Observable<void> {
    return this.done(this.http.delete<ApiResponse>(`${this.base}/domains/${id}`));
  }

  reorderDomains(ids: string[]): Observable<void> {
    return this.done(this.http.put<ApiResponse>(`${this.base}/domains/order`, { ids }));
  }

  reorderThemes(domainId: string, ids: string[]): Observable<void> {
    return this.done(this.http.put<ApiResponse>(`${this.base}/domains/${domainId}/themes/order`, { ids }));
  }

  createTheme(domainId: string, name: string, description: string | null = null): Observable<ThemeDto> {
    return this.unwrap(this.http.post<ApiResponse<ThemeDto>>(`${this.base}/themes`, { domain_id: domainId, name, description }));
  }

  updateTheme(theme: Pick<ThemeDto, 'id' | 'domain_id' | 'name' | 'description' | 'is_active' | 'version'>): Observable<ThemeDto> {
    const { id, ...body } = theme;
    return this.unwrap(this.http.put<ApiResponse<ThemeDto>>(`${this.base}/themes/${id}`, body));
  }

  deleteTheme(id: string): Observable<void> {
    return this.done(this.http.delete<ApiResponse>(`${this.base}/themes/${id}`));
  }

  listItems(query: ItemQuery): Observable<PaginatedResponse<ItemDto>> {
    return this.unwrap(this.http.get<ApiResponse<PaginatedResponse<ItemDto>>>(`${this.base}/items`, { params: toParams(query) }));
  }

  getItem(id: string): Observable<ItemDto> {
    return this.unwrap(this.http.get<ApiResponse<ItemDto>>(`${this.base}/items/${id}`));
  }

  createItem(request: SaveItemRequest): Observable<ItemDto> {
    return this.unwrap(this.http.post<ApiResponse<ItemDto>>(`${this.base}/items`, request));
  }

  updateItem(id: string, request: SaveItemRequest): Observable<ItemDto> {
    return this.unwrap(this.http.put<ApiResponse<ItemDto>>(`${this.base}/items/${id}`, request));
  }

  deleteItem(id: string): Observable<void> {
    return this.done(this.http.delete<ApiResponse>(`${this.base}/items/${id}`));
  }

  listLessons(themeId: string, level: CefrLevel | null): Observable<LessonDto[]> {
    return this.unwrap(
      this.http.get<ApiResponse<LessonDto[]>>(`${this.base}/lessons`, { params: toParams({ theme_id: themeId, level }) }),
    );
  }

  createLesson(request: SaveLessonRequest): Observable<LessonDto> {
    return this.unwrap(this.http.post<ApiResponse<LessonDto>>(`${this.base}/lessons`, request));
  }

  updateLesson(id: string, request: SaveLessonRequest): Observable<LessonDto> {
    return this.unwrap(this.http.put<ApiResponse<LessonDto>>(`${this.base}/lessons/${id}`, request));
  }

  getLesson(id: string): Observable<LessonDto> {
    return this.unwrap(this.http.get<ApiResponse<LessonDto>>(`${this.base}/lessons/${id}`));
  }

  deleteLesson(id: string): Observable<void> {
    return this.done(this.http.delete<ApiResponse>(`${this.base}/lessons/${id}`));
  }

  listExercises(query: ExerciseQuery): Observable<ExerciseDto[]> {
    return this.unwrap(this.http.get<ApiResponse<ExerciseDto[]>>(`${this.base}/exercises`, { params: toParams(query) }));
  }

  getExercise(id: string): Observable<ExerciseDto> {
    return this.unwrap(this.http.get<ApiResponse<ExerciseDto>>(`${this.base}/exercises/${id}`));
  }

  createExercise(request: SaveExerciseRequest): Observable<ExerciseDto> {
    return this.unwrap(this.http.post<ApiResponse<ExerciseDto>>(`${this.base}/exercises`, request));
  }

  updateExercise(id: string, request: SaveExerciseRequest): Observable<ExerciseDto> {
    return this.unwrap(this.http.put<ApiResponse<ExerciseDto>>(`${this.base}/exercises/${id}`, request));
  }

  deleteExercise(id: string): Observable<void> {
    return this.done(this.http.delete<ApiResponse>(`${this.base}/exercises/${id}`));
  }

  /** Tout le contenu validé, au format de l'import (spec export, EX1). */
  exportContent(): Observable<unknown> {
    return this.unwrap(this.http.get<ApiResponse<unknown>>(`${this.base}/export`));
  }

  /** En cas d'erreurs de validation, l'{@link ApiError} porte le rapport dans `data`. */
  importContent(document: unknown, dryRun: boolean): Observable<ImportReport> {
    return this.unwrap(
      this.http.post<ApiResponse<ImportReport>>(`${this.base}/import`, document, { params: toParams({ dry_run: dryRun }) }),
    );
  }

  /** Annule une action du journal (la dernière sur son contenu). */
  undoAuditEntry(id: string): Observable<void> {
    return this.done(this.http.post<ApiResponse>(`${this.base}/audit-log/${id}/undo`, null));
  }

  listAuditLog(query: AuditLogQuery): Observable<PaginatedResponse<AuditLogEntryDto>> {
    return this.unwrap(
      this.http.get<ApiResponse<PaginatedResponse<AuditLogEntryDto>>>(`${this.base}/audit-log`, { params: toParams(query) }),
    );
  }

  listReview(query: ReviewQuery): Observable<PaginatedResponse<ReviewEntryDto>> {
    return this.unwrap(
      this.http.get<ApiResponse<PaginatedResponse<ReviewEntryDto>>>(`${this.base}/review`, { params: toParams(query) }),
    );
  }

  countReview(): Observable<ReviewCountDto> {
    return this.unwrap(this.http.get<ApiResponse<ReviewCountDto>>(`${this.base}/review/count`));
  }

  /** Valide tout le contenu « à vérifier » qui répond aux filtres (nature, thème, niveau, type). */
  validateAll(query: ReviewQuery): Observable<ValidateAllReport> {
    const filters = { kind: query.kind, theme_id: query.theme_id, level: query.level, type: query.type };
    return this.unwrap(this.http.post<ApiResponse<ValidateAllReport>>(`${this.base}/review/validate-all`, null, { params: toParams(filters) }));
  }

  validate(selection: ReviewSelection): Observable<ReviewReport> {
    return this.unwrap(this.http.post<ApiResponse<ReviewReport>>(`${this.base}/review/validate`, selection));
  }

  reject(selection: ReviewSelection): Observable<ReviewReport> {
    return this.unwrap(this.http.post<ApiResponse<ReviewReport>>(`${this.base}/review/reject`, selection));
  }

  /** Envoie une image (JPEG, PNG, WebP, GIF, 5 Mo au plus) ; renvoie son adresse, à mettre dans `image_url`. */
  uploadImage(file: File): Observable<string> {
    const form = new FormData();
    form.append('file', file);
    return this.unwrap(this.http.post<ApiResponse<{ url: string }>>(`${this.base}/media`, form)).pipe(map((media) => media.url));
  }

  private unwrap<T>(request: Observable<ApiResponse<T>>): Observable<T> {
    return request.pipe(
      map((response) => response.data as T),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }

  private done(request: Observable<ApiResponse>): Observable<void> {
    return request.pipe(
      map(() => undefined),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }
}

/** Paramètres de requête : valeurs vides omises. */
function toParams(values: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(values)) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }

  return params;
}
