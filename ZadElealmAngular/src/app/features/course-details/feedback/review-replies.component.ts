import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';

import { CourseReplyDto } from '../../../core/reviews/review.models';
import { ArabicDatePipe } from '../../../shared/pipes/arabic-date.pipe';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { ReviewRepliesStateService } from './review-replies-state.service';

@Component({
  selector: 'section[app-review-replies]',
  imports: [ArabicDatePipe, ArabicNumberPipe],
  templateUrl: './review-replies.component.html',
  styleUrls: ['./feedback-action.scss', './review-replies.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewRepliesComponent {
  private readonly state = inject(ReviewRepliesStateService);

  readonly reviewId = input.required<number>();
  readonly isEnrolled = input.required<boolean | null>();

  readonly replies = computed(() => this.state.repliesByReview()[this.reviewId()] ?? []);
  readonly draft = computed(() => this.state.replyDrafts()[this.reviewId()] ?? '');
  readonly isLoading = computed(() => this.state.loadingRepliesId() === this.reviewId());
  readonly isPublishing = computed(() => this.state.publishing.isPendingFor(this.reviewId()));
  readonly confirmingReplyId = this.state.confirmingReplyId;
  readonly likingIds = this.state.like.pendingKeys;
  readonly deletingIds = this.state.deletion.pendingKeys;

  setDraft(event: Event): void {
    this.state.setReplyDraft(this.reviewId(), (event.target as HTMLTextAreaElement).value);
  }

  submit(): void {
    this.state.submitReply(this.reviewId());
  }

  toggleLike(reply: CourseReplyDto): void {
    this.state.toggleReplyLike(this.reviewId(), reply);
  }

  requestDelete(replyId: number): void {
    this.state.requestDeleteReply(replyId);
  }

  cancelDelete(): void {
    this.state.cancelDeleteReply();
  }

  confirmDelete(reply: CourseReplyDto): void {
    this.state.confirmDeleteReply(this.reviewId(), reply);
  }
}
