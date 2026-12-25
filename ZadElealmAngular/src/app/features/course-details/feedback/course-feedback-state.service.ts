import { Injectable, computed, inject, signal } from '@angular/core';

import { RatingApiService } from '../../../core/ratings/rating-api.service';
import { ActionState } from '../../../core/requests/action-state';
import { ReviewApiService } from '../../../core/reviews/review-api.service';
import { CourseReviewDto } from '../../../core/reviews/review.models';
import { CourseDetailsStateService } from '../course-details-state.service';

/** The student's rating and the course reviews, with the one message the section shows. */
@Injectable()
export class CourseFeedbackStateService {
  private readonly courseState = inject(CourseDetailsStateService);
  private readonly ratingApi = inject(RatingApiService);
  private readonly reviewApi = inject(ReviewApiService);
  private readonly rating = new ActionState();
  private readonly publishing = new ActionState();

  readonly deletion = new ActionState<number>();
  readonly like = new ActionState<number>();
  readonly message = signal('');
  readonly selectedRating = signal(0);
  readonly confirmingReviewId = signal<number | null>(null);
  readonly canRate = this.courseState.canRate;
  readonly isSubmittingRating = this.rating.isPending;
  readonly isSubmittingReview = this.publishing.isPending;
  readonly hasOwnedReview = computed(
    () => this.courseState.course()?.review.some((review) => review.isOwnedByCurrentUser) ?? false,
  );

  selectRating(value: number): void {
    if (this.canRate() !== true || this.isSubmittingRating()) return;
    this.selectedRating.set(value);
  }

  submitRating(courseId: number): void {
    const value = this.selectedRating();
    const isAllowed = this.courseState.isEnrolled() === true && this.canRate() === true;
    if (!isAllowed || value < 1 || value > 5) return;

    this.message.set('');
    this.rating.run('submit', this.ratingApi.addRating(courseId, value), {
      success: () => {
        this.canRate.set(false);
        this.message.set('تم حفظ تقييمك.');
        this.refresh();
      },
      failure: (error) => this.message.set(error.message),
    });
  }

  canPublishReview(): boolean {
    return this.courseState.isEnrolled() === true && !this.hasOwnedReview();
  }

  publishReview(courseId: number, reviewText: string, onPublished: () => void): void {
    this.message.set('');
    this.publishing.run('submit', this.reviewApi.addReview(courseId, reviewText), {
      success: () => {
        onPublished();
        this.message.set('تم نشر مراجعتك.');
        this.refresh();
      },
      failure: (error) => this.message.set(error.message),
    });
  }

  requestDeleteReview(reviewId: number): void {
    this.confirmingReviewId.set(reviewId);
  }

  cancelDeleteReview(): void {
    this.confirmingReviewId.set(null);
  }

  confirmDeleteReview(review: CourseReviewDto): void {
    if (!review.isOwnedByCurrentUser || this.deletion.isPending()) return;
    this.message.set('');
    this.deletion.run(review.id, this.reviewApi.deleteReview(review.id), {
      success: () => {
        this.confirmingReviewId.set(null);
        this.courseState.removeReview(review.id);
        this.message.set('تم حذف مراجعتك.');
      },
      failure: (error) => this.message.set(error.message),
    });
  }

  toggleReviewLike(review: CourseReviewDto): void {
    if (this.courseState.isEnrolled() !== true || this.like.isPending()) return;
    this.message.set('');
    this.like.run(review.id, this.reviewApi.toggleReviewLike(review.id), {
      success: () => this.refresh(),
      failure: (error) => this.message.set(error.message),
    });
  }

  refresh(): void {
    this.courseState.refreshFeedback(() =>
      this.message.set('تم الحفظ، لكن تعذر تحديث القائمة الآن.'),
    );
  }
}
