import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ApiResponse } from './models';
import {
  CheckDictationRequest,
  DictationDto,
  DictationResultDto,
  SubmitWritingRequest,
  WritingDto,
  WritingOptionsDto,
  WritingSummaryDto,
} from './writing-models';

/** Dictée et rédaction de l'apprenant connecté (spec dictee-ecriture). Un refus devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class WritingApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/writing`;

  dictation(): Observable<DictationDto> {
    return this.unwrap(this.http.get<ApiResponse<DictationDto>>(`${this.base}/dictation`));
  }

  checkDictation(request: CheckDictationRequest): Observable<DictationResultDto> {
    return this.unwrap(this.http.post<ApiResponse<DictationResultDto>>(`${this.base}/dictation/check`, request));
  }

  options(): Observable<WritingOptionsDto> {
    return this.unwrap(this.http.get<ApiResponse<WritingOptionsDto>>(`${this.base}/options`));
  }

  history(): Observable<WritingSummaryDto[]> {
    return this.unwrap(this.http.get<ApiResponse<WritingSummaryDto[]>>(this.base));
  }

  submit(request: SubmitWritingRequest): Observable<WritingDto> {
    return this.unwrap(this.http.post<ApiResponse<WritingDto>>(this.base, request));
  }

  get(id: string): Observable<WritingDto> {
    return this.unwrap(this.http.get<ApiResponse<WritingDto>>(`${this.base}/${id}`));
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
