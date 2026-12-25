import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';

import { CourseDetailsDto } from '../../../core/learning/learning.models';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { CourseFeedbackFormsComponent } from './course-feedback-forms.component';
import { CourseFeedbackStateService } from './course-feedback-state.service';
import { CourseReviewComponent } from './course-review.component';

@Component({
  selector: 'section[app-course-feedback]',
  imports: [ArabicNumberPipe, CourseFeedbackFormsComponent, CourseReviewComponent],
  templateUrl: './course-feedback.component.html',
  styleUrls: ['../course-parts.scss', './course-feedback.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseFeedbackComponent {
  private readonly state = inject(CourseFeedbackStateService);

  readonly courseId = input.required<number>();
  readonly course = input.required<CourseDetailsDto>();
  readonly isEnrolled = input.required<boolean | null>();
  readonly isEnrolling = input.required<boolean>();
  readonly enroll = output<void>();

  readonly message = this.state.message;
}
