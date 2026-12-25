import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { CourseFeedbackStateService } from './course-feedback-state.service';

/** The rating picker and the review form of an enrolled student. */
@Component({
  selector: 'div[app-course-feedback-forms]',
  imports: [ReactiveFormsModule, ArabicNumberPipe],
  templateUrl: './course-feedback-forms.component.html',
  styleUrl: './course-feedback-forms.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseFeedbackFormsComponent {
  private readonly state = inject(CourseFeedbackStateService);
  private readonly formBuilder = inject(FormBuilder);

  readonly courseId = input.required<number>();

  readonly canRate = this.state.canRate;
  readonly selectedRating = this.state.selectedRating;
  readonly isSubmittingRating = this.state.isSubmittingRating;
  readonly isSubmittingReview = this.state.isSubmittingReview;
  readonly hasOwnedReview = this.state.hasOwnedReview;
  readonly reviewForm = this.formBuilder.nonNullable.group({
    reviewText: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(1000)]],
  });

  selectRating(value: number): void {
    this.state.selectRating(value);
  }

  submitRating(): void {
    this.state.submitRating(this.courseId());
  }

  submitReview(): void {
    if (!this.state.canPublishReview() || this.reviewForm.invalid) {
      this.reviewForm.markAllAsTouched();
      return;
    }

    const reviewText = this.reviewForm.controls.reviewText.value.trim();
    this.state.publishReview(this.courseId(), reviewText, () => this.reviewForm.reset());
  }
}
