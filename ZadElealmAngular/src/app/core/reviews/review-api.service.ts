import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';

@Injectable({ providedIn: 'root' })
export class ReviewApiService {
  private readonly http = inject(HttpClient);
  private readonly reviewUrl = `${appEnvironment.apiBaseUrl}/Review`;

  addReview(courseId: number, reviewText: string): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(this.reviewUrl, { courseId, reviewText });
  }

  deleteReview(reviewId: number): Observable<ApiResponseEnvelope> {
    return this.http.delete<ApiResponseEnvelope>(`${this.reviewUrl}/${reviewId}`);
  }

  toggleReviewLike(reviewId: number): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(`${this.reviewUrl}/${reviewId}/like`, null);
  }
}
