import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subscription, take, timer } from 'rxjs';

import { EnrollmentApiService } from '../../core/enrollment/enrollment-api.service';
import { EnrolledCourse, toEnrolledCourses } from '../../core/enrollment/enrollment.models';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

const undoWindowSeconds = 10;

@Injectable()
export class MyCoursesStateService {
  private readonly enrollmentApi = inject(EnrollmentApiService);
  private readonly destroyRef = inject(DestroyRef);
  private undoCountdown?: Subscription;

  readonly loading = new LoadState();
  readonly unenrollment = new ActionState<number>();
  readonly restoration = new ActionState<number>();
  readonly courses = signal<readonly EnrolledCourse[]>([]);
  readonly statusMessage = signal('');
  readonly confirmingCourseId = signal<number | null>(null);
  readonly undoItem = signal<EnrolledCourse | null>(null);
  readonly undoSeconds = signal(0);

  load(): void {
    this.loading.run(this.enrollmentApi.getEnrolledCourses(), (response) =>
      this.courses.set(toEnrolledCourses(response.data)),
    );
  }

  requestUnenroll(courseId: number): void {
    this.confirmingCourseId.set(courseId);
    this.statusMessage.set('');
  }

  cancelUnenroll(): void {
    this.confirmingCourseId.set(null);
  }

  confirmUnenroll(item: EnrolledCourse): void {
    if (this.unenrollment.isPending()) return;

    this.statusMessage.set('');
    this.unenrollment.run(item.course.id, this.enrollmentApi.unenroll(item.course.id), {
      success: () => {
        this.courses.update((courses) =>
          courses.filter((candidate) => candidate.course.id !== item.course.id),
        );
        this.confirmingCourseId.set(null);
        this.statusMessage.set(`تم إلغاء التسجيل في ${item.course.name}.`);
        this.openUndoWindow(item);
      },
      failure: (error) => this.statusMessage.set(error.message),
    });
  }

  undoUnenroll(): void {
    const item = this.undoItem();
    if (!item || this.restoration.isPending()) return;

    this.undoCountdown?.unsubscribe();
    this.restoration.run(item.course.id, this.enrollmentApi.enroll(item.course.id), {
      success: () => {
        this.courses.update((courses) =>
          courses.some((candidate) => candidate.course.id === item.course.id)
            ? courses
            : [item, ...courses],
        );
        this.closeUndoWindow();
        this.statusMessage.set(`تمت استعادة ${item.course.name} مع الاحتفاظ بتقدمك.`);
      },
      failure: (error) => {
        this.closeUndoWindow();
        this.statusMessage.set(error.message);
      },
    });
  }

  private openUndoWindow(item: EnrolledCourse): void {
    this.undoCountdown?.unsubscribe();
    this.undoItem.set(item);
    this.undoSeconds.set(undoWindowSeconds);
    this.undoCountdown = timer(1000, 1000)
      .pipe(take(undoWindowSeconds), takeUntilDestroyed(this.destroyRef))
      .subscribe((index) => {
        const remaining = undoWindowSeconds - 1 - index;
        this.undoSeconds.set(remaining);
        if (remaining === 0) this.undoItem.set(null);
      });
  }

  private closeUndoWindow(): void {
    this.undoItem.set(null);
    this.undoSeconds.set(0);
  }
}
