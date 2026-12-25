import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiDataResponseEnvelope, ApiResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';

@Injectable({ providedIn: 'root' })
export class RatingApiService {
  private readonly http = inject(HttpClient);
  private readonly ratingUrl = `${appEnvironment.apiBaseUrl}/Rating`;

  canRate(courseId: number): Observable<ApiDataResponseEnvelope<boolean>> {
    return this.http.get<ApiDataResponseEnvelope<boolean>>(
      `${this.ratingUrl}/can-rate/${courseId}`,
    );
  }

  addRating(courseId: number, value: number): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(this.ratingUrl, { courseId, value });
  }
}
