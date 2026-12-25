import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { CourseDto } from '../../core/catalog/catalog.models';
import { EnrollmentApiService } from '../../core/enrollment/enrollment-api.service';
import { FavoritesApiService } from '../../core/favorites/favorites-api.service';
import { ActionState } from '../../core/requests/action-state';

/** Which of the listed courses the student saved or enrolled in, and changing that. */
@Injectable()
export class StudentCoursesStateService {
  private readonly enrollmentApi = inject(EnrollmentApiService);
  private readonly favoritesApi = inject(FavoritesApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly favoriteChange = new ActionState<number>();
  readonly enrollment = new ActionState<number>();
  readonly favoriteIds = signal<ReadonlySet<number>>(new Set());
  readonly enrolledCourseIds = signal<ReadonlySet<number>>(new Set());
  readonly favoriteMessage = signal('');
  readonly enrollmentMessage = signal('');

  loadFavorites(): void {
    this.favoritesApi
      .getFavorites()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) =>
          this.favoriteIds.set(new Set(response.data.courses.map((course) => course.id))),
        error: () => this.favoriteMessage.set('تعذر تحديد الدورات المفضلة حاليًا.'),
      });
  }

  loadEnrollments(): void {
    this.enrollmentApi
      .getEnrolledCourses()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) =>
          this.enrolledCourseIds.set(new Set(response.data.courses.map((course) => course.id))),
        error: () => this.enrollmentMessage.set('تعذر تحديد الدورات المسجل بها حاليًا.'),
      });
  }

  toggleFavorite(course: CourseDto): void {
    if (this.favoriteChange.isPendingFor(course.id)) return;

    const isFavorite = this.favoriteIds().has(course.id);
    this.favoriteMessage.set('');
    const request = isFavorite
      ? this.favoritesApi.removeFavorite(course.id)
      : this.favoritesApi.addFavorite(course.id);
    this.favoriteChange.run(course.id, request, {
      success: () => {
        this.favoriteIds.update((ids) => {
          const nextIds = new Set(ids);
          if (isFavorite) nextIds.delete(course.id);
          else nextIds.add(course.id);
          return nextIds;
        });
        this.favoriteMessage.set(
          isFavorite
            ? `تم حذف ${course.name} من المفضلة.`
            : `تمت إضافة ${course.name} إلى المفضلة.`,
        );
      },
      failure: (error) => this.favoriteMessage.set(error.message),
    });
  }

  enroll(course: CourseDto): void {
    if (this.enrolledCourseIds().has(course.id) || this.enrollment.isPendingFor(course.id)) {
      return;
    }

    this.enrollmentMessage.set('');
    this.enrollment.run(course.id, this.enrollmentApi.enroll(course.id), {
      success: () => {
        this.enrolledCourseIds.update((ids) => new Set(ids).add(course.id));
        this.enrollmentMessage.set(`تم تسجيلك في ${course.name} بنجاح.`);
      },
      failure: (error) => this.enrollmentMessage.set(error.message),
    });
  }
}
