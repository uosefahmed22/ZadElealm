import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, forkJoin, of } from 'rxjs';

import { EnrollmentApiService } from '../../core/enrollment/enrollment-api.service';
import { LearningApiService } from '../../core/learning/learning-api.service';
import {
  CourseDetailsDto,
  CourseProgressDto,
  completionPercentage,
  isCourseExamUnlocked,
} from '../../core/learning/learning.models';
import { RatingApiService } from '../../core/ratings/rating-api.service';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

/** The opened course: its content, the student's enrollment and progress, and the active lesson. */
@Injectable()
export class CourseDetailsStateService {
  private readonly learningApi = inject(LearningApiService);
  private readonly enrollmentApi = inject(EnrollmentApiService);
  private readonly ratingApi = inject(RatingApiService);
  private readonly destroyRef = inject(DestroyRef);
  // Leaving the page must not cancel an enrollment the student already asked for.
  private readonly enrollment = new ActionState({ outlivesOwner: true });
  private courseId = 0;
  private onLoaded: () => void = () => undefined;

  readonly loading = new LoadState();
  readonly course = signal<CourseDetailsDto | null>(null);
  readonly progress = signal<CourseProgressDto | null>(null);
  readonly activeIndex = signal(0);
  readonly isEnrolled = signal<boolean | null>(null);
  readonly canRate = signal<boolean | null>(null);
  readonly trackingMessage = signal('');
  readonly isEnrolling = this.enrollment.isPending;

  readonly activeVideo = computed(() => this.course()?.videos[this.activeIndex()] ?? null);
  readonly completion = computed(() => {
    const server = this.progress();
    if (server) return Math.round(server.overallProgress);
    const videos = this.course()?.videos ?? [];
    return completionPercentage(videos.filter((video) => video.isCompleted).length, videos.length);
  });
  readonly quizUnlocked = computed(
    () => this.progress()?.isEligibleForQuiz ?? isCourseExamUnlocked(this.completion()),
  );

  open(courseId: number, onLoaded: () => void): void {
    this.courseId = courseId;
    this.onLoaded = onLoaded;
    if (!Number.isInteger(courseId) || courseId <= 0) {
      this.loading.fail('رابط الدورة غير صالح.');
      return;
    }
    this.load();
  }

  load(): void {
    const request = forkJoin({
      course: this.learningApi.getCourse(this.courseId),
      progress: this.learningApi.getCourseProgress(this.courseId).pipe(catchError(() => of(null))),
      canRate: this.ratingApi.canRate(this.courseId).pipe(catchError(() => of(null))),
    });
    this.loading.run(request, ({ course, progress, canRate }) => {
      this.course.set(course.data);
      this.progress.set(progress);
      this.isEnrolled.set(course.data.isEnrolled);
      this.canRate.set(canRate?.data ?? null);
      const nextIncomplete = course.data.videos.findIndex((video) => !video.isCompleted);
      this.activeIndex.set(nextIncomplete >= 0 ? nextIncomplete : 0);
      this.onLoaded();
    });
  }

  enroll(): void {
    if (this.isEnrolling() || this.isEnrolled()) return;
    this.enrollment.run('submit', this.enrollmentApi.enroll(this.courseId), {
      success: () => {
        this.trackingMessage.set('تم تسجيلك في الدورة');
        this.load();
      },
      failure: (error) => this.trackingMessage.set(error.message),
    });
  }

  markVideoCompleted(videoId: number): void {
    this.course.update((course) =>
      course
        ? {
            ...course,
            videos: course.videos.map((video) =>
              video.id === videoId ? { ...video, isCompleted: true } : video,
            ),
          }
        : course,
    );
    const videos = this.course()?.videos ?? [];
    const completedVideos = videos.filter((video) => video.isCompleted).length;
    const percentage = completionPercentage(completedVideos, videos.length);
    this.progress.update((progress) => ({
      ...(progress ?? {
        courseId: this.courseId,
        totalVideos: videos.length,
        remainingVideos: videos.length,
      }),
      videoProgress: percentage,
      overallProgress: percentage,
      completedVideos,
      totalVideos: videos.length,
      remainingVideos: videos.length - completedVideos,
      isEligibleForQuiz: isCourseExamUnlocked(percentage),
    }));
  }

  refreshProgress(): void {
    this.learningApi
      .getCourseProgress(this.courseId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (progress) => this.progress.set(progress) });
  }

  /** Takes only the rating and reviews, so lessons completed in this visit stay as they are. */
  refreshFeedback(onError: () => void): void {
    this.learningApi
      .getCourse(this.courseId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ data }) =>
          this.course.update((course) =>
            course ? { ...course, rating: data.rating, review: data.review } : data,
          ),
        error: onError,
      });
  }

  removeReview(reviewId: number): void {
    this.course.update((course) =>
      course ? { ...course, review: course.review.filter((item) => item.id !== reviewId) } : course,
    );
  }
}
