import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ConversationDto, ConversationOptionsDto, ConversationSummaryDto } from './conversation-models';
import { ApiResponse } from './models';

/** Conversations de l'apprenant connecté avec l'IA (spec conversations-ia). Un refus devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class ConversationApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/conversations`;

  options(): Observable<ConversationOptionsDto> {
    return this.unwrap(this.http.get<ApiResponse<ConversationOptionsDto>>(`${this.base}/options`));
  }

  history(): Observable<ConversationSummaryDto[]> {
    return this.unwrap(this.http.get<ApiResponse<ConversationSummaryDto[]>>(this.base));
  }

  start(scenarioId: string): Observable<ConversationDto> {
    return this.unwrap(this.http.post<ApiResponse<ConversationDto>>(this.base, { scenario_id: scenarioId }));
  }

  get(id: string): Observable<ConversationDto> {
    return this.unwrap(this.http.get<ApiResponse<ConversationDto>>(`${this.base}/${id}`));
  }

  send(id: string, text: string): Observable<ConversationDto> {
    return this.unwrap(this.http.post<ApiResponse<ConversationDto>>(`${this.base}/${id}/messages`, { text }));
  }

  end(id: string): Observable<ConversationDto> {
    return this.unwrap(this.http.post<ApiResponse<ConversationDto>>(`${this.base}/${id}/end`, {}));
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
