import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { normalizeApiError } from '../../../core/api/api-error.utils';
import { ActionState } from '../../../core/requests/action-state';
import { ReplyApiService } from '../../../core/reviews/reply-api.service';
import { CourseReplyDto } from '../../../core/reviews/review.models';
import { CourseDetailsStateService } from '../course-details-state.service';
import { CourseFeedbackStateService } from './course-feedback-state.service';

/** Opened reviews with their replies, drafts and reply actions. */
@Injectable()
export class ReviewRepliesStateService {
  private readonly courseState = inject(CourseDetailsStateService);
  private readonly feedback = inject(CourseFeedbackStateService);
  private readonly replyApi = inject(ReplyApiService);
  private readonly destroyRef = inject(DestroyRef);

  /** Keyed by review id; the other two actions are keyed by reply id. */
  readonly publishing = new ActionState<number>();
  readonly like = new ActionState<number>();
  readonly deletion = new ActionState<number>();
  readonly expandedReviewIds = signal<ReadonlySet<number>>(new Set<number>());
  readonly repliesByReview = signal<Record<number, CourseReplyDto[]>>({});
  readonly replyDrafts = signal<Record<number, string>>({});
  readonly loadingRepliesId = signal<number | null>(null);
  readonly confirmingReplyId = signal<number | null>(null);

  toggleReplies(reviewId: number): void {
    const expanded = new Set(this.expandedReviewIds());
    if (expanded.has(reviewId)) {
      expanded.delete(reviewId);
      this.expandedReviewIds.set(expanded);
      return;
    }

    expanded.add(reviewId);
    this.expandedReviewIds.set(expanded);
    this.loadReplies(reviewId);
  }

  setReplyDraft(reviewId: number, text: string): void {
    this.replyDrafts.update((drafts) => ({ ...drafts, [reviewId]: text }));
  }

  submitReply(reviewId: number): void {
    const replyText = (this.replyDrafts()[reviewId] ?? '').trim();
    const isAllowed = this.courseState.isEnrolled() === true && !this.publishing.isPending();
    if (!isAllowed || replyText.length < 2 || replyText.length > 500) return;

    this.feedback.message.set('');
    this.publishing.run(reviewId, this.replyApi.addReply(reviewId, replyText), {
      success: () => {
        this.setReplyDraft(reviewId, '');
        this.feedback.message.set('تم نشر ردك.');
        this.loadReplies(reviewId);
        this.feedback.refresh();
      },
      failure: (error) => this.feedback.message.set(error.message),
    });
  }

  toggleReplyLike(reviewId: number, reply: CourseReplyDto): void {
    if (this.courseState.isEnrolled() !== true || this.like.isPending()) return;
    this.feedback.message.set('');
    this.like.run(reply.id, this.replyApi.toggleReplyLike(reply.id), {
      success: () => this.loadReplies(reviewId),
      failure: (error) => this.feedback.message.set(error.message),
    });
  }

  requestDeleteReply(replyId: number): void {
    this.confirmingReplyId.set(replyId);
  }

  cancelDeleteReply(): void {
    this.confirmingReplyId.set(null);
  }

  confirmDeleteReply(reviewId: number, reply: CourseReplyDto): void {
    if (!reply.isOwnedByCurrentUser || this.deletion.isPending()) return;
    this.feedback.message.set('');
    this.deletion.run(reply.id, this.replyApi.deleteReply(reply.id), {
      success: () => {
        this.confirmingReplyId.set(null);
        this.loadReplies(reviewId);
        this.feedback.refresh();
        this.feedback.message.set('تم حذف ردك.');
      },
      failure: (error) => this.feedback.message.set(error.message),
    });
  }

  private loadReplies(reviewId: number): void {
    this.loadingRepliesId.set(reviewId);
    this.replyApi
      .getReplies(reviewId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.loadingRepliesId.set(null);
          this.repliesByReview.update((replies) => ({ ...replies, [reviewId]: response.data }));
        },
        error: (error: unknown) => {
          this.loadingRepliesId.set(null);
          this.feedback.message.set(normalizeApiError(error).message);
        },
      });
  }
}
