import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiDataResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';
import {
  CourseDetailsDto,
  CourseProgressDto,
  EligibilityResponse,
  VideoProgressDto,
} from './learning.models';

@Injectable({ providedIn: 'root' })
export class LearningApiService {
  private readonly http = inject(HttpClient);
  private readonly api = appEnvironment.apiBaseUrl;

  getCourse(courseId: number): Observable<ApiDataResponseEnvelope<CourseDetailsDto>> {
    return this.http.get<ApiDataResponseEnvelope<CourseDetailsDto>>(
      `${this.api}/Course/${courseId}`,
    );
  }

  getCourseProgress(courseId: number): Observable<CourseProgressDto> {
    return this.http.get<CourseProgressDto>(`${this.api}/VideoProgress/course/${courseId}`);
  }

  checkEligibility(courseId: number): Observable<EligibilityResponse> {
    return this.http.get<EligibilityResponse>(
      `${this.api}/VideoProgress/check-eligibility/${courseId}`,
    );
  }

  updateProgress(
    videoId: number,
    watchedSeconds: number,
  ): Observable<ApiDataResponseEnvelope<VideoProgressDto>> {
    return this.http.post<ApiDataResponseEnvelope<VideoProgressDto>>(
      `${this.api}/VideoProgress/update`,
      { videoId, watchedSeconds },
    );
  }
}
