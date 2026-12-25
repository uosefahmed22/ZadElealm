import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiDataResponseEnvelope, ApiResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';
import { CourseReplyDto } from './review.models';

@Injectable({ providedIn: 'root' })
export class ReplyApiService {
  private readonly http = inject(HttpClient);
  private readonly replyUrl = `${appEnvironment.apiBaseUrl}/Reply`;

  getReplies(reviewId: number): Observable<ApiDataResponseEnvelope<CourseReplyDto[]>> {
    return this.http.get<ApiDataResponseEnvelope<CourseReplyDto[]>>(
      `${this.replyUrl}/review/${reviewId}`,
    );
  }

  addReply(reviewId: number, replyText: string): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(`${this.replyUrl}/review/${reviewId}`, {
      replyText,
    });
  }

  toggleReplyLike(replyId: number): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(`${this.replyUrl}/${replyId}/like`, null);
  }

  deleteReply(replyId: number): Observable<ApiResponseEnvelope> {
    return this.http.delete<ApiResponseEnvelope>(`${this.replyUrl}/${replyId}`);
  }
}
