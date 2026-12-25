import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDetailsDto } from '../../../core/learning/learning.models';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';

/** Course facts, the student's progress and the next step: enroll or go to the assessment. */
@Component({
  selector: 'header[app-course-header]',
  imports: [RouterLink, ArabicNumberPipe],
  templateUrl: './course-header.component.html',
  styleUrls: ['../course-parts.scss', './course-header.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseHeaderComponent {
  readonly course = input.required<CourseDetailsDto>();
  readonly courseId = input.required<number>();
  readonly completion = input.required<number>();
  readonly quizUnlocked = input.required<boolean>();
  readonly isEnrolled = input.required<boolean | null>();
  readonly isEnrolling = input.required<boolean>();
  readonly enroll = output<void>();

  readonly isFiqhCourse = computed(() => {
    const categoryName = this.course().category?.name?.trim();
    return categoryName === 'الفقه' || categoryName === 'الفقه الإسلامي';
  });
}
