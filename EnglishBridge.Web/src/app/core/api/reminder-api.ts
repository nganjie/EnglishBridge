import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ApiResponse } from './models';
import { PushTestDto, ReminderSettingsDto, SubscribeRequest, UpdateReminderSettingsRequest } from './reminder-models';

/** Rappels par notification de l'apprenant connecté. Un refus devient une {@link ApiError}. */
@Injectable({ providedIn: 'root' })
export class ReminderApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/reminders`;

  settings(): Observable<ReminderSettingsDto> {
    return this.unwrap(this.http.get<ApiResponse<ReminderSettingsDto>>(this.base));
  }

  update(request: UpdateReminderSettingsRequest): Observable<ReminderSettingsDto> {
    return this.unwrap(this.http.put<ApiResponse<ReminderSettingsDto>>(this.base, request));
  }

  subscribe(request: SubscribeRequest): Observable<ReminderSettingsDto> {
    return this.unwrap(this.http.post<ApiResponse<ReminderSettingsDto>>(`${this.base}/subscriptions`, request));
  }

  unsubscribe(endpoint: string): Observable<ReminderSettingsDto> {
    const params = new HttpParams().set('endpoint', endpoint);
    return this.unwrap(this.http.delete<ApiResponse<ReminderSettingsDto>>(`${this.base}/subscriptions`, { params }));
  }

  sendTest(): Observable<PushTestDto> {
    return this.unwrap(this.http.post<ApiResponse<PushTestDto>>(`${this.base}/test`, null));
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
