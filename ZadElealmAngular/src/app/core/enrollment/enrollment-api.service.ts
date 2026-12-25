import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiDataResponseEnvelope, ApiResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';
import { EnrolledCoursesData } from './enrollment.models';

@Injectable({ providedIn: 'root' })
export class EnrollmentApiService {
  private readonly http = inject(HttpClient);
  private readonly enrollmentUrl = `${appEnvironment.apiBaseUrl}/Enrollment`;

  getEnrolledCourses(): Observable<ApiDataResponseEnvelope<EnrolledCoursesData>> {
    return this.http.get<ApiDataResponseEnvelope<EnrolledCoursesData>>(this.enrollmentUrl);
  }

  enroll(courseId: number): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(`${this.enrollmentUrl}/${courseId}`, null);
  }

  unenroll(courseId: number): Observable<ApiResponseEnvelope> {
    return this.http.delete<ApiResponseEnvelope>(`${this.enrollmentUrl}/${courseId}`);
  }
}
