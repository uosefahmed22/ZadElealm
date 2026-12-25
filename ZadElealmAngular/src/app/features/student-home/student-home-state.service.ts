import { Injectable, inject, signal } from '@angular/core';
import { forkJoin } from 'rxjs';

import { AssessmentApiService } from '../../core/assessments/assessment-api.service';
import { CertificateDto } from '../../core/assessments/assessment.models';
import { CourseDto } from '../../core/catalog/catalog.models';
import { EnrollmentApiService } from '../../core/enrollment/enrollment-api.service';
import { EnrolledCourse, toEnrolledCourses } from '../../core/enrollment/enrollment.models';
import { FavoritesApiService } from '../../core/favorites/favorites-api.service';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class StudentHomeStateService {
  private readonly enrollmentApi = inject(EnrollmentApiService);
  private readonly favoritesApi = inject(FavoritesApiService);
  private readonly assessmentApi = inject(AssessmentApiService);

  readonly loading = new LoadState();
  readonly enrolledCourses = signal<readonly EnrolledCourse[]>([]);
  readonly certificates = signal<readonly CertificateDto[]>([]);
  readonly favoriteCourses = signal<readonly CourseDto[]>([]);

  load(): void {
    const request = forkJoin({
      enrolled: this.enrollmentApi.getEnrolledCourses(),
      certificates: this.assessmentApi.getCertificates(),
      favorites: this.favoritesApi.getFavorites(),
    });
    this.loading.run(request, ({ enrolled, certificates, favorites }) => {
      this.enrolledCourses.set(toEnrolledCourses(enrolled.data));
      this.certificates.set(certificates.data);
      this.favoriteCourses.set(favorites.data.courses.slice(0, 3));
    });
  }
}
