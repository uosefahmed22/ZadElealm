import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';

import { CourseReviewDto } from '../../../core/reviews/review.models';
import { ArabicDatePipe } from '../../../shared/pipes/arabic-date.pipe';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { CourseFeedbackStateService } from './course-feedback-state.service';
import { ReviewRepliesComponent } from './review-replies.component';
import { ReviewRepliesStateService } from './review-replies-state.service';

@Component({
  selector: 'article[app-course-review]',
  imports: [ArabicDatePipe, ArabicNumberPipe, ReviewRepliesComponent],
  templateUrl: './course-review.component.html',
  styleUrls: ['./feedback-action.scss', './course-review.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseReviewComponent {
  private readonly state = inject(CourseFeedbackStateService);
  private readonly repliesState = inject(ReviewRepliesStateService);

  readonly review = input.required<CourseReviewDto>();
  readonly isEnrolled = input.required<boolean | null>();

  readonly isConfirmingDelete = computed(
    () => this.state.confirmingReviewId() === this.review().id,
  );
  readonly isDeleting = computed(() => this.state.deletion.isPendingFor(this.review().id));
  readonly isLiking = computed(() => this.state.like.isPendingFor(this.review().id));
  readonly isExpanded = computed(() => this.repliesState.expandedReviewIds().has(this.review().id));

  requestDelete(): void {
    this.state.requestDeleteReview(this.review().id);
  }

  cancelDelete(): void {
    this.state.cancelDeleteReview();
  }

  confirmDelete(): void {
    this.state.confirmDeleteReview(this.review());
  }

  toggleLike(): void {
    this.state.toggleReviewLike(this.review());
  }

  toggleReplies(): void {
    this.repliesState.toggleReplies(this.review().id);
  }
}
